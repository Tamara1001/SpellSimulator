using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using SpellSimulator.Glyphs;
using SpellSimulator.Player;

namespace SpellSimulator.UI
{
    /// <summary>
    /// Lector de libros modal (UI Toolkit): un libro abierto a pantalla, de a doble pagina. La izquierda ilustra el glifo
    /// (trazos de plantilla del diccionario, <see cref="GlyphSketch"/>) o la portada; la derecha lleva el texto. Las paginas
    /// se pasan con las flechas, los botones laterales o haciendo clic en la hoja; en la ultima aparece "Aprender este
    /// conocimiento", que llama a la accion del libro y lo cierra. Mientras esta abierto el cursor queda libre y la vista
    /// quieta (<see cref="FocusMode"/>); Esc o "Cerrar" lo cierran. En VR se muestra en el panel de <see cref="VrUiPanel"/>.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class BookReaderUI : MonoBehaviour
    {
        [SerializeField, Tooltip("Diccionario de glifos: trazos de plantilla y tipo (sigilo/signo) de cada ilustracion.")]
        private GlyphDictionaryAsset dictionary;
        [SerializeField, Tooltip("Flechas del teclado / cruceta para pasar de pagina.")]
        private PlayerInputReader input;

        private const int TurnMilliseconds = 140;
        private const int CloseMilliseconds = 250;

        public static BookReaderUI Instance { get; private set; }

        /// <summary>Diccionario de glifos del lector (las ilustraciones); lo usa tambien el libro en la mano de VR.</summary>
        public static GlyphDictionaryAsset Dictionary => Instance != null ? Instance.dictionary : null;

        /// <summary>True mientras el libro esta en pantalla (la HUD se oculta).</summary>
        public static bool IsOpen => Instance != null && Instance.open;

        /// <summary>Frame en que se cerro el lector por ultima vez (para que Esc no cierre y abra el grimorio a la vez).</summary>
        public static int ClosedFrame { get; private set; } = -1;

        /// <summary>Se abrio o se cerro el lector.</summary>
        public static event Action<bool> OpenChanged;

        private UIDocument document;
        private VisualElement reader, leftContent, rightContent, sketchHost, note, coverRule, relatedHost, examplesHost, tipBox, emblemHost;
        private Label tip, examplesTitle;
        private GlyphSketch emblem;
        private sealed class MiniRow
        {
            public readonly List<GlyphSketch> Sketches = new List<GlyphSketch>();
            public readonly List<Label> Labels = new List<Label>();
            public readonly List<VisualElement> Boxes = new List<VisualElement>();
        }
        private readonly MiniRow relatedRow = new MiniRow(), examplesRow = new MiniRow();
        private Label leftKicker, coverTitle, coverSubtitle, caption, rightKicker, heading, body, noteText, folioLeft, folioRight, counter;
        private Button learn, prev, next;
        private GlyphSketch sketch;
        private bool bound;

        private readonly List<ReaderPage> pages = new List<ReaderPage>();
        private string title;
        private Action onLearn;
        private int index;
        private bool open;
        private bool enteredFocus;
        private bool turning;
        private bool gamepadStickLeft, gamepadStickRight;
        // Temporizadores en tiempo real (no del scheduler del panel): pasar la hoja y ocultar al cerrar.
        private float turnAt = -1f, hideAt = -1f, revealAt = -1f;

        private void Awake()
        {
            Instance = this;
            document = GetComponent<UIDocument>();
            if (input == null) input = FindFirstObjectByType<PlayerInputReader>();
        }

        private void OnEnable() => bound = false;

        private void OnDisable()
        {
            if (open) Close();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ---------------------------------------------------------------- API

        /// <summary>
        /// Abre un libro. Con el mismo libro ya abierto lo cierra (E abre y cierra). Devuelve false si no hay lector
        /// (escena sin UI): el que llama decide como resolver la lectura.
        /// </summary>
        public static bool Open(string title, IReadOnlyList<ReaderPage> pages, Action onLearn)
        {
            if (Instance == null || pages == null || pages.Count == 0) return false;
            return Instance.Show(title, pages, onLearn);
        }

        public static void CloseReader()
        {
            if (Instance != null) Instance.Close();
        }

        // ---------------------------------------------------------------- armado

        private bool Bind()
        {
            VisualElement root = document != null ? document.rootVisualElement : null;
            reader = root?.Q("reader");
            if (reader == null) return false;
            leftContent = reader.Q("left-content");
            rightContent = reader.Q("right-content");
            sketchHost = reader.Q("sketch-host");
            note = reader.Q("right-note");
            coverRule = reader.Q("cover-rule");
            relatedHost = reader.Q("related-host");
            tip = reader.Q<Label>("right-tip");
            tipBox = reader.Q("right-tip-box");
            examplesHost = reader.Q("examples-host");
            examplesTitle = reader.Q<Label>("examples-title");
            emblemHost = reader.Q("emblem-host");
            emblemHost.Clear();
            emblem = new GlyphSketch();
            emblem.style.flexGrow = 1;
            emblemHost.Add(emblem);
            leftKicker = reader.Q<Label>("left-kicker");
            coverTitle = reader.Q<Label>("cover-title");
            coverSubtitle = reader.Q<Label>("cover-subtitle");
            caption = reader.Q<Label>("left-caption");
            rightKicker = reader.Q<Label>("right-kicker");
            heading = reader.Q<Label>("right-heading");
            body = reader.Q<Label>("right-body");
            noteText = reader.Q<Label>("right-note-text");
            folioLeft = reader.Q<Label>("folio-left");
            folioRight = reader.Q<Label>("folio-right");
            counter = reader.Q<Label>("counter");
            learn = reader.Q<Button>("learn");
            prev = reader.Q<Button>("prev");
            next = reader.Q<Button>("next");

            sketchHost.Clear();
            sketch = new GlyphSketch();
            sketch.style.flexGrow = 1;
            sketchHost.Add(sketch);

            learn.clicked += Learn;
            prev.clicked += () => Step(-1);
            next.clicked += () => Step(1);
            reader.Q<Button>("close").clicked += Close;
            reader.Q("reader-backdrop").RegisterCallback<ClickEvent>(_ => Close());
            // Clic en la hoja: la izquierda vuelve, la derecha avanza (salvo sobre un boton).
            reader.Q("page-left").RegisterCallback<ClickEvent>(e => { if (!(e.target is Button)) Step(-1); });
            reader.Q("page-right").RegisterCallback<ClickEvent>(e => { if (!IsInsideButton(e.target as VisualElement)) Step(1); });

            reader.AddToClassList("reader--hidden");
            return true;
        }

        private static bool IsInsideButton(VisualElement e)
        {
            for (; e != null; e = e.parent) if (e is Button) return true;
            return false;
        }

        // ---------------------------------------------------------------- abrir / cerrar

        private bool Show(string bookTitle, IReadOnlyList<ReaderPage> source, Action learnAction)
        {
            if (!bound) bound = Bind();
            if (!bound) return false;
            if (open && bookTitle == title) { Close(); return true; }

            title = bookTitle;
            onLearn = learnAction;
            pages.Clear();
            for (int i = 0; i < source.Count; i++) pages.Add(source[i]);
            index = 0;

            if (!open)
            {
                open = true;
                enteredFocus = !FocusMode.Active;
                if (enteredFocus) FocusMode.Enter();
                hideAt = -1f;
                reader.RemoveFromClassList("reader--hidden");
                reader.AddToClassList("reader--fading");
                revealAt = Time.unscaledTime + 0.02f;
                OpenChanged?.Invoke(true);
            }
            Render();
            return true;
        }

        public void Close()
        {
            if (!open) return;
            open = false;
            ClosedFrame = Time.frameCount;
            onLearn = null;
            title = null;
            if (enteredFocus) FocusMode.Exit();
            enteredFocus = false;
            reader.AddToClassList("reader--fading");
            hideAt = Time.unscaledTime + CloseMilliseconds / 1000f;
            turning = false;
            turnAt = -1f;
            OpenChanged?.Invoke(false);
        }

        private void Learn()
        {
            Action action = onLearn;
            Close();
            action?.Invoke();
        }

        // ---------------------------------------------------------------- paginas

        private void Update()
        {
            if (!bound) { bound = Bind(); if (!bound) return; }
            float now = Time.unscaledTime;
            if (hideAt > 0f && now >= hideAt) { hideAt = -1f; if (!open) reader.AddToClassList("reader--hidden"); }
            if (!open) return;
            if (revealAt > 0f && now >= revealAt) { revealAt = -1f; reader.RemoveFromClassList("reader--fading"); }
            if (turning && now >= turnAt) FinishTurn();
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) { Close(); return; }
            Gamepad gamepad = Gamepad.current;
            if (gamepad != null && (gamepad.buttonEast.wasPressedThisFrame || gamepad.startButton.wasPressedThisFrame)) { Close(); return; }
            int delta = input != null ? input.PageDelta : 0;
            // ui25-vr C3: en VR («Ver en panel») el stick derecho a los costados pasa de página, como con el libro en la mano.
            if (delta == 0 && input != null && PlatformDetector.IsVR) delta = input.VrFlickX;
            if (delta == 0 && gamepad != null)
            {
                Vector2 stick = gamepad.leftStick.ReadValue();
                bool right = stick.x > 0.65f, left = stick.x < -0.65f;
                if (gamepad.dpad.right.wasPressedThisFrame || right && !gamepadStickRight) delta = 1;
                else if (gamepad.dpad.left.wasPressedThisFrame || left && !gamepadStickLeft) delta = -1;
                gamepadStickRight = right;
                gamepadStickLeft = left;
            }
            if (delta == 0 && keyboard != null)
            {
                if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.pageDownKey.wasPressedThisFrame) delta = 1;
                else if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.pageUpKey.wasPressedThisFrame) delta = -1;
            }
            if (delta != 0) Step(delta);
        }

        /// <summary>Pasa a la doble pagina siguiente (+1) o anterior (-1). Publico para el harness.</summary>
        public void Turn(int delta) => Step(delta);

        private void Step(int delta)
        {
            if (!open) return;
            int target = Mathf.Clamp(index + (delta > 0 ? 1 : -1), 0, pages.Count - 1);
            if (target == index) return;
            index = target;
            // Varias vueltas seguidas: la hoja ya se esta pasando, al terminar muestra la ultima.
            if (turning) return;
            // Pasar la hoja: el contenido se apaga, cambia y vuelve.
            turning = true;
            leftContent.AddToClassList("page-content--turning");
            rightContent.AddToClassList("page-content--turning");
            turnAt = Time.unscaledTime + TurnMilliseconds / 1000f;
        }

        private void FinishTurn()
        {
            turning = false;
            Render();
            leftContent.RemoveFromClassList("page-content--turning");
            rightContent.RemoveFromClassList("page-content--turning");
        }

        private void Render()
        {
            ReaderPage page = pages[index];
            bool last = index == pages.Count - 1;
            GlyphEntry entry = !string.IsNullOrEmpty(page.GlyphId) && dictionary != null ? dictionary.Dictionary.Get(page.GlyphId) : null;
            string kind = entry == null ? null : entry.Kind == GlyphKind.Sigil ? "SIGILO" : entry.Kind == GlyphKind.Sign ? "SIGNO" : null;

            // Izquierda: glifo, portada u ornamento.
            bool isCover = entry == null && !string.IsNullOrEmpty(page.CoverTitle);
            SetText(leftKicker, isCover ? "LIBRO" : null);
            SetText(coverTitle, isCover ? page.CoverTitle : null);
            SetText(coverSubtitle, isCover ? page.CoverSubtitle : null);
            coverRule.style.display = isCover ? DisplayStyle.Flex : DisplayStyle.None;
            // Sin glifo, el dibujo propio de la pagina: el sello de un hechizo o de un portal (KI-208).
            List<List<Vector2>> drawing = entry != null ? entry.TemplateStrokes : page.Strokes;
            SetText(caption, drawing != null ? page.Heading : null);
            sketchHost.EnableInClassList("sketch-host--small", drawing == null);
            sketch.SetStrokes(drawing);

            SetMinis(relatedHost, relatedRow, page.Related);
            SetMinis(examplesHost, examplesRow, page.Examples);
            SetText(examplesTitle, page.Examples != null && page.Examples.Count > 0 ? "SE USA EN" : null);
            GlyphEntry emblemEntry = !string.IsNullOrEmpty(page.EmblemGlyph) && dictionary != null ? dictionary.Dictionary.Get(page.EmblemGlyph) : null;
            emblemHost.style.display = emblemEntry != null ? DisplayStyle.Flex : DisplayStyle.None;
            emblem.SetStrokes(emblemEntry != null ? emblemEntry.TemplateStrokes : null, false);
            Color accent = page.HasAccent ? Color.Lerp(page.Accent, new Color(0.2f, 0.1f, 0.25f), 0.35f) : new Color(0.36f, 0.23f, 0.49f);
            leftKicker.style.color = accent;
            rightKicker.style.color = accent;
            tipBox.style.borderLeftColor = accent;

            // Derecha: texto.
            string kicker = !string.IsNullOrEmpty(page.Kicker) ? page.Kicker : kind;
            SetText(rightKicker, kicker != null ? kicker.ToUpperInvariant() : null);
            SetText(heading, page.Heading);
            SetText(body, page.Body);
            tip.text = page.Tip ?? "";
            tipBox.style.display = string.IsNullOrEmpty(page.Tip) ? DisplayStyle.None : DisplayStyle.Flex;
            noteText.text = page.Note ?? "";
            note.style.display = string.IsNullOrEmpty(page.Note) ? DisplayStyle.None : DisplayStyle.Flex;
            learn.style.display = last && onLearn != null ? DisplayStyle.Flex : DisplayStyle.None;

            folioLeft.text = $"— {index * 2 + 1} —";
            folioRight.text = $"— {index * 2 + 2} —";
            counter.text = $"{title?.ToUpperInvariant()}   ·   {index + 1} / {pages.Count}";
            prev.EnableInClassList("nav--disabled", index == 0);
            next.EnableInClassList("nav--disabled", last);
        }

        private void SetMinis(VisualElement host, MiniRow row, List<ReaderMini> minis)
        {
            var miniBoxes = row.Boxes; var miniSketches = row.Sketches; var miniLabels = row.Labels;
            int n = minis != null ? minis.Count : 0;
            host.style.display = n == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            while (miniBoxes.Count < n)
            {
                var box = new VisualElement();
                box.AddToClassList("mini");
                box.pickingMode = PickingMode.Ignore;
                var sk = new GlyphSketch();
                sk.AddToClassList("mini-sketch");
                var lb = new Label();
                lb.AddToClassList("mini-label");
                lb.pickingMode = PickingMode.Ignore;
                box.Add(sk); box.Add(lb);
                host.Add(box);
                miniBoxes.Add(box); miniSketches.Add(sk); miniLabels.Add(lb);
            }
            for (int i = 0; i < miniBoxes.Count; i++)
            {
                miniBoxes[i].style.display = i < n ? DisplayStyle.Flex : DisplayStyle.None;
                if (i >= n) continue;
                ReaderMini m = minis[i];
                GlyphEntry e = !string.IsNullOrEmpty(m.GlyphId) && dictionary != null ? dictionary.Dictionary.Get(m.GlyphId) : null;
                miniSketches[i].SetStrokes(e != null ? e.TemplateStrokes : m.Strokes, false);
                miniLabels[i].text = m.Label ?? "";
            }
        }

        private static void SetText(Label label, string text)
        {
            label.text = text ?? "";
            label.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
        }
    }
}

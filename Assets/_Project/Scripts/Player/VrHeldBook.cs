using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using SpellSimulator.Glyphs;
using SpellSimulator.Interfaces;
using SpellSimulator.Learning;
using SpellSimulator.Rendering;
using SpellSimulator.UI;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Libro de la biblioteca abierto en la mano: agarrar un <see cref="LibraryBook"/> (Agarre, o cerrar la mano) oculta el libro
    /// del atril y abre en esa mano un libro 3D (tapas del color del libro, lomo, hojas en V) con las mismas paginas del lector de PC
    /// (<see cref="ReaderPage"/>): a la izquierda el glifo trazado, la portada o el titulo; a la derecha el texto en TMP, partido en
    /// varias hojas si no entra. Pasar la hoja: golpe del stick (derecho, o el de la mano que lo sostiene), tocar con el dedo de la
    /// otra mano la esquina de abajo de la hoja (tocar y retirar), o pellizcarla (Gatillo / pellizco) y arrastrarla al otro lado.
    /// En la ultima hoja, «Aprender este conocimiento» se toca con el dedo o con el rayo y el Gatillo. «Ver en panel» (o A / X de la
    /// mano que lo sostiene) lo pasa al lector de siempre (<see cref="BookReaderUI"/> en <see cref="VrUiPanel"/>). Soltar el Agarre lo
    /// cierra y el libro vuelve a su lugar; un toque corto lo deja en la mano hasta el proximo apretón.
    /// Se crea solo la primera vez (sin escena ni prefab). Sin allocations por cuadro: los textos se arman al abrir.
    /// </summary>
    public class VrHeldBook : MonoBehaviour
    {
        // Medidas (m): una pagina, la pila de hojas y la tapa. El libro se ve a ~40 cm.
        public const float PageWidth = 0.17f, PageHeight = 0.23f;
        private const float HalfH = PageHeight / 2f;
        private const float SpreadAngle = 10f;
        private const float StackDepth = 0.012f, CoverMargin = 0.008f, CoverThickness = 0.005f;
        /// <summary>Altura del lomo sobre la mano: la mano queda bajo el borde de abajo, como sosteniendo un libro abierto.</summary>
        private const float HandLift = HalfH + 0.035f;
        private const float ContentWidth = PageWidth - 0.03f;
        private const float RayReach = 1.5f;

        // Tamaños de letra (TMP 3D: el em mide ~fontSize/10 m). Cuerpo: mayusculas de ~4 mm, ~0,6 grados a 40 cm (ver HeldBookMath).
        private const float BodySize = 0.06f, HeadingSize = 0.09f, KickerSize = 0.048f, SmallSize = 0.044f, CoverSize = 0.13f, ButtonSize = 0.052f;

        private static readonly Color PaperColor = new Color(0.95f, 0.91f, 0.8f);
        private static readonly Color LeafColor = new Color(0.92f, 0.87f, 0.75f);
        private static readonly Color EdgeColor = new Color(0.88f, 0.82f, 0.68f);
        private static readonly Color ButtonColor = new Color(0.55f, 0.36f, 0.18f);
        private static readonly Color ButtonHotColor = new Color(0.78f, 0.55f, 0.24f);
        private static readonly Color ButtonText = new Color(0.99f, 0.95f, 0.85f);

        private static VrHeldBook instance;

        // ---- libros abiertos en los atriles (libros23): una instancia por libro, fija sobre la tabla.
        private static readonly List<VrHeldBook> lecterns = new List<VrHeldBook>();
        /// <summary>Libros abiertos en los atriles (para el harness).</summary>
        public static IReadOnlyList<VrHeldBook> Lecterns => lecterns;
        /// <summary>Separacion (m) entre la tabla del atril y el plano de las hojas: las tapas quedan apoyadas.</summary>
        private const float LecternLift = StackDepth + CoverThickness + 0.002f;
        /// <summary>Desde que distancia (m) de un libro de atril se miran las manos (mas lejos no hay nada que hacer).</summary>
        private const float LecternReach = 0.6f, LecternHintNear = 0.35f, LecternHintFar = 0.8f;
        private static readonly float SpreadTan = Mathf.Tan(SpreadAngle * Mathf.Deg2Rad);

        /// <summary>True mientras hay un libro abierto en la mano.</summary>
        public static bool IsReading => instance != null && instance.open;

        /// <summary>El libro abierto (null si no hay); para el harness.</summary>
        public static VrHeldBook Current => IsReading ? instance : null;

        /// <summary>Se abrio (true) o se cerro (false) un libro en la mano.</summary>
        public static event Action<bool> OpenChanged;

        /// <summary>Se paso una hoja (para el sonido).</summary>
        public static event Action PageTurned;

        // ---- estado del libro abierto
        private bool open, built;
        private bool lectern, lecternHint, lecternWalk;
        private float nextFind;
        private GameObject source;
        private Transform hand;
        private bool holdRight;
        private string title;
        private Action onLearn;
        private bool learned;
        private int openFrame;
        private float openTime;
        private bool sticky;
        private bool openedWithTrigger;
        private readonly List<ReaderPage> pages = new List<ReaderPage>();
        private readonly List<string> bodyTexts = new List<string>();
        private readonly List<int> pageOf = new List<int>(), subOf = new List<int>();
        private readonly List<string> folios = new List<string>();
        private int spread, shown = -1;
        private readonly List<Renderer> hiddenRenderers = new List<Renderer>();
        private readonly List<Collider> hiddenColliders = new List<Collider>();
        private readonly List<Light> hiddenLights = new List<Light>();
        private float restoreAt = -1f;

        // ---- hoja que se pasa
        private enum LeafMode { None, Anim, Drag }
        private LeafMode leafMode;
        private int turnFrom, turnTo, turnFinal;
        private bool turnForward;
        private float animFrom, animTo, animT, leafAngle;
        // Altura agarrada (-1 abajo .. 1 arriba; 0 con el stick) y si la hoja la llevo la mano (vibra mas al pasar): hojear18.
        private float leafGrab;
        private bool dragTurn;
        private PageLeafMesh leafMesh;
        // Mano que pasa la hoja (la libre en la mano; en el atril, la que la agarro o barrio) y barrido de cada mano (libros23).
        private bool leafHand;
        private readonly PageSwipe swipeLeft = new PageSwipe(), swipeRight = new PageSwipe();
        private float lastTurnTime = float.NegativeInfinity;

        // ---- entrada
        private PlayerInteractor interactor;
        private PlayerInputReader reader;
        private InputAction leftStick, primaryLeft, primaryRight;
        private bool leftStickArmed = true;
        private bool cornerInside, cornerRight, cornerPinched;
        private float cornerEnter;
        private bool buttonArmed = true;

        // ---- modelo
        private Transform root, leftHalf, rightHalf, leftPage, rightPage, leafPivot;
        private Material coverMaterial, stackMaterial, paperMaterial, inkMaterial, leafMaterial, buttonMaterial, buttonHotMaterial;
        private TextMeshPro leftKicker, leftTitle, leftSub, leftCaption, hintText;
        private TextMeshPro rightKicker, rightHeading, body, folio;
        private TextMeshPro learnLabel, panelLabel;
        private MeshRenderer learnButton, panelButton;
        private MeshFilter glyphFilter;
        private Mesh glyphMesh;
        private readonly List<Vector3> glyphVertices = new List<Vector3>(512);
        private readonly List<int> glyphTriangles = new List<int>(768);

        // Botones en coordenadas de su mitad (X desde el lomo, Y desde el centro de la hoja).
        private static readonly Vector2 LearnCenter = new Vector2(PageWidth / 2f, -0.088f), LearnSize = new Vector2(0.13f, 0.022f);
        private static readonly Vector2 PanelCenter = new Vector2(-PageWidth / 2f, -0.088f), PanelSize = new Vector2(0.085f, 0.02f);

        // ---------------------------------------------------------------- API

        /// <summary>
        /// Abre el libro en la mano que acaba de apretar (la del rayo). Con el mismo libro abierto lo cierra. False si no se puede
        /// (sin jugador VR): el que llama abre el lector de siempre.
        /// </summary>
        public static bool TryOpenFromPress(GameObject book, string bookTitle, Color color, IReadOnlyList<ReaderPage> bookPages, Action learnAction)
        {
            var player = FindFirstObjectByType<PlayerInteractor>();
            if (player == null) return false;
            bool right = player.VrRayRight;
            Transform h = player.VrHandTransform(right);
            if (h == null) return false;
            bool opened = Open(book, bookTitle, color, bookPages, learnAction, h, right);
            if (opened && instance.open && !PlatformDetector.HandsActive && instance.reader != null)
                instance.openedWithTrigger = VrGrabInput.Held(instance.reader, right);
            // Pista de primeras veces (hojear18b): solo al abrirlo jugando, no desde el harness (no gasta las muestras).
            if (opened && instance.open) PageHints.Show(right ? HandType.Right : HandType.Left);
            return opened;
        }

        /// <summary>Abre un libro en esa mano (publico para el harness, que pasa una mano de prueba).</summary>
        public static bool Open(GameObject book, string bookTitle, Color color, IReadOnlyList<ReaderPage> bookPages, Action learnAction, Transform handTransform, bool right)
        {
            if (bookPages == null || bookPages.Count == 0 || handTransform == null) return false;
            if (instance == null) instance = new GameObject("LibroEnLaMano").AddComponent<VrHeldBook>();
            if (instance.open && instance.source == book && book != null) { instance.Close(); return true; }
            instance.Show(book, bookTitle, color, bookPages, learnAction, handTransform, right);
            return true;
        }

        /// <summary>
        /// Libro abierto en su primera doble pagina sobre el atril (libros23): reemplaza a la vista el libro cerrado
        /// <paramref name="book"/> (que sigue ahi: agarrarlo lo abre en la mano y entonces este se esconde). Se pasa la hoja
        /// barriendo con la mano o agarrando el borde, con cualquiera de las dos manos.
        /// </summary>
        public static VrHeldBook CreateOnLectern(GameObject book, string bookTitle, Color color, IReadOnlyList<ReaderPage> bookPages, Action learnAction)
        {
            if (book == null || bookPages == null || bookPages.Count == 0) return null;
            var view = new GameObject("LibroEnElAtril_" + book.name).AddComponent<VrHeldBook>();
            view.ShowOnLectern(book, bookTitle, color, bookPages, learnAction);
            return view;
        }

        /// <summary>True si es un libro de atril (no el de la mano).</summary>
        public bool IsLectern => lectern;

        /// <summary>Libro de atril cuyo libro esta ahora abierto en la mano (entonces no se ve en el atril).</summary>
        public bool LecternAway => lectern && instance != null && instance.open && instance.source == source;

        /// <summary>
        /// Harness (libros23): un barrido sintetico de 20 cm en 0,25 s sobre la doble pagina (derecha a izquierda si
        /// <paramref name="forward"/>), con el mismo <see cref="PageSwipe"/> que las manos; pasa la hoja en el acto. Devuelve el
        /// sentido detectado (+1 / -1 / 0).
        /// </summary>
        internal int HarnessSwipe(bool forward)
        {
            if (!open) return 0;
            FinishTurnNow();
            var swipe = new PageSwipe();
            float from = forward ? 0.1f : -0.1f, to = -from;
            int result = 0;
            for (int i = 0; i <= 24 && result == 0; i++)
                result = swipe.Sample(new Vector3(Mathf.Lerp(from, to, i / 24f), 0f, -0.03f), 100f + i * 0.25f / 24f, false, PageWidth, PageHeight);
            if (result != 0) { StartTurn(result); FinishTurnNow(); }
            return result;
        }

        /// <summary>
        /// Paginas nuevas (las notas cambian al leerlo) sin perder la hoja ni el estado de «Aprender»: lo usa el libro del atril.
        /// </summary>
        public void Refresh(IReadOnlyList<ReaderPage> bookPages)
        {
            if (!open || bookPages == null || bookPages.Count == 0) return;
            FinishTurnNow();
            pages.Clear();
            for (int i = 0; i < bookPages.Count; i++) pages.Add(bookPages[i]);
            Paginate();
            spread = Mathf.Clamp(spread, 0, pageOf.Count - 1);
            shown = -1;
            Render(spread);
        }

        /// <summary>
        /// Con las manos, el pellizco sobre el borde de un libro de atril no camina (llega como Gatillo): lo suma
        /// <see cref="VrPageFlip"/> al bloqueo de caminar.
        /// </summary>
        public static bool LecternClaimsWalk
        {
            get
            {
                for (int i = 0; i < lecterns.Count; i++) if (lecterns[i] != null && lecterns[i].lecternWalk) return true;
                return false;
            }
        }

        /// <summary>Doble pagina que se ve y cuantas hay.</summary>
        public int Spread => spread;
        public int SpreadCount => pageOf.Count;

        /// <summary>Texto de la pagina derecha que se ve (el cuerpo de esa doble pagina).</summary>
        public string BodyText => body != null ? body.text : "";

        /// <summary>Hoja del cuerpo que se ve (1 = la primera; TMP parte el texto largo en varias).</summary>
        public int BodySubPage => body != null ? body.pageToDisplay : 0;

        /// <summary>True si el boton «Aprender este conocimiento» esta a la vista.</summary>
        public bool LearnVisible => learnButton != null && learnButton.gameObject.activeSelf;

        /// <summary>Raiz del libro (para medir y capturar).</summary>
        public Transform Root => root;

        /// <summary>Pasa la hoja (+1 / -1) con la animacion. Publico para el harness.</summary>
        public void Turn(int delta) => StartTurn(delta);

        /// <summary>Termina en el acto la hoja que se esta pasando (el harness no espera la animacion).</summary>
        public void FinishTurnNow()
        {
            if (leafMode == LeafMode.None) return;
            leafAngle = turnFinal == turnTo ? (turnForward ? 180f : 0f) : (turnForward ? 0f : 180f);
            EndTurn();
        }

        /// <summary>Deja la hoja que se esta pasando quieta en <paramref name="angle"/> grados (0..180), para capturarla a mitad de camino.</summary>
        public void HoldLeafForHarness(float angle)
        {
            if (leafMode == LeafMode.None) return;
            leafAngle = Mathf.Clamp(angle, 0f, 180f);
            animFrom = leafAngle;
            animT = 0f;
            ApplyLeaf();
        }

        /// <summary>
        /// Harness (hojear18): agarra el borde (derecho si <paramref name="forward"/>) a la altura <paramref name="grab"/>, lleva la hoja a
        /// <paramref name="angle"/> grados, la suelta y termina en el acto. True si empezo a arrastrar (habia hoja para ese lado).
        /// </summary>
        internal bool HarnessDragTo(bool forward, float grab, float angle)
        {
            if (!open) return false;
            FinishTurnNow();
            BeginDrag(forward, grab);
            if (leafMode != LeafMode.Drag) return false;
            leafAngle = Mathf.Clamp(angle, 0f, 180f);
            ApplyLeaf();
            ReleaseDrag();
            FinishTurnNow();
            return true;
        }

        /// <summary>Pasa el libro al lector de siempre (panel en VR), en la misma pagina.</summary>
        public void ShowAsPanel()
        {
            if (!open) return;
            FinishTurnNow();
            int page = pageOf.Count > 0 ? pageOf[spread] : 0;
            string bookTitle = title;
            Action action = learned ? null : onLearn;
            var copy = new List<ReaderPage>(pages);
            if (!lectern) Close();
            if (!BookReaderUI.Open(bookTitle, copy, action)) return;
            for (int i = 0; i < page; i++) BookReaderUI.Instance.Turn(1);
        }

        /// <summary>Aprieta «Aprender este conocimiento» (si esta a la vista).</summary>
        public void PressLearn()
        {
            if (!open || !LearnVisible) return;
            learned = true;
            Action action = onLearn;
            onLearn = null;
            Haptics.Pulse(leafHand ? HandType.Right : HandType.Left, 0.4f, 0.08f);
            action?.Invoke();
            Render(spread);
        }

        /// <summary>
        /// Altura (m, en el mundo) de las mayusculas del cuerpo, medida sobre la malla de TMP (0 si no hay texto). Para el chequeo
        /// de legibilidad del smoke.
        /// </summary>
        public float MeasureCapHeight()
        {
            if (body == null) return 0f;
            body.ForceMeshUpdate();
            TMP_TextInfo info = body.textInfo;
            float best = 0f;
            for (int i = 0; i < info.characterCount; i++)
            {
                TMP_CharacterInfo c = info.characterInfo[i];
                if (!c.isVisible || "HTEFILNMKXZ".IndexOf(c.character) < 0) continue;
                best = c.topLeft.y - c.bottomLeft.y;
                break;
            }
            return best * body.transform.lossyScale.y;
        }

        public void Close()
        {
            if (!open) return;
            FinishTurnNow();
            open = false;
            if (root != null)
            {
                root.SetParent(transform, false);
                root.gameObject.SetActive(false);
            }
            // El libro del atril vuelve un rato despues: el mismo apretón que cierra no lo vuelve a abrir.
            restoreAt = Time.unscaledTime + 0.3f;
            for (int i = 0; i < hiddenRenderers.Count; i++) if (hiddenRenderers[i] != null) hiddenRenderers[i].enabled = true;
            for (int i = 0; i < hiddenLights.Count; i++) if (hiddenLights[i] != null) hiddenLights[i].enabled = true;
            hiddenRenderers.Clear();
            hiddenLights.Clear();
            SetClaims(false);
            EnableActions(false);
            source = null;
            hand = null;
            onLearn = null;
            OpenChanged?.Invoke(false);
        }

        // ---------------------------------------------------------------- abrir

        private void Show(GameObject book, string bookTitle, Color color, IReadOnlyList<ReaderPage> bookPages, Action learnAction, Transform handTransform, bool right)
        {
            if (open) Close();
            RestoreColliders();
            if (!built) Build();
            if (interactor == null) interactor = FindFirstObjectByType<PlayerInteractor>();
            if (reader == null) reader = FindFirstObjectByType<PlayerInputReader>();

            source = book;
            hand = handTransform;
            holdRight = right;
            leafHand = !right;
            title = bookTitle;
            onLearn = learnAction;
            learned = learnAction == null;
            openFrame = Time.frameCount;
            openTime = Time.unscaledTime;
            sticky = false;
            openedWithTrigger = false;
            cornerInside = false;
            buttonArmed = false;
            leafMode = LeafMode.None;
            leafPivot.gameObject.SetActive(false);

            pages.Clear();
            for (int i = 0; i < bookPages.Count; i++) pages.Add(bookPages[i]);
            coverMaterial.color = color;
            if (coverMaterial.HasProperty("_BaseColor")) coverMaterial.SetColor("_BaseColor", color);

            // Libro del atril: se oculta mientras esta en la mano.
            if (book != null)
            {
                foreach (Renderer r in book.GetComponentsInChildren<Renderer>(false)) if (r.enabled) { r.enabled = false; hiddenRenderers.Add(r); }
                foreach (Collider c in book.GetComponentsInChildren<Collider>(false)) if (c.enabled) { c.enabled = false; hiddenColliders.Add(c); }
                foreach (Light l in book.GetComponentsInChildren<Light>(false)) if (l.enabled) { l.enabled = false; hiddenLights.Add(l); }
            }

            // En la mano, de frente a los ojos.
            root.gameObject.SetActive(true);
            Camera eye = Camera.main;
            Vector3 position = hand.position + Vector3.up * HandLift;
            Vector3 away = eye != null ? position - eye.transform.position : hand.forward;
            away.y *= 0.5f;
            if (away.sqrMagnitude < 0.0004f) away = Vector3.forward;
            root.SetParent(hand, true);
            root.SetPositionAndRotation(position, Quaternion.LookRotation(away, Vector3.up));

            Paginate();
            spread = 0;
            shown = -1;
            Render(0);
            open = true;
            SetClaims(true);
            EnableActions(true);
            Haptics.Pulse(right ? HandType.Right : HandType.Left, 0.25f, 0.06f);
            OpenChanged?.Invoke(true);
        }

        private void ShowOnLectern(GameObject book, string bookTitle, Color color, IReadOnlyList<ReaderPage> bookPages, Action learnAction)
        {
            lectern = true;
            if (!built) Build();
            source = book;
            title = bookTitle;
            onLearn = learnAction;
            learned = learnAction == null;
            leafMode = LeafMode.None;
            leafPivot.gameObject.SetActive(false);
            pages.Clear();
            for (int i = 0; i < bookPages.Count; i++) pages.Add(bookPages[i]);
            coverMaterial.color = color;
            if (coverMaterial.HasProperty("_BaseColor")) coverMaterial.SetColor("_BaseColor", color);

            // El libro cerrado (y su contorno) no se ve: en su lugar queda este, abierto. Su collider sigue (agarrarlo lo abre en la mano).
            foreach (Renderer r in book.GetComponentsInChildren<Renderer>(true)) r.enabled = false;

            // Acostado sobre la tabla: la normal es el «arriba» del libro cerrado que mira al cielo y la hoja se lee desde el lado bajo
            // de la tabla (donde se para quien lee), con el borde de arriba hacia lo alto.
            Transform b = book.transform;
            Vector3 n = b.up.y >= 0f ? b.up : -b.up;
            Vector3 upSlope = Vector3.ProjectOnPlane(Vector3.up, n);
            if (upSlope.sqrMagnitude < 1e-4f) upSlope = Vector3.ProjectOnPlane(b.forward, n);
            root.SetParent(transform, false);
            root.SetPositionAndRotation(b.position + n * LecternLift, Quaternion.LookRotation(-n, upSlope.normalized));
            root.gameObject.SetActive(true);
            // Sin «Ver en panel» (en PC se lee con E; en VR, agarrandolo): un barrido no lo aprieta sin querer.
            panelButton.gameObject.SetActive(false);
            hintSet = false;
            RefreshHint();

            Paginate();
            spread = 0;
            shown = -1;
            Render(0);
            open = true;
            lecterns.Add(this);
        }

        /// <summary>Textos del cuerpo (con la nota al pie) y cuantas hojas ocupa cada uno: una doble pagina por hoja de cuerpo.</summary>
        private void Paginate()
        {
            bodyTexts.Clear();
            pageOf.Clear();
            subOf.Clear();
            folios.Clear();
            for (int p = 0; p < pages.Count; p++)
            {
                ReaderPage page = pages[p];
                string text = page.Body ?? "";
                if (!string.IsNullOrEmpty(page.Tip))
                    text = (text.Length > 0 ? text + "\n\n" : "") + $"<i>{page.Tip}</i>";
                if (!string.IsNullOrEmpty(page.Note))
                    text = (text.Length > 0 ? text + "\n\n" : "") + $"<i><color={GrimoireTexts.Faded}>{page.Note}</color></i>";
                bodyTexts.Add(text);
                body.text = text;
                body.pageToDisplay = 1;
                body.ForceMeshUpdate();
                int count = Mathf.Max(1, body.textInfo.pageCount);
                for (int s = 0; s < count; s++) { pageOf.Add(p); subOf.Add(s); }
            }
            for (int i = 0; i < pageOf.Count; i++) folios.Add($"— {i + 1} / {pageOf.Count} —");
        }

        // ---------------------------------------------------------------- dibujar una doble pagina

        private void Render(int index)
        {
            if (pageOf.Count == 0) return;
            index = Mathf.Clamp(index, 0, pageOf.Count - 1);
            shown = index;
            int p = pageOf[index], sub = subOf[index];
            ReaderPage page = pages[p];
            bool last = index == pageOf.Count - 1;
            GlyphDictionaryAsset dictionary = BookReaderUI.Dictionary;
            GlyphEntry entry = !string.IsNullOrEmpty(page.GlyphId) && dictionary != null ? dictionary.Dictionary.Get(page.GlyphId) : null;
            bool isCover = entry == null && !string.IsNullOrEmpty(page.CoverTitle);

            // Izquierda: glifo, portada o titulo grande.
            if (entry != null)
            {
                SetText(leftKicker, entry.Kind == GlyphKind.Sigil ? "SIGILO" : entry.Kind == GlyphKind.Sign ? "SIGNO" : null);
                SetText(leftTitle, null);
                SetText(leftSub, null);
                SetText(leftCaption, page.Heading);
                DrawGlyph(entry.TemplateStrokes);
            }
            else if (page.Strokes != null)
            {
                // Sello de un hechizo o de un portal (KI-208): dibujo con su nombre al pie, como un glifo.
                SetText(leftKicker, page.Kicker);
                SetText(leftTitle, null);
                SetText(leftSub, null);
                SetText(leftCaption, page.Heading);
                DrawGlyph(page.Strokes);
            }
            else
            {
                SetText(leftKicker, isCover ? "TRATADO" : page.Kicker);
                SetText(leftTitle, isCover ? page.CoverTitle : page.Heading);
                SetText(leftSub, isCover ? page.CoverSubtitle : null);
                SetText(leftCaption, null);
                DrawGlyph(null);
            }

            // Derecha: texto (la hoja que toca del cuerpo).
            string kicker = !string.IsNullOrEmpty(page.Kicker) ? page.Kicker : entry != null ? (entry.Kind == GlyphKind.Sigil ? "Sigilo" : "Signo") : null;
            SetText(rightKicker, sub == 0 ? kicker : null);
            SetText(rightHeading, sub == 0 ? page.Heading : null);
            body.text = bodyTexts[p];
            body.pageToDisplay = sub + 1;
            folio.text = folios[index];

            bool canLearn = last && !learned && onLearn != null;
            learnButton.gameObject.SetActive(canLearn);
            learnLabel.text = "Aprender este conocimiento";
        }

        private static void SetText(TextMeshPro label, string text)
        {
            bool on = !string.IsNullOrEmpty(text);
            if (label.gameObject.activeSelf != on) label.gameObject.SetActive(on);
            if (on) label.text = text;
        }

        /// <summary>Trazos de plantilla del glifo como cintas de tinta sobre la pagina izquierda (se arma al cambiar de hoja).</summary>
        private void DrawGlyph(List<List<Vector2>> strokes)
        {
            glyphVertices.Clear();
            glyphTriangles.Clear();
            if (strokes != null)
            {
                const float Size = 0.11f, Width = 0.0032f;
                var center = new Vector2(0f, 0.005f);
                for (int s = 0; s < strokes.Count; s++)
                {
                    List<Vector2> stroke = strokes[s];
                    for (int i = 0; i + 1 < stroke.Count; i++)
                    {
                        Vector2 a = center + (stroke[i] - new Vector2(0.5f, 0.5f)) * Size;
                        Vector2 b = center + (stroke[i + 1] - new Vector2(0.5f, 0.5f)) * Size;
                        Vector2 dir = b - a;
                        if (dir.sqrMagnitude < 1e-10f) continue;
                        Vector2 n = new Vector2(-dir.y, dir.x).normalized * (Width / 2f);
                        // Se alarga medio ancho en cada punta: las uniones quedan sin huecos.
                        Vector2 along = dir.normalized * (Width / 2f);
                        int v = glyphVertices.Count;
                        glyphVertices.Add(a - along - n);
                        glyphVertices.Add(a - along + n);
                        glyphVertices.Add(b + along + n);
                        glyphVertices.Add(b + along - n);
                        glyphTriangles.Add(v); glyphTriangles.Add(v + 1); glyphTriangles.Add(v + 2);
                        glyphTriangles.Add(v); glyphTriangles.Add(v + 2); glyphTriangles.Add(v + 3);
                    }
                }
            }
            glyphMesh.Clear();
            glyphMesh.SetVertices(glyphVertices);
            glyphMesh.SetTriangles(glyphTriangles, 0);
            glyphMesh.RecalculateBounds();
            glyphFilter.gameObject.SetActive(glyphVertices.Count > 0);
        }

        // ---------------------------------------------------------------- cuadro a cuadro

        /// <summary>Pie del libro en la mano, con mandos y con las manos (libros24: la hoja va con el gatillo de arriba o el pellizco).</summary>
        private const string HeldHintVr = GrimoireTexts.BookHintTurn + "  ·  " + GrimoireTexts.BookHintPanel;
        private const string HeldHintHands = GrimoireTexts.BookHintTurnHands + "  ·  " + GrimoireTexts.BookHintPanelHands; // ui25-textos (B5)
        private bool hintSet, hintHands;

        /// <summary>Pone la pista del pie segun el modo (atril o mano; mandos o manos). Solo cambia el texto si cambio el modo.</summary>
        private void RefreshHint()
        {
            if (hintText == null) return;
            bool hands = PlatformDetector.HandsActive;
            if (hintSet && hands == hintHands) return;
            hintSet = true;
            hintHands = hands;
            if (lectern) hintText.text = !PlatformDetector.IsVR ? GrimoireTexts.LecternHintPc : hands ? GrimoireTexts.LecternHintHands : GrimoireTexts.LecternHintVr;
            else hintText.text = hands ? HeldHintHands : HeldHintVr;
        }

        private void Update()
        {
            RefreshHint();
            if (lectern) { UpdateLectern(); return; }
            if (!open)
            {
                if (restoreAt > 0f && Time.unscaledTime >= restoreAt) RestoreColliders();
                return;
            }
            if (hand == null || (source == null && !ReferenceEquals(source, null)) || !hand.gameObject.activeInHierarchy)
            {
                // El libro colgaba de la mano: si la mano se destruyó (salir o entrar a una sala, respawn), se llevó root, la hoja y los
                // textos. Este objeto quedaba con built = true y referencias muertas, y ningún libro se volvía a abrir en la mano. Se
                // destruye entero: OnDestroy libera lo suyo y suelta instance, y el próximo Open arma uno nuevo.
                bool lost = root == null;
                if (lost) leafMode = LeafMode.None; // la hoja ya no existe: Close no la termina de pasar
                Close();
                if (lost) Destroy(gameObject);
                return;
            }
            UpdateLeaf();
            if (reader == null || !PlatformDetector.IsVR) return;

            // Agarre de la mano que lo sostiene: soltar cierra; un toque corto lo deja «pegado» hasta el proximo apretón.
            bool up = holdRight ? reader.VrGripUpRight : reader.VrGripUpLeft;
            bool down = holdRight ? reader.VrGripDownRight : reader.VrGripDownLeft;
            if (openedWithTrigger)
            {
                if (Time.frameCount != openFrame && reader.Gate == InputGate.Full
                    && (PlatformDetector.HandsActive || !VrGrabInput.Held(reader, holdRight)))
                {
                    Close();
                    return;
                }
            }
            else if (Time.frameCount != openFrame)
            {
                if (sticky && down) { Close(); return; }
                if (!sticky && (up || !reader.VrGripHeld(holdRight)))
                {
                    if (HeldBookMath.ClosesOnRelease(Time.unscaledTime - openTime, sticky)) { Close(); return; }
                    sticky = true;
                }
            }

            // A / X de esa mano: al panel.
            InputAction primary = holdRight ? primaryRight : primaryLeft;
            if (primary != null && primary.WasPressedThisFrame()) { ShowAsPanel(); return; }

            // Stick: el derecho siempre; con el libro en la izquierda, también su stick.
            int delta = reader.VrFlickX;
            if (delta == 0 && !holdRight && leftStick != null)
            {
                Vector2 s = leftStick.ReadValue<Vector2>();
                if (!leftStickArmed) { if (s.magnitude < 0.35f) leftStickArmed = true; }
                else if (Mathf.Abs(s.x) > 0.75f && Mathf.Abs(s.x) > Mathf.Abs(s.y)) { leftStickArmed = false; delta = s.x > 0f ? 1 : -1; }
            }
            if (delta != 0) StartTurn(delta);

            HandleHand(!holdRight);
        }

        /// <summary>
        /// Libro de atril: se esconde mientras esta en la mano; si no, cualquiera de las dos manos lo hojea (barrido o borde) y la
        /// primera vez que una mano se acerca sale la pista de primeras veces.
        /// </summary>
        private void UpdateLectern()
        {
            if (source == null) { Destroy(gameObject); return; }
            bool away = instance != null && instance.open && instance.source == source;
            if (root.gameObject.activeSelf == away)
            {
                root.gameObject.SetActive(!away);
                if (away) FinishTurnNow();
            }
            if (away) { lecternWalk = false; return; }
            UpdateLeaf();
            if (!PlatformDetector.IsVR) return;
            if (interactor == null || reader == null)
            {
                if (Time.unscaledTime < nextFind) return;
                nextFind = Time.unscaledTime + 1f;
                if (interactor == null) interactor = FindFirstObjectByType<PlayerInteractor>();
                if (reader == null) reader = FindFirstObjectByType<PlayerInputReader>();
                if (interactor == null || reader == null) return;
            }

            float near = Mathf.Min(Vector3.Distance(FingerTip(false), root.position), Vector3.Distance(FingerTip(true), root.position));
            if (near > LecternReach && leafMode != LeafMode.Drag)
            {
                swipeLeft.Reset();
                swipeRight.Reset();
                cornerInside = false;
                lecternWalk = false;
                if (near > LecternHintFar) lecternHint = false;
                return;
            }
            if (!lecternHint && near < LecternHintNear)
            {
                lecternHint = true;
                bool closer = Vector3.Distance(FingerTip(true), root.position) <= Vector3.Distance(FingerTip(false), root.position);
                PageHints.Show(closer ? HandType.Right : HandType.Left);
            }

            if (leafMode == LeafMode.Drag) HandleHand(leafHand);
            else
            {
                HandleHand(true);
                if (leafMode != LeafMode.Drag) HandleHand(false);
            }
            lecternWalk = PlatformDetector.HandsActive && (leafMode == LeafMode.Drag
                || InEdge(interactor.VrGrabPoint(true), true, out _) || InEdge(interactor.VrGrabPoint(true), false, out _)
                || InEdge(interactor.VrGrabPoint(false), true, out _) || InEdge(interactor.VrGrabPoint(false), false, out _));
        }

        /// <summary>
        /// Una mano libre (la otra, con el libro en la mano; cualquiera, en el atril): tocar botones y esquinas con el dedo, apuntar y
        /// apretar el Gatillo de arriba, agarrar el borde de una hoja (Gatillo de arriba con mandos desde libros24, pellizco con las
        /// manos; <see cref="LeafGrabRule"/>) y arrastrarla al otro lado (hojear18: pasa si cruza la mitad, si no vuelve) o barrer la
        /// pagina sin agarrar (libros23, <see cref="PageSwipe"/>). El Gatillo de abajo no pasa por aca: agarra el libro.
        /// </summary>
        private void HandleHand(bool other)
        {
            if (interactor == null) return;
            Vector3 tip = FingerTip(other);
            Vector3 grabPoint = interactor.VrGrabPoint(other);
            bool pinch = PageGrabInput.Held(interactor, reader, other);
            bool pinchDown = PageGrabInput.Down(interactor, reader, other);

            // Arrastrando la hoja: sigue a la mano hasta soltar.
            if (leafMode == LeafMode.Drag)
            {
                if (pinch)
                {
                    leafAngle = HeldBookMath.LeafAngle(root.InverseTransformPoint(grabPoint));
                    ApplyLeaf();
                    return;
                }
                ReleaseDrag();
                return;
            }

            Vector3 inRight = rightHalf.InverseTransformPoint(tip);
            Vector3 inLeft = leftHalf.InverseTransformPoint(tip);
            bool edgeR = InEdge(grabPoint, true, out float grabR);
            bool edgeL = InEdge(grabPoint, false, out float grabL);

            // Botones: tocar con el dedo (al apoyar) o apuntar con el rayo y apretar el Gatillo. Sobre el borde no: ahi se agarra la hoja.
            bool touchLearn = LearnVisible && !edgeR && HeldBookMath.Touches(inRight, LearnCenter, LearnSize);
            bool onPanel = !edgeL && HeldBookMath.Touches(inLeft, PanelCenter, PanelSize);
            bool rayLearn = false, rayPanel = false;
            Ray ray = interactor.VrPointerRay(other);
            if (HeldBookMath.RayOnPage(rightHalf.InverseTransformPoint(ray.origin), rightHalf.InverseTransformDirection(ray.direction), RayReach, out Vector3 hitR))
                rayLearn = LearnVisible && HeldBookMath.Touches(hitR, LearnCenter, LearnSize);
            if (HeldBookMath.RayOnPage(leftHalf.InverseTransformPoint(ray.origin), leftHalf.InverseTransformDirection(ray.direction), RayReach, out Vector3 hitL))
                rayPanel = HeldBookMath.Touches(hitL, PanelCenter, PanelSize);
            SetHot(learnButton, touchLearn || rayLearn);
            SetHot(panelButton, onPanel || rayPanel);
            if (!touchLearn && !onPanel) buttonArmed = true;
            if ((touchLearn && buttonArmed) || (rayLearn && pinchDown)) { buttonArmed = false; PressLearn(); return; }
            if ((onPanel && buttonArmed) || (rayPanel && pinchDown)) { buttonArmed = false; ShowAsPanel(); return; }

            // Borde o esquina de la hoja: agarrar y arrastrar. El derecho pasa a la siguiente, el izquierdo vuelve a la anterior.
            if (leafMode == LeafMode.None && LeafGrabRule.TakesLeaf(pinchDown, interactor.VrHandFreeForPage(other), edgeR || edgeL))
            {
                cornerPinched = true;
                leafHand = other;
                BeginDrag(edgeR, edgeR ? grabR : grabL);
                return;
            }

            // Barrido sin agarrar (libros23): con mandos, solo si esa mano no sostiene nada. La profundidad se mide desde las hojas,
            // que se abren en V: la de afuera queda mas cerca de los ojos.
            Vector3 swipeAt = root.InverseTransformPoint(tip);
            swipeAt.z += Mathf.Abs(swipeAt.x) * SpreadTan;
            bool grabbing = pinch || (!PlatformDetector.HandsActive && !interactor.VrHandFreeForPage(other));
            int swipe = (other ? swipeRight : swipeLeft).Sample(swipeAt, Time.unscaledTime, grabbing, PageWidth, PageHeight);
            if (swipe != 0 && leafMode != LeafMode.Drag)
            {
                cornerInside = false;
                leafHand = other;
                StartTurn(swipe);
                return;
            }

            // Esquina de abajo: tocar y retirar sin agarrar = pasar la hoja.
            bool inR = HeldBookMath.InCorner(inRight, true, PageWidth, PageHeight);
            bool inL = HeldBookMath.InCorner(inLeft, false, PageWidth, PageHeight);
            bool inside = inR || inL;
            if (inside && !cornerInside)
            {
                cornerInside = true;
                cornerRight = inR;
                cornerPinched = false;
                cornerEnter = Time.unscaledTime;
            }
            if (cornerInside && !inside)
            {
                cornerInside = false;
                // Solo si la mano se retiro de la hoja (no si se deslizo afuera barriendo) y no recien paso otra.
                Vector3 l = cornerRight ? inRight : inLeft;
                bool withdrew = HeldBookMath.InCorner(new Vector3(l.x, l.y, 0f), cornerRight, PageWidth, PageHeight);
                if (withdrew && !cornerPinched && !pinch && Time.unscaledTime - cornerEnter < 1.2f
                    && cornerEnter - lastTurnTime > PageSwipe.Cooldown)
                {
                    leafHand = other;
                    StartTurn(cornerRight ? 1 : -1);
                }
            }
        }

        /// <summary>
        /// True si el punto esta sobre el borde libre (o una esquina) de la pagina derecha (<paramref name="right"/>) o izquierda y hay
        /// hoja para pasar hacia ese lado; <paramref name="grab"/> = altura agarrada (-1..1).
        /// </summary>
        private bool InEdge(Vector3 world, bool right, out float grab)
        {
            grab = 0f;
            if (right ? spread >= pageOf.Count - 1 : spread <= 0) return false;
            Vector3 l = (right ? rightHalf : leftHalf).InverseTransformPoint(world);
            if (!PageFlipMath.InGrabZone(right ? l.x : -l.x, l.y, l.z, PageWidth, HalfH)) return false;
            grab = PageFlipMath.GrabHeight(l.y, HalfH);
            return true;
        }

        /// <summary>
        /// True si el boton de la hoja de esa mano (Gatillo de arriba, libros24) es de la hoja del libro este cuadro: la esta arrastrando, o lo acaba de apretar sobre
        /// el borde (hojear18). Lo consulta el interactor (via <see cref="VrPageFlip.ClaimsGrab"/>) para no agarrar ni dibujar con el.
        /// </summary>
        public static bool ClaimsGrab(bool right)
        {
            for (int i = 0; i < lecterns.Count; i++)
                if (lecterns[i] != null && lecterns[i].LecternClaims(right)) return true;
            if (instance == null || !instance.open || right == instance.holdRight || instance.interactor == null) return false;
            if (instance.leafMode == LeafMode.Drag) return true;
            if (!PageGrabInput.Down(instance.interactor, instance.reader, right)) return false;
            Vector3 p = instance.interactor.VrGrabPoint(right);
            return LeafGrabRule.TakesLeaf(true, instance.interactor.VrHandFreeForPage(right), instance.InEdge(p, true, out _) || instance.InEdge(p, false, out _));
        }

        /// <summary>Libro de atril: el boton de la hoja de esa mano (Gatillo de arriba) es de la hoja (la arrastra, o lo acaba de apretar sobre el borde).</summary>
        private bool LecternClaims(bool right)
        {
            if (!open || interactor == null || !root.gameObject.activeSelf || !PlatformDetector.IsVR) return false;
            if (leafMode == LeafMode.Drag) return right == leafHand;
            if (!PageGrabInput.Down(interactor, reader, right)) return false;
            Vector3 p = interactor.VrGrabPoint(right);
            return LeafGrabRule.TakesLeaf(true, interactor.VrHandFreeForPage(right), InEdge(p, true, out _) || InEdge(p, false, out _));
        }

        private Vector3 FingerTip(bool right)
        {
            if (PlatformDetector.HandsActive)
            {
                Vector3 tip = interactor.VrIndexTip(right);
                if (tip != Vector3.zero) return tip;
            }
            Transform h = interactor.VrHandTransform(right);
            return h != null ? h.position + h.forward * 0.07f : new Vector3(0f, -1000f, 0f);
        }

        private void SetHot(MeshRenderer button, bool hot)
        {
            Material want = hot ? buttonHotMaterial : buttonMaterial;
            if (button.sharedMaterial != want) button.sharedMaterial = want;
        }

        // ---------------------------------------------------------------- pasar la hoja

        private bool StartTurn(int delta)
        {
            if (!open || delta == 0) return false;
            if (leafMode == LeafMode.Drag) return false;
            if (leafMode == LeafMode.Anim) FinishTurnNow();
            int target = HeldBookMath.Step(spread, delta, pageOf.Count);
            if (target == spread) return false;
            turnFrom = spread;
            turnTo = target;
            turnFinal = target;
            turnForward = delta > 0;
            animFrom = turnForward ? 0f : 180f;
            animTo = turnForward ? 180f : 0f;
            animT = 0f;
            leafAngle = animFrom;
            leafGrab = 0f;
            dragTurn = false;
            leafMode = LeafMode.Anim;
            leafPivot.gameObject.SetActive(true);
            MarkTurn();
            ApplyLeaf();
            return true;
        }

        private void BeginDrag(bool forward, float grab)
        {
            int target = HeldBookMath.Step(spread, forward ? 1 : -1, pageOf.Count);
            if (target == spread) return;
            turnFrom = spread;
            turnTo = target;
            turnForward = forward;
            leafAngle = forward ? 0f : 180f;
            leafGrab = grab;
            dragTurn = true;
            leafMode = LeafMode.Drag;
            leafPivot.gameObject.SetActive(true);
            Haptics.Pulse(leafHand ? HandType.Right : HandType.Left, 0.2f, 0.04f);
            MarkTurn();
            ApplyLeaf();
        }

        /// <summary>Paso una hoja (de cualquier forma): los barridos y la esquina esperan un momento para no pasar otra encima.</summary>
        private void MarkTurn()
        {
            lastTurnTime = Time.unscaledTime;
            swipeLeft.Block(lastTurnTime);
            swipeRight.Block(lastTurnTime);
        }

        private void ReleaseDrag()
        {
            bool completes = HeldBookMath.Completes(leafAngle, turnForward);
            turnFinal = completes ? turnTo : turnFrom;
            animFrom = leafAngle;
            animTo = completes == turnForward ? 180f : 0f;
            animT = 0f;
            leafMode = LeafMode.Anim;
        }

        private void UpdateLeaf()
        {
            if (leafMode != LeafMode.Anim) return;
            float span = Mathf.Abs(animTo - animFrom) / 180f;
            animT += span <= 0.001f ? 1f : Time.unscaledDeltaTime / (HeldBookMath.TurnSeconds * span);
            leafAngle = HeldBookMath.AnimatedAngle(animFrom, animTo, animT);
            ApplyLeaf();
            if (animT >= 1f) EndTurn();
        }

        private void ApplyLeaf()
        {
            // La hoja va de una pagina a la otra: a 0 grados apoyada en la derecha (inclinada como ella), a 180 en la izquierda.
            // La malla se dobla sola (hojear18): el pivote queda quieto en el lomo y cada tramo toma su angulo.
            leafMesh.Pose(leafAngle, leafGrab, turnForward, SpreadAngle);
            int visible = HeldBookMath.VisibleSpread(turnFrom, turnTo, leafAngle, turnForward);
            if (visible != shown) Render(visible);
        }

        private void EndTurn()
        {
            bool turned = turnFinal != spread;
            spread = turnFinal;
            leafMode = LeafMode.None;
            leafPivot.gameObject.SetActive(false);
            if (shown != spread) Render(spread);
            if (turned)
            {
                // La hoja que paso la mano vibra en esa mano (hojear18); con el stick, suave en la que sostiene el libro.
                if (dragTurn || lectern) Haptics.Pulse(leafHand ? HandType.Right : HandType.Left, dragTurn ? 0.45f : 0.25f, dragTurn ? 0.07f : 0.04f);
                else Haptics.Pulse(holdRight ? HandType.Right : HandType.Left, 0.15f, 0.03f);
                PageTurned?.Invoke();
                if (PlatformDetector.IsVR) PageHints.Done(); // el harness (PC) no la da por aprendida
            }
        }

        // ---------------------------------------------------------------- entrada propia y reclamos

        private void EnableActions(bool on)
        {
            if (leftStick == null)
            {
                leftStick = new InputAction("LibroStickIzq", InputActionType.Value);
                leftStick.AddBinding("<XRController>{LeftHand}/thumbstick");
                primaryLeft = new InputAction("LibroX", InputActionType.Button);
                primaryLeft.AddBinding("<XRController>{LeftHand}/primaryButton");
                primaryRight = new InputAction("LibroA", InputActionType.Button);
                primaryRight.AddBinding("<XRController>{RightHand}/primaryButton");
            }
            if (on) { leftStick.Enable(); primaryLeft.Enable(); primaryRight.Enable(); leftStickArmed = false; }
            else { leftStick.Disable(); primaryLeft.Disable(); primaryRight.Disable(); }
        }

        /// <summary>Mientras se lee, A / X de la mano que sostiene el libro no saltan ni deshacen (son del libro).</summary>
        private void SetClaims(bool on)
        {
            // Manos: el pellizco de la mano libre no camina mientras se lee (llega como Gatillo, para pellizcar la hoja).
            VrHandInput.WalkBlocked = on;
            if (reader == null) return;
            reader.VrPrimaryClaimedLeft = on && !holdRight;
            reader.VrPrimaryClaimedRight = on && holdRight;
        }

        private void RestoreColliders()
        {
            restoreAt = -1f;
            for (int i = 0; i < hiddenColliders.Count; i++) if (hiddenColliders[i] != null) hiddenColliders[i].enabled = true;
            hiddenColliders.Clear();
        }

        private void OnDestroy()
        {
            if (open && !lectern) Close();
            RestoreColliders();
            leftStick?.Dispose();
            primaryLeft?.Dispose();
            primaryRight?.Dispose();
            if (glyphMesh != null) Destroy(glyphMesh);
            leafMesh?.Destroy();
            DestroyMaterial(coverMaterial); DestroyMaterial(stackMaterial); DestroyMaterial(paperMaterial); DestroyMaterial(inkMaterial);
            DestroyMaterial(leafMaterial); DestroyMaterial(buttonMaterial); DestroyMaterial(buttonHotMaterial);
            if (instance == this) instance = null;
            lecterns.Remove(this);
        }

        private static void DestroyMaterial(Material m)
        {
            if (m != null) Destroy(m);
        }

        // ---------------------------------------------------------------- modelo (una sola vez)

        private void Build()
        {
            built = true;
            // Materiales que URP dibuja tambien en la build (KI-178): plantillas de Resources. Hojas sin luz, para leerse igual en
            // la torre a oscuras; son opacas, asi que el texto (TMP, transparente) se dibuja encima y la hoja que se pasa lo tapa.
            coverMaterial = RuntimeMaterials.Lit(new Color(0.5f, 0.3f, 0.2f), "LibroTapa");
            stackMaterial = RuntimeMaterials.Lit(EdgeColor, "LibroCanto");
            paperMaterial = RuntimeMaterials.Unlit(PaperColor, "LibroHoja");
            inkMaterial = RuntimeMaterials.Unlit(GrimoireTexts.Ink, "LibroTinta");
            buttonMaterial = RuntimeMaterials.Unlit(ButtonColor, "LibroBoton");
            buttonHotMaterial = RuntimeMaterials.Unlit(ButtonHotColor, "LibroBotonActivo");
            leafMaterial = RuntimeMaterials.Unlit(LeafColor, "LibroHojaQueSePasa");

            root = new GameObject("Libro").transform;
            root.SetParent(transform, false);
            leftHalf = BuildHalf(false, out leftPage);
            rightHalf = BuildHalf(true, out rightPage);

            // Lomo.
            float h = PageHeight + 2f * CoverMargin;
            Transform spine = Primitive("Lomo", PrimitiveType.Cylinder, root, new Vector3(0f, 0f, StackDepth + CoverThickness * 0.5f),
                new Vector3(0.03f, h / 2f, 0.018f), coverMaterial);
            spine.localRotation = Quaternion.identity;

            // Hoja que se pasa: sale del lomo y se dobla mientras gira (PageLeafMesh); el dorso es la segunda cara de la malla.
            leafPivot = new GameObject("HojaQueSePasa").transform;
            leafPivot.SetParent(root, false);
            leafPivot.localPosition = new Vector3(0f, 0f, -0.0025f);
            // Una malla que se dobla (hojear18): frente y dorso con el mismo papel.
            leafMesh = new PageLeafMesh("HojaQueSePasa", PageWidth, PageHeight);
            leafPivot.gameObject.AddComponent<MeshFilter>().sharedMesh = leafMesh.Mesh;
            var leafRenderer = leafPivot.gameObject.AddComponent<MeshRenderer>();
            leafRenderer.sharedMaterials = new[] { leafMaterial, leafMaterial };
            leafRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            leafPivot.gameObject.SetActive(false);

            // Pagina izquierda: glifo, portada o titulo, y el boton «Ver en panel».
            leftKicker = Text("Antetitulo", leftPage, new Vector2(0f, 0.094f), new Vector2(ContentWidth, 0.014f), KickerSize, TextAlignmentOptions.Center, true);
            leftTitle = Text("Titulo", leftPage, new Vector2(0f, 0.035f), new Vector2(ContentWidth, 0.075f), CoverSize, TextAlignmentOptions.Center, false);
            leftTitle.enableAutoSizing = true;
            leftTitle.fontSizeMax = CoverSize;
            leftTitle.fontSizeMin = CoverSize * 0.5f;
            leftSub = Text("Subtitulo", leftPage, new Vector2(0f, -0.025f), new Vector2(ContentWidth, 0.03f), SmallSize * 1.15f, TextAlignmentOptions.Center, true);
            leftCaption = Text("Leyenda", leftPage, new Vector2(0f, -0.06f), new Vector2(ContentWidth, 0.02f), HeadingSize * 0.85f, TextAlignmentOptions.Center, false);
            hintText = Text("Pista", leftPage, new Vector2(0f, -0.106f), new Vector2(ContentWidth, 0.012f), SmallSize * 0.85f, TextAlignmentOptions.Center, true);
            hintSet = false;
            RefreshHint();
            // La pista crecio con «arrastrá el borde» (hojear18): se achica sola para entrar en una linea.
            hintText.enableAutoSizing = true;
            hintText.fontSizeMax = SmallSize * 0.85f;
            hintText.fontSizeMin = SmallSize * 0.5f;

            var glyph = new GameObject("Glifo", typeof(MeshFilter), typeof(MeshRenderer));
            glyph.transform.SetParent(leftPage, false);
            glyph.transform.localPosition = new Vector3(0f, 0f, -0.0009f);
            glyphFilter = glyph.GetComponent<MeshFilter>();
            glyphMesh = new Mesh { name = "GlifoLibro" };
            glyphMesh.MarkDynamic();
            glyphFilter.sharedMesh = glyphMesh;
            var glyphRenderer = glyph.GetComponent<MeshRenderer>();
            glyphRenderer.sharedMaterial = inkMaterial;
            glyphRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            panelButton = Button("BotonPanel", leftPage, new Vector2(PanelCenter.x + PageWidth / 2f, PanelCenter.y), PanelSize, out panelLabel);
            panelLabel.text = "Ver en panel";

            // Pagina derecha: antetitulo, titulo, cuerpo partido en hojas, folio y el boton de aprender.
            rightKicker = Text("Antetitulo", rightPage, new Vector2(0f, 0.094f), new Vector2(ContentWidth, 0.014f), KickerSize, TextAlignmentOptions.Center, true);
            rightHeading = Text("Titulo", rightPage, new Vector2(0f, 0.076f), new Vector2(ContentWidth, 0.022f), HeadingSize, TextAlignmentOptions.Center, false);
            rightHeading.enableAutoSizing = true;
            rightHeading.fontSizeMax = HeadingSize;
            rightHeading.fontSizeMin = HeadingSize * 0.6f;
            rightHeading.textWrappingMode = TextWrappingModes.NoWrap;
            body = Text("Cuerpo", rightPage, new Vector2(0f, -0.008f), new Vector2(ContentWidth, 0.136f), BodySize, TextAlignmentOptions.TopLeft, false);
            body.overflowMode = TextOverflowModes.Page;
            body.lineSpacing = 2f;
            folio = Text("Folio", rightPage, new Vector2(0f, -0.106f), new Vector2(ContentWidth, 0.012f), SmallSize * 0.9f, TextAlignmentOptions.Center, true);
            learnButton = Button("BotonAprender", rightPage, new Vector2(LearnCenter.x - PageWidth / 2f, LearnCenter.y), LearnSize, out learnLabel);
            learnButton.gameObject.SetActive(false);

            root.gameObject.SetActive(false);
        }

        /// <summary>Una mitad: tapa del color del libro, pila de hojas y la hoja de arriba (z = 0 en su espacio local).</summary>
        private Transform BuildHalf(bool right, out Transform page)
        {
            float sign = right ? 1f : -1f;
            var half = new GameObject(right ? "MitadDerecha" : "MitadIzquierda").transform;
            half.SetParent(root, false);
            half.localRotation = Quaternion.Euler(0f, sign * SpreadAngle, 0f);

            page = new GameObject(right ? "PaginaDerecha" : "PaginaIzquierda").transform;
            page.SetParent(half, false);
            page.localPosition = new Vector3(sign * PageWidth / 2f, 0f, 0f);
            Transform sheet = Primitive("Hoja", PrimitiveType.Quad, page, Vector3.zero, new Vector3(PageWidth, PageHeight, 1f), paperMaterial);
            sheet.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            Primitive("Hojas", PrimitiveType.Cube, half, new Vector3(sign * PageWidth / 2f, 0f, StackDepth / 2f + 0.0004f),
                new Vector3(PageWidth - 0.001f, PageHeight - 0.001f, StackDepth), stackMaterial);
            float coverW = PageWidth + CoverMargin, coverH = PageHeight + 2f * CoverMargin;
            Primitive("Tapa", PrimitiveType.Cube, half, new Vector3(sign * coverW / 2f, 0f, StackDepth + CoverThickness / 2f + 0.0004f),
                new Vector3(coverW, coverH, CoverThickness), coverMaterial);
            return half;
        }

        private static Transform Primitive(string name, PrimitiveType type, Transform parent, Vector3 local, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            DestroyImmediate(go.GetComponent<Collider>());
            return go.transform;
        }

        private static TextMeshPro Text(string name, Transform page, Vector2 at, Vector2 size, float fontSize, TextAlignmentOptions alignment, bool faded)
        {
            TextMeshPro t = GrimoireTexts.MakeText(name, page, size, fontSize, alignment, GrimoireTexts.Ink);
            t.rectTransform.localPosition = new Vector3(at.x, at.y, -0.0012f);
            if (faded) t.color = new Color(0.48f, 0.35f, 0.23f);
            t.lineSpacing = 0f;
            return t;
        }

        private MeshRenderer Button(string name, Transform page, Vector2 at, Vector2 size, out TextMeshPro label)
        {
            Transform quad = Primitive(name, PrimitiveType.Quad, page, new Vector3(at.x, at.y, -0.0008f), new Vector3(size.x, size.y, 1f), buttonMaterial);
            var rend = quad.GetComponent<MeshRenderer>();
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            label = GrimoireTexts.MakeText("Rotulo", page, size, ButtonSize, TextAlignmentOptions.Center, ButtonText);
            label.rectTransform.localPosition = new Vector3(at.x, at.y, -0.0016f);
            label.enableAutoSizing = true;
            label.fontSizeMax = ButtonSize;
            label.fontSizeMin = ButtonSize * 0.6f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            // El rotulo es hijo del boton: se prende y apaga con el.
            label.transform.SetParent(quad, true);
            return rend;
        }
    }
}

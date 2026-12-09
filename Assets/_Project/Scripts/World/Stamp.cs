using System;
using TMPro;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Core;
using SpellSimulator.DebugTools;
using SpellSimulator.Glyphs;
using SpellSimulator.Interfaces;
using SpellSimulator.Learning;
using SpellSimulator.Parsing;
using SpellSimulator.Player;

namespace SpellSimulator.World
{
    /// <summary>
    /// Estampa (GAME_DESIGN, objetos). Se carga apuntando al grimorio abierto en la pagina de un glifo y usando el
    /// secundario; despues el primario sobre un papel deja ese glifo:
    /// - un sigilo: solo el simbolo, sin circulo; el glifo 'Circulo Magico' deja el anillo ABIERTO del tamaño de la estampa;
    /// - un signo del tamaño del anillo que ya hay, apuntando a su centro.
    /// Cargas limitadas por carga (decision de diseño): al agotarse hay que volver a cargarla.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class Stamp : MonoBehaviour, IInteractable, IUsable, IResettable, IHudInfo
    {
        /// <summary>(estampa, lienzo) al estampar.</summary>
        public static event Action<Stamp, DrawingCanvas> Stamped;
        /// <summary>(estampa, glifo) al cargarla.</summary>
        public static event Action<Stamp, string> Loaded;

        [SerializeField] private string sizeName = "M";
        [SerializeField, Tooltip("Diametro del sello que estampa (m). El tamaño es la potencia (ley extensiva).")]
        private float diameter = 0.2f;
        [SerializeField] private int chargesPerLoad = 5;
        [SerializeField] private float pcReach = 5f, vrReach = 10f;
        [SerializeField] private LayerMask canvasLayer = ~0;
        [SerializeField] private Transform raycastOrigin;
        [SerializeField] private SpellCaster caster;
        [SerializeField] private GlyphDictionaryAsset dictionary;
        [SerializeField, Tooltip("Etiqueta con el glifo cargado y las cargas.")]
        private TextMeshPro label;

        /// <summary>La estampa que se lleva en la mano (la usa el boton del grimorio para cargarla).</summary>
        public static Stamp Held { get; private set; }

        private Rigidbody rb;
        private Collider col;
        private Camera cam;
        private string glyph;
        private int charges;
        private string prompt;

        public string Glyph => glyph;

        /// <summary>Jugador que la lleva (0 = jugador local).</summary>
        public int OwnerId { get; private set; }

        public void SetOwner(int ownerId) => OwnerId = ownerId;

        /// <summary>
        /// Factor del dibujo que deja el sello respecto del diametro del modelo (no cambia el modelo 3D): el patron se
        /// ve ~1,8x mas grande sobre la superficie. Se limita a <see cref="MaxCanvasFill"/> del lienzo mas chico.
        /// </summary>
        public const float PatternScale = 1.8f;
        /// <summary>Fraccion maxima del lado menor del lienzo que puede ocupar el diametro del patron (lienzos chicos).</summary>
        public const float MaxCanvasFill = 0.9f;

        // Hechizo cargado (patron compuesto en unidades de anillo). Null: se estampa el glifo.
        private System.Collections.Generic.List<System.Collections.Generic.List<Vector2>> spellStrokes;
        private string spellName;
        private string DisplayName => spellStrokes != null ? spellName : (Discovery.Instance != null ? Discovery.Instance.Lore.Name(glyph) : glyph);

        /// <summary>Diametro del dibujo estampado en un lienzo de ese tamaño (m), con el clamp para lienzos chicos.</summary>
        public static float PatternDiameter(float diameter, Vector2 canvasSize) =>
            Mathf.Min(diameter * PatternScale, MaxCanvasFill * Mathf.Min(canvasSize.x, canvasSize.y));

        // ---- Interfaz (HUD de abajo)
        public string HudName => string.IsNullOrEmpty(glyph) ? $"Sello {sizeName}" : $"Sello {sizeName}: {DisplayName} ({charges})";
        public Color HudColor => new Color(0.65f, 0.4f, 0.85f);
        // ui25-textos (A9): «Vacía» no es una tecla (antes salía dibujada como tecla); el grimorio sin la T, que es de PC.
        public string HudHints => string.IsNullOrEmpty(glyph) ? "Sello vacío: cargalo desde un glifo del grimorio | Q: arrojar" : "Clic: estampar | Q: arrojar";
        public float HudGauge => -1f;

        // En la mano una estampa enorme taparia la camara: se ve a un tamaño comodo (estampa igual al tamaño real).
        private const float HeldVisualRadius = 0.07f;
        private float HeldScale => Mathf.Min(1f, HeldVisualRadius / Mathf.Max(0.01f, diameter * 0.5f));
        public int Charges => charges;
        public HandType PreferredHand => HandType.Right;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            col = GetComponent<Collider>();
            if (raycastOrigin == null) raycastOrigin = transform;
            RefreshLabel();
        }

        public void Configure(string size, float meters, SpellCaster spellCaster, GlyphDictionaryAsset glyphs, TextMeshPro text)
        {
            sizeName = size;
            diameter = meters;
            caster = spellCaster;
            dictionary = glyphs;
            label = text;
            prompt = null;
        }

        // ---------------------------------------------------------------- agarrar

        public string GetInteractionPrompt() => prompt ??= $"Agarrar sello {sizeName}";

        public void OnInteract(Transform holdPoint)
        {
            Held = this;
            rb.isKinematic = true;
            col.enabled = false;
            transform.SetParent(holdPoint);
            transform.localPosition = Vector3.zero;
            transform.localScale = Vector3.one * HeldScale;
            // En PC se sostiene con la base hacia adelante, como para estampar. En VR la base (-Y local) apunta por donde sale el
            // rayo visible del mando (cabeceo VrRayPitch, como la punta de la pluma): antes quedaba identidad y el sello apuntaba
            // 90° corrido del rayo, asi que nunca tocaba el papel (sellos-vr, prueba de Tamara 2026-12-08).
            transform.localRotation = PlatformDetector.IsVR ? StampAimMath.HeldRotationVr(PlayerInteractor.VrRayPitch) : Quaternion.Euler(-70f, 0f, 0f);
        }

        /// <summary>Reinicio del mundo: la estampa vuelve a quedar vacia.</summary>
        public void ResetToInitial()
        {
            glyph = null;
            spellStrokes = null;
            charges = 0;
            RefreshLabel();
        }

        public void OnDrop()
        {
            if (Held == this) Held = null;
            transform.SetParent(null);
            transform.localScale = Vector3.one;
            rb.isKinematic = false;
            col.enabled = true;
        }

        // ---------------------------------------------------------------- usar

        public void OnUseStart()
        {
            if (!AimAtCanvas(out RaycastHit hit, out DrawingCanvas canvas)) return;
            if (string.IsNullOrEmpty(glyph) || charges <= 0)
            {
                Say(ControlHintProgress.Text("El sello está vacío. Abrí el grimorio (T) en un glifo y apretá «Cargar en el sello».",
                    "El sello está vacío. Abrí el grimorio (Y) en un glifo y apretá «Cargar en el sello».",
                    "El sello está vacío. Abrí el grimorio (juntá y separá las palmas) en un glifo y tocá «Cargar en el sello»."));
                return;
            }
            var entry = spellStrokes == null && dictionary != null ? dictionary.Dictionary.Get(glyph) : null;
            if (spellStrokes == null && (entry == null || entry.TemplateStrokes.Count == 0)) return;

            Vector2 uv = canvas.GetUVFromWorldPosition(hit.point);
            canvas.NoteInkViewer(cam != null ? cam.transform.position : hit.point + hit.normal);
            Vector2 size = canvas.WorldSize;
            float diam = PatternDiameter(diameter, size);
            float width = Mathf.Max(0.004f, diam * 0.03f);
            // D1: un sigilo se copia SOLO como simbolo (sin circulo exterior); el circulo es el glifo "Circulo Magico".
            System.Collections.Generic.List<Stroke> strokes;
            if (spellStrokes != null)
                strokes = StampPattern.Compound(spellStrokes, uv, diam * 0.5f, size, width);
            else if (entry.Id == StampPattern.MagicCircleId)
                strokes = new System.Collections.Generic.List<Stroke> { StampPattern.OpenRing(uv, diam, size, width) };
            else if (entry.Kind == GlyphKind.Sigil)
                strokes = StampPattern.SigilOnly(entry.TemplateStrokes, uv, diam, size, width);
            else
                strokes = SignStrokes(entry, canvas, uv, size, width, diam);
            if (strokes == null) return;

            foreach (var stroke in strokes)
            {
                canvas.Session.AddStroke(stroke);
                for (int i = 0; i < stroke.Points.Count; i++) canvas.DrawAt(stroke.Points[i], i == 0, stroke.Width);
            }
            charges--;
            RefreshLabel();
            Stamped?.Invoke(this, canvas);
            // Un circulo magico estampado queda abierto (preparado, se cierra a mano). Un signo puede completar un sello ya cerrado.
            if (caster != null) caster.OnSealEdited(canvas);
        }

        private System.Collections.Generic.List<Stroke> SignStrokes(GlyphEntry entry, DrawingCanvas canvas, Vector2 uv, Vector2 size, float width, float diam)
        {
            // Busca el anillo que ya hay en el papel para dimensionar y orientar el signo.
            Vector2 iso = canvas.UvToIsotropic;
            var ring = canvas.Session.IsEmpty ? RingInfo.NotFound()
                : RingDetector.Detect(StrokeCleaner.CleanSession(canvas.Session.Scaled(iso), StrokeCleaner.DefaultTolerance, StrokeCleaner.DefaultSplineResolution));
            if (!ring.Found)
                return StampPattern.Template(entry.TemplateStrokes, uv, diam * 0.5f, 0f, size, width);
            Vector2 centerUv = new Vector2(ring.Center.x / iso.x, ring.Center.y / iso.y);
            float radiusM = ring.Radius * Mathf.Max(size.x, size.y);
            return StampPattern.Sign(entry.TemplateStrokes, uv, radiusM, centerUv, size, width);
        }

        public void OnUseHold() { }
        public void OnUseEnd() { }

        /// <summary>Secundario: cargar desde la pagina abierta del grimorio.</summary>
        public void OnSecondaryUseStart()
        {
            var book = Grimoire.Instance;
            if (book == null || !book.IsOpen)
            {
                Say(ControlHintProgress.Text("Abrí el grimorio (T) en un glifo y apretá el botón «Cargar en el sello».",
                    "Abrí el grimorio (Y) en un glifo y apretá el botón «Cargar en el sello».",
                    "Abrí el grimorio (juntá y separá las palmas) en un glifo y tocá el botón «Cargar en el sello»."));
                return;
            }
            if (!Aim(out RaycastHit hit, ~0) || !book.Owns(hit.collider)) { Say("Apuntá al grimorio para cargar el sello."); return; }
            string g = book.CurrentGlyph;
            if (g == null) { Say("Abri un glifo en el grimorio y apreta el boton Cargar en el sello."); return; }
            Load(g);
        }

        /// <summary>Carga el glifo (5 usos). Lo llama el boton del grimorio o el clic derecho apuntando al libro.</summary>
        public void Load(string g)
        {
            glyph = g;
            spellStrokes = null;
            charges = chargesPerLoad;
            RefreshLabel();
            Loaded?.Invoke(this, g);
            Say($"Sello {sizeName} cargado: {Discovery.Instance?.Lore.Name(g) ?? g} ({charges} usos).");
        }

        /// <summary>Carga un hechizo completo (trazos en unidades de anillo, ver SpellStrokeBuilder). Lo llama el boton de la pagina del hechizo.</summary>
        public void LoadSpell(string id, string displayName, System.Collections.Generic.List<System.Collections.Generic.List<Vector2>> ringUnitStrokes)
        {
            glyph = "spell:" + id;
            spellStrokes = ringUnitStrokes;
            spellName = displayName;
            charges = chargesPerLoad;
            RefreshLabel();
            Loaded?.Invoke(this, glyph);
            Say($"Sello {sizeName} cargado: {displayName} ({charges} usos).");
        }

        private bool Aim(out RaycastHit hit) => Aim(out hit, canvasLayer);

        /// <summary>Lienzo bajo la mira; si no hay, una superficie del entorno (piso, caja, pared) donde crear una calcomania.</summary>
        private bool AimAtCanvas(out RaycastHit hit, out DrawingCanvas canvas)
        {
            canvas = null;
            if (Aim(out hit) && hit.collider.TryGetComponent(out canvas))
            {
                // Sobre una calcomania enorme del piso la estampa no se leeria: se pone otra a su medida encima.
                var big = canvas.GetComponent<InscribedDecal>();
                if (big == null || big.Owner == null || canvas.WorldSize.x <= diameter * PatternScale * 5f) return true;
                var small = big.Owner.CreateDecal(hit, cam != null ? cam.transform.forward : -hit.normal, Mathf.Max(0.6f, diameter * PatternScale * 3f));
                if (small == null) return true;
                canvas = small;
                return true;
            }
            // Un boton (del grimorio) delante no deja estampar en lo que tiene detras.
            if (Aim(out RaycastHit front, ~0) && front.collider.GetComponentInParent<IPressable>() != null) return false;
            if (!Aim(out hit, ~0, QueryTriggerInteraction.Ignore)) return false;
            var surface = hit.collider.GetComponentInParent<Inscribable>();
            if (surface == null) return false;
            Vector3 view = cam != null ? cam.transform.forward : -hit.normal;
            canvas = surface.CreateDecal(hit, view, Mathf.Max(0.6f, diameter * PatternScale * 3f));
            return canvas != null;
        }

        private static readonly RaycastHit[] vrHits = new RaycastHit[16];
        private static readonly Func<Collider, bool> OwnedByBook = c => Grimoire.Instance != null && Grimoire.Instance.Owns(c);

        private bool Aim(out RaycastHit hit, LayerMask mask, QueryTriggerInteraction triggers = QueryTriggerInteraction.Collide)
        {
            if (PlatformDetector.IsVR)
            {
                // Sale de la base hacia donde mira la base (= el rayo visible del mando, ver OnInteract). Se saltea el jugador que la
                // lleva (manos, cinturon, la otra herramienta): con un Raycast simple podia ganar un collider de la propia mano.
                PlayerInteractor owner = transform.parent != null ? GetComponentInParent<PlayerInteractor>() : null;
                Transform self = owner != null ? owner.transform : transform;
                Vector3 direction = transform.parent != null ? -transform.up : raycastOrigin.forward;
                int count = Physics.RaycastNonAlloc(raycastOrigin.position, direction, vrHits, vrReach, mask, triggers);
                // El grimorio puede estar en la otra mano (hijo del jugador) y es a donde se apunta para cargar: ese no se saltea.
                return StampAimMath.Nearest(vrHits, count, self, OwnedByBook, out hit);
            }
            if (cam == null) cam = Camera.main;
            if (cam == null) { hit = default; return false; }
            return Physics.Raycast(FocusMode.GetRay(cam), out hit, pcReach, mask, triggers);
        }

        private void RefreshLabel()
        {
            if (label == null) return;
            string name = string.IsNullOrEmpty(glyph) ? "vacia" : DisplayName;
            label.text = string.IsNullOrEmpty(glyph) ? $"{sizeName}\nvacia" : $"{sizeName}\n{name}\n{charges}";
        }

        private static void Say(string text) => DiagnosticBus.OnDiagnosticsUpdated?.Invoke($"<b>[Sello]</b> {text}");
    }
}

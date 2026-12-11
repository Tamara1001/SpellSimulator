using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Compiler;
using SpellSimulator.World;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Ayudas del lienzo de practica del piso 1 (tutorial): una plantilla fantasma tenue del sello de una receta (para calcarla,
    /// no cuenta como trazo ni entra al reconocimiento) y, mientras se sostiene el papel, un rayo que muestra hacia donde sale
    /// el hechizo (la normal de emision del lienzo).
    /// </summary>
    [RequireComponent(typeof(DrawingCanvas))]
    public class TutorialPaperGuide : MonoBehaviour
    {
        [SerializeField] private string recipeId = "gust";
        [SerializeField, Tooltip("Si no esta vacio, la plantilla es este glifo suelto del diccionario (o «ring» = un circulo) en vez de una receta, centrado en el papel.")]
        private string glyphId = "";
        [SerializeField, Tooltip("Rayo que muestra hacia donde sale el hechizo. Apagado en los calcos sueltos del pedestal.")]
        private bool showAim = true;
        [SerializeField, Range(0.2f, 1f), Tooltip("Lado de la plantilla de un glifo suelto, como fraccion del papel.")]
        private float glyphSize = 0.62f;
        [SerializeField, Tooltip("Dibuja ademas el anillo del sello alrededor del glifo (sigilo + anillo, sin signos).")]
        private bool withRing;
        [SerializeField] private float aimLength = 3f;

        /// <summary>Un sello de ejercicio (mismo modelo que TutorialChallenges: un tipo de signo repartido parejo desde signAngle).</summary>
        [System.Serializable]
        public struct SealPage
        {
            public string sigil;
            public string signId;
            public int signCount;
            public float signAngle;
            /// <summary>Si no esta vacio, el sello se dibuja con los trazos de esta receta (signos girados o mezclados).</summary>
            public string recipeId;
        }

        [SerializeField, Tooltip("Ejercicios de este lienzo (Archivo y zonas, Docs/TUTORIALES_PLAN.md). Si hay, mandan sobre receta y glifo.")]
        private SealPage[] pages = new SealPage[0];
        [SerializeField] private int page;
        [SerializeField, Tooltip("0 = plantilla siempre visible (Archivo). N > 0 = oculta hasta N lanzamientos fallidos en este lienzo (zonas).")]
        private int hiddenUntilFailures;
        [SerializeField, Tooltip("Farolito que se prende al lanzar el sello pedido.")] private GameObject doneGlow;
        [SerializeField, Tooltip("El farolito lo prende otro sistema con MarkDone (p. ej. los bolos de la zona de tierra), no el sello: el sello correcto no cuenta como fallo.")]
        private bool doneExternally;

        private SpellCaster caster;
        private List<List<Vector2>> ghostUv;
        private bool ghostShown;
        private int failures;
        private bool done;

        /// <summary>Cambio de pagina o se logro / fallo un ejercicio (para el cartel del lienzo).</summary>
        public event System.Action Changed;
        public int Page => page;
        public int PageCount => pages.Length;
        public bool Done => done;
        public int Failures => failures;
        public bool GhostVisible => ghostShown;
        public SealPage CurrentPage => pages.Length > 0 ? pages[Mathf.Clamp(page, 0, pages.Length - 1)] : default;

        [SerializeField, Tooltip("Sigilo de la leccion (color de la tinta guia, TraceGuidePalette). Vacio = el de la pagina, el del glifo o el de la receta.")]
        private string sigil = "";
        [SerializeField, Tooltip("Color viejo de la plantilla: solo si no se puede saber el sigilo (la paleta unica manda, Docs/TRAZA_UNIFICADA_PLAN.md).")]
        private Color ghostColor = new Color(0.25f, 0.5f, 0.95f, 0.75f);
        private static readonly Color AimColor = new Color(0.45f, 0.8f, 1f, 0.7f);

        private DrawingCanvas canvas;
        private PhysicalCanvas grab;
        private LineRenderer aim;
        private Camera cam;
        private Material lineMaterial;

        private void Start() => Build();

        private void OnEnable()
        {
            caster = FindFirstObjectByType<SpellCaster>();
            if (caster != null) caster.SpellCompiled += OnCompiled;
        }

        private void OnDisable()
        {
            if (caster != null) caster.SpellCompiled -= OnCompiled;
        }

        /// <summary>Pasa al ejercicio siguiente de este lienzo (boton del caballete): plantilla nueva, contador de fallos a cero.</summary>
        public void NextPage()
        {
            if (pages.Length < 2) return;
            page = (page + 1) % pages.Length;
            failures = 0;
            SetDone(false);
            Build();
            Changed?.Invoke();
        }

        private void OnCompiled(SpellIR ir, DrawingCanvas source)
        {
            if (pages.Length == 0 || source == null || source != canvas) return;
            SealPage p = CurrentPage;
            if (TutorialSealMatch.Matches(ir, p.sigil, p.signId)) { if (!doneExternally) SetDone(true); }
            else if (!done)
            {
                failures++;
                if (!ghostShown && hiddenUntilFailures > 0 && failures >= hiddenUntilFailures) ShowGhost(true);
            }
            Changed?.Invoke();
        }

        /// <summary>Prende o apaga el «hecho» desde afuera (ejercicios cuyo objetivo no es lanzar el sello, sino lo que pasa despues).</summary>
        public void MarkDone(bool value)
        {
            if (done == value) return;
            SetDone(value);
            Changed?.Invoke();
        }

        public bool DoneExternally => doneExternally;

        private void SetDone(bool value)
        {
            done = value;
            if (doneGlow != null) doneGlow.SetActive(value);
        }

        /// <summary>
        /// Trazos (cuadrado unidad, sin temblor) de un sello de pagina: los MISMOS que dibuja HarnessTutorials en su intento ideal
        /// (LabSealSynth con el spec por defecto), asi la plantilla es exactamente la solucion probada.
        /// </summary>
        public static List<List<Vector2>> PageStrokes(LabSealBench bench, SealPage p)
        {
            if (bench == null || string.IsNullOrEmpty(p.sigil)) return null;
            if (!string.IsNullOrEmpty(p.recipeId)) return bench.RecipeStrokes(p.recipeId);
            LabSealSpec spec = LabSealSpec.Default();
            spec.recipeId = null;
            spec.sigilId = p.sigil;
            spec.signId = string.IsNullOrEmpty(p.signId) ? null : p.signId;
            spec.signCount = spec.signId != null ? p.signCount : 0;
            spec.baseAngleDeg = p.signAngle;
            spec.tremor = 0f;
            spec.seed = 1;
            return LabSealSynth.Build(spec, bench.GlyphTemplate);
        }

        /// <summary>Arma la plantilla y el rayo (lo llama Start; publico para poder verlo en el editor).</summary>
        public void Build()
        {
            canvas = GetComponent<DrawingCanvas>();
            grab = GetComponent<PhysicalCanvas>();
            // Idempotente: una segunda llamada reemplaza lo anterior en vez de duplicarlo.
            foreach (string childName in new[] { "AimGuide", "GhostTemplate" })
            {
                Transform old = transform.Find(childName);
                if (old != null) DestroyImmediate(old.gameObject);
            }
            if (lineMaterial != null) DestroyImmediate(lineMaterial);
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                lineMaterial = new Material(shader);
                if (showAim) BuildAim();
            }
            BuildGhost();
        }

        /// <summary>Plantilla de un calco suelto: glifo del diccionario o circulo, ajustada al centro del papel (cuadrado unidad). Null si no hay.</summary>
        public static List<List<Vector2>> GlyphStrokes(string id, float size, bool withRing = false)
        {
            if (string.IsNullOrEmpty(id)) return null;
            List<List<Vector2>> raw;
            if (id == RingId) raw = TutorialTraceRules.Circle();
            else
            {
                var bench = FindFirstObjectByType<LabSealBench>();
                raw = bench != null ? bench.GlyphTemplate(id) : null;
            }
            if (raw == null || raw.Count == 0) return null;
            var ro = new List<IReadOnlyList<Vector2>>(raw.Count);
            foreach (var s in raw) ro.Add(s);
            List<List<Vector2>> fitted = TutorialTraceRules.FitToSquare(ro, size);
            if (withRing && id != RingId)
                foreach (var ring in TutorialTraceRules.FitToSquare(ToReadOnly(TutorialTraceRules.Circle()), RingSize)) fitted.Add(ring);
            return fitted;
        }

        private static IReadOnlyList<IReadOnlyList<Vector2>> ToReadOnly(List<List<Vector2>> strokes)
        {
            var r = new List<IReadOnlyList<Vector2>>(strokes.Count);
            foreach (var s in strokes) r.Add(s);
            return r;
        }

        /// <summary>Lado del anillo de un sigilo + anillo (fraccion del papel).</summary>
        public const float RingSize = 0.86f;

        /// <summary>Id especial de plantilla: un circulo (el anillo del sello).</summary>
        public const string RingId = "ring";
        public string GlyphId => glyphId;
        public float GlyphSize => glyphSize;
        public bool WithRing => withRing;

        private void OnDestroy()
        {
            if (lineMaterial != null) Destroy(lineMaterial);
        }

        private void BuildAim()
        {
            var go = new GameObject("AimGuide");
            go.transform.SetParent(transform, false);
            aim = go.AddComponent<LineRenderer>();
            aim.useWorldSpace = true;
            aim.positionCount = 2;
            aim.widthMultiplier = 0.02f;
            aim.numCapVertices = 4;
            aim.sharedMaterial = lineMaterial;
            aim.startColor = AimColor;
            aim.endColor = new Color(AimColor.r, AimColor.g, AimColor.b, 0f);
            aim.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            aim.enabled = false;
        }

        /// <summary>
        /// Oscurecido del color de la plantilla. El pincel mezcla con «gana el mas oscuro» por canal: la plantilla tiene que ser mas
        /// oscura que el papel (si no, no se ve; un amarillo palido desaparece sobre el papel crema) y la tinta, mas oscura todavia,
        /// sigue mandando donde se pisan.
        /// </summary>
        private const float GhostShade = 0.62f;

        /// <summary>
        /// Plantilla del ejercicio. KI-169 (2026-12-07): antes eran LineRenderers levantados 6 mm sobre el papel y TAPABAN la tinta del
        /// jugador; ahora se pinta en la textura del lienzo, debajo de la tinta (<see cref="DrawingCanvas.SetUnderlay"/>), tenue.
        /// </summary>
        private void BuildGhost()
        {
            var bench = FindFirstObjectByType<LabSealBench>();
            List<List<Vector2>> strokes = pages.Length > 0 ? PageStrokes(bench, CurrentPage)
                : !string.IsNullOrEmpty(glyphId) ? GlyphStrokes(glyphId, glyphSize, withRing) : bench != null ? bench.RecipeStrokes(recipeId) : null;
            ghostUv = null;
            if (canvas == null) return;
            if (strokes != null)
            {
                // Puntitos de los signos con un diametro minimo legible (el cuadrado unidad mide el lado menor del papel).
                Vector2 ws = canvas.WorldSize;
                strokes = TutorialTraceRules.WithVisibleDots(ToReadOnly(strokes), Mathf.Min(ws.x, ws.y), GhostWidth);
                Vector2 iso = canvas.UvToIsotropic;
                ghostUv = new List<List<Vector2>>(strokes.Count);
                foreach (List<Vector2> pts in strokes)
                {
                    if (pts == null || pts.Count < 2) continue;
                    var uv = new List<Vector2>(pts.Count);
                    for (int i = 0; i < pts.Count; i++) uv.Add(LabSealBenchMath.SquareToCanvasUv(pts[i], iso));
                    ghostUv.Add(uv);
                }
            }
            ShowGhost(pages.Length == 0 || hiddenUntilFailures <= 0 || failures >= hiddenUntilFailures);
        }

        private void ShowGhost(bool show)
        {
            ghostShown = show && ghostUv != null && ghostUv.Count > 0 && canvas != null;
            if (canvas == null) return;
            if (!ghostShown) { canvas.ClearUnderlay(); return; }
            var ro = new List<IReadOnlyList<Vector2>>(ghostUv.Count);
            foreach (var s in ghostUv) ro.Add(s);
            canvas.SetUnderlay(ro, GuideColor, GhostWidth);
        }

        /// <summary>
        /// Sigilo del hechizo que ensenia este lienzo: el campo <see cref="sigil"/>, si no el de la pagina, si no la leccion del glifo suelto
        /// (columna y anillo son de tierra), si no el de la receta. Null si no se sabe.
        /// </summary>
        public string GuideSigil
        {
            get
            {
                if (!string.IsNullOrEmpty(sigil)) return sigil;
                if (pages.Length > 0) return CurrentPage.sigil;
                if (!string.IsNullOrEmpty(glyphId)) return TraceGuidePalette.LessonOfGlyph(glyphId);
                var bench = FindFirstObjectByType<LabSealBench>();
                return bench != null && !string.IsNullOrEmpty(recipeId) ? bench.RecipeSigil(recipeId) : null;
            }
        }

        /// <summary>Color de la tinta guia (en el papel y en la hojita de las zonas): la paleta unica por sigilo; el color viejo, oscurecido, si no hay sigilo.</summary>
        public Color GuideColor
        {
            get
            {
                string s = GuideSigil;
                if (TraceGuidePalette.Known(s)) return TraceGuidePalette.For(s);
                return new Color(ghostColor.r * GhostShade, ghostColor.g * GhostShade, ghostColor.b * GhostShade, 1f);
            }
        }

        /// <summary>Ancho (m) del trazo de la plantilla: escala con el papel y es mas fino que el lapiz (KI-184).</summary>
        public float GhostWidth => canvas != null ? TutorialTraceRules.GuideWidth(canvas.WorldSize) : TutorialTraceRules.GuideMaxWidth;

        private void Update()
        {
            if (aim == null) return;
            // Lienzo fijo (caballete): la flecha se ve siempre; el de mano, solo mientras se sostiene.
            bool show = grab == null || grab.IsHeld;
            if (aim.enabled != show) aim.enabled = show;
            if (!show) return;
            if (cam == null) cam = Camera.main;
            Vector3 from = canvas.WorldCenter;
            Vector3 viewer = cam != null ? cam.transform.position : from - transform.forward;
            Vector3 dir = canvas.EmissionNormal(viewer);
            aim.SetPosition(0, from);
            aim.SetPosition(1, from + dir * aimLength);
        }
    }
}

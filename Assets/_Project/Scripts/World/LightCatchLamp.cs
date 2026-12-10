using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Compiler;
using SpellSimulator.Learning;
using SpellSimulator.Player;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Lampara que se prende con un hechizo de luz apuntado a ella (Archivo, rincon de las variantes; Docs/TUTORIALES_PLAN.md). No es una
    /// reaccion fisica: escucha <see cref="SpellCaster.SpellCompiled"/> y decide con <see cref="LightCatchRules"/>.
    /// archivo26 (Tamara 2026-12-09): queda prendida <see cref="LampGlowMath.LitSeconds"/> s (unos 2,5 min) y se apaga suave; otra luz la
    /// vuelve a prender desde cero. El foco prendido cuelga DEBAJO de la pantalla de la lampara de pie (antes quedaba adentro de la pantalla
    /// opaca y no se veia nada) y da una luz puntual chica, sin sombras, como la luz del cristal (CrystalLight). Haberla prendido una vez
    /// queda en el progreso (<see cref="Discovery.Mark"/>), pero ya no la deja prendida al cargar.
    /// </summary>
    public class LightCatchLamp : MonoBehaviour
    {
        [SerializeField, Tooltip("Lo que se ve prendido (pantalla emisiva); empieza apagado.")] private GameObject litVisual;
        [SerializeField, Tooltip("Lo que se ve apagado (opcional).")] private GameObject unlitVisual;

        private static readonly Color LightColor = new Color(1f, 0.86f, 0.58f);

        private SpellCaster caster;
        private Camera cam;
        private Light glow;
        private Vector3 bulbScale = Vector3.one;
        private bool placed, lit;
        private float litAt = -1f;

        public bool IsLit => lit;

        /// <summary>Marca del progreso de esta lampara (por nombre: la escena no guarda nada nuevo).</summary>
        public string ProgressKey => LampProgress.Key(name);

        public void Configure(GameObject lit, GameObject unlit)
        {
            litVisual = lit;
            unlitVisual = unlit;
        }

        private void Awake()
        {
            PlaceBulb();
            var go = new GameObject("LuzLampara");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * LampGlowMath.BulbDrop;
            glow = go.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = LightColor;
            glow.shadows = LightShadows.None;
            glow.range = LampGlowMath.Range(PlatformDetector.IsVR);
            glow.intensity = 0f;
            glow.enabled = false;
        }

        /// <summary>El foco del mapa (una caja de 0,2 m en la pantalla) se baja y se agranda un poco: asoma debajo de la pantalla.</summary>
        private void PlaceBulb()
        {
            if (placed || litVisual == null) return;
            placed = true;
            Transform bulb = litVisual.transform;
            bulb.localPosition += Vector3.up * LampGlowMath.BulbDrop;
            bulb.localScale *= LampGlowMath.BulbScale;
            bulbScale = bulb.localScale;
        }

        private void OnEnable()
        {
            caster = FindFirstObjectByType<SpellCaster>();
            if (caster != null) caster.SpellCompiled += OnCompiled;
            Reactions.MagicWorld.WorldReset += TurnOff;
            Show(0f);
        }

        private void OnDisable()
        {
            if (caster != null) caster.SpellCompiled -= OnCompiled;
            Reactions.MagicWorld.WorldReset -= TurnOff;
        }

        private void OnCompiled(SpellIR ir, DrawingCanvas canvas)
        {
            if (!LampGlowMath.Lights(ir) || canvas == null) return;
            if (cam == null) cam = Camera.main;
            Vector3 from = canvas.WorldCenter;
            Vector3 viewer = cam != null ? cam.transform.position : from - canvas.transform.forward;
            if (!LightCatchRules.Hits(from, canvas.EmissionNormal(viewer), transform.position)) return;
            litAt = Time.time;
            Show(1f);
            LampSound.Play(transform.position);   // audio21
            Discovery.Instance?.Mark(ProgressKey);
        }

        private void Update()
        {
            if (litAt < 0f) return;
            float level = LampGlowMath.Level(Time.time - litAt);
            if (level <= 0f) { TurnOff(); return; }
            Show(level);
        }

        private void TurnOff()
        {
            litAt = -1f;
            Show(0f);
        }

        /// <summary>0 = apagada, 1 = prendida; en el medio, el foco se achica y la luz baja (el apagado suave).</summary>
        private void Show(float level)
        {
            lit = level > 0f;
            if (litVisual != null)
            {
                litVisual.SetActive(lit);
                if (lit) litVisual.transform.localScale = bulbScale * Mathf.Lerp(0.35f, 1f, level);
            }
            if (unlitVisual != null) unlitVisual.SetActive(!lit);
            if (glow != null)
            {
                glow.enabled = lit;
                glow.intensity = LampGlowMath.Intensity * level;
            }
        }
    }

    /// <summary>
    /// archivo26: cuanto dura prendida la lampara de la luz y como se apaga, que hechizo la prende y donde va el foco (logica pura, test
    /// LampGlowMathTests).
    /// </summary>
    public static class LampGlowMath
    {
        /// <summary>Segundos prendida a pleno (Tamara: «2 o 3 minutos»).</summary>
        public const float LitSeconds = 150f;
        /// <summary>Segundos del apagado suave al final.</summary>
        public const float FadeSeconds = 4f;
        /// <summary>Cuanto baja el foco (m, local a la lampara): la pantalla de la lampara de pie empieza 9 cm abajo del centro del foco.</summary>
        public const float BulbDrop = -0.2f;
        /// <summary>Escala del foco (la caja del mapa mide 0,2 m).</summary>
        public const float BulbScale = 1.1f;
        /// <summary>Intensidad de la luz puntual a pleno.</summary>
        public const float Intensity = 1.6f;

        /// <summary>Alcance (m) de la luz: mas corto en VR (presupuesto de Quest, como CrystalGlowMath).</summary>
        public static float Range(bool vr) => vr ? 1.8f : 3.2f;

        /// <summary>Brillo 0..1 a <paramref name="sinceLit"/> segundos de prenderse: 1 durante <see cref="LitSeconds"/>, despues baja suave a 0.</summary>
        public static float Level(float sinceLit)
        {
            if (sinceLit < 0f) return 0f;
            if (sinceLit <= LitSeconds) return 1f;
            float k = 1f - Mathf.Clamp01((sinceLit - LitSeconds) / FadeSeconds);
            return k * k * (3f - 2f * k);
        }

        /// <summary>El hechizo que la prende: de luz, valido y que salio (anillo cerrado).</summary>
        public static bool Lights(in SpellIR ir) => ir.valid && ir.active && ir.element == ElementType.Light;
    }

    /// <summary>Clave de progreso de una lampara de luz (logica pura, la prueba un test).</summary>
    public static class LampProgress
    {
        public const string Prefix = "lampara:";

        public static string Key(string lampName) => Prefix + (lampName ?? string.Empty);
    }

    /// <summary>
    /// Cuando un hechizo de luz «da» en un receptor (la lampara del Archivo, Docs/TUTORIALES_PLAN.md): el receptor esta dentro de un cono
    /// alrededor de la direccion de salida y no demasiado lejos. Regla pura: la usan el componente de la lampara y HarnessTutorials.
    /// </summary>
    public static class LightCatchRules
    {
        /// <summary>Medio angulo (grados) del cono: la pantalla de la lampara (~0,24 m) a 2 m ocupa ~7 grados; se deja margen para el pulso.</summary>
        public const float MaxAngle = 14f;

        /// <summary>Alcance (m) de la luz para encender un receptor.</summary>
        public const float MaxDistance = 6f;

        /// <summary>True si <paramref name="target"/> esta dentro del cono que sale de <paramref name="origin"/> hacia <paramref name="direction"/>.</summary>
        public static bool Hits(Vector3 origin, Vector3 direction, Vector3 target)
        {
            Vector3 to = target - origin;
            float dist = to.magnitude;
            if (dist < 1e-4f) return true;
            if (dist > MaxDistance || direction.sqrMagnitude < 1e-8f) return false;
            return Vector3.Angle(direction, to) <= MaxAngle;
        }
    }
}

using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Compiler;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Lampara que se prende con un hechizo de luz apuntado a ella (Archivo, rincon de las variantes; Docs/TUTORIALES_PLAN.md). No es una
    /// reaccion fisica: escucha <see cref="SpellCaster.SpellCompiled"/> y decide con <see cref="LightCatchRules"/>. Sin luz real (Quest):
    /// prende una malla emisiva. Queda prendida <see cref="LitSeconds"/>.
    /// </summary>
    public class LightCatchLamp : MonoBehaviour
    {
        /// <summary>Segundos que la lampara queda prendida.</summary>
        public const float LitSeconds = 45f;

        [SerializeField, Tooltip("Lo que se ve prendido (pantalla emisiva); empieza apagado.")] private GameObject litVisual;
        [SerializeField, Tooltip("Lo que se ve apagado (opcional).")] private GameObject unlitVisual;

        private SpellCaster caster;
        private Camera cam;
        private float litUntil = -1f;

        public bool IsLit => litUntil > Time.time;

        public void Configure(GameObject lit, GameObject unlit)
        {
            litVisual = lit;
            unlitVisual = unlit;
        }

        private void OnEnable()
        {
            caster = FindFirstObjectByType<SpellCaster>();
            if (caster != null) caster.SpellCompiled += OnCompiled;
            Show(false);
        }

        private void OnDisable()
        {
            if (caster != null) caster.SpellCompiled -= OnCompiled;
        }

        private void OnCompiled(SpellIR ir, DrawingCanvas canvas)
        {
            if (!ir.valid || ir.element != ElementType.Light || canvas == null) return;
            if (cam == null) cam = Camera.main;
            Vector3 from = canvas.WorldCenter;
            Vector3 viewer = cam != null ? cam.transform.position : from - canvas.transform.forward;
            if (!LightCatchRules.Hits(from, canvas.EmissionNormal(viewer), transform.position)) return;
            litUntil = Time.time + LitSeconds;
            Show(true);
            enabled = true;
        }

        private void Update()
        {
            if (litUntil > 0f && Time.time > litUntil)
            {
                litUntil = -1f;
                Show(false);
            }
        }

        private void Show(bool lit)
        {
            if (litVisual != null) litVisual.SetActive(lit);
            if (unlitVisual != null) unlitVisual.SetActive(!lit);
        }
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

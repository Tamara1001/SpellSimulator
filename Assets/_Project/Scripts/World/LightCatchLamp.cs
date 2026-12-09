using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Compiler;
using SpellSimulator.Learning;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Lampara que se prende con un hechizo de luz apuntado a ella (Archivo, rincon de las variantes; Docs/TUTORIALES_PLAN.md). No es una
    /// reaccion fisica: escucha <see cref="SpellCaster.SpellCompiled"/> y decide con <see cref="LightCatchRules"/>. Sin luz real (Quest):
    /// prende una malla emisiva. Una vez prendida queda prendida para siempre (pedido de Tamara, 2026-12-07): la marca se guarda en el
    /// progreso (<see cref="Discovery.Mark"/>, descubrimientos.json) y la borra «reiniciar progreso».
    /// </summary>
    public class LightCatchLamp : MonoBehaviour
    {
        [SerializeField, Tooltip("Lo que se ve prendido (pantalla emisiva); empieza apagado.")] private GameObject litVisual;
        [SerializeField, Tooltip("Lo que se ve apagado (opcional).")] private GameObject unlitVisual;

        private SpellCaster caster;
        private Camera cam;
        private bool lit;

        public bool IsLit => lit;

        /// <summary>Marca del progreso de esta lampara (por nombre: la escena no guarda nada nuevo).</summary>
        public string ProgressKey => LampProgress.Key(name);

        public void Configure(GameObject lit, GameObject unlit)
        {
            litVisual = lit;
            unlitVisual = unlit;
        }

        private void OnEnable()
        {
            caster = FindFirstObjectByType<SpellCaster>();
            if (caster != null) caster.SpellCompiled += OnCompiled;
            Discovery.Discovered += OnDiscovered;
            Restore();
        }

        // Discovery carga el progreso en su Awake: en Start ya esta seguro.
        private void Start() => Restore();

        private void OnDisable()
        {
            if (caster != null) caster.SpellCompiled -= OnCompiled;
            Discovery.Discovered -= OnDiscovered;
        }

        // «Reiniciar progreso» avisa con glifo null: si la marca se borro, la lampara se apaga.
        private void OnDiscovered(string glyph, string source)
        {
            if (glyph == null) Restore();
        }

        private void Restore()
        {
            var discovery = Discovery.Instance;
            Show(discovery != null && discovery.HasMark(ProgressKey));
        }

        private void OnCompiled(SpellIR ir, DrawingCanvas canvas)
        {
            if (!ir.valid || ir.element != ElementType.Light || canvas == null) return;
            if (cam == null) cam = Camera.main;
            Vector3 from = canvas.WorldCenter;
            Vector3 viewer = cam != null ? cam.transform.position : from - canvas.transform.forward;
            if (!LightCatchRules.Hits(from, canvas.EmissionNormal(viewer), transform.position)) return;
            if (lit) return;
            Show(true);
            LampSound.Play(transform.position);   // audio21
            Discovery.Instance?.Mark(ProgressKey);
        }

        private void Show(bool on)
        {
            lit = on;
            if (litVisual != null) litVisual.SetActive(on);
            if (unlitVisual != null) unlitVisual.SetActive(!on);
        }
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

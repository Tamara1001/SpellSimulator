using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Compiler;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Prisma del rincon del cristal (Archivo, pedido de Tamara 2026-12-07): destella <see cref="PrismFlashRules.FlashSeconds"/> cuando sale un
    /// hechizo de cristal que le pasa cerca, como la lampara con la luz. Escucha <see cref="SpellCaster.SpellCompiled"/> y decide con
    /// <see cref="PrismFlashRules"/>. El destello es una malla emisiva que late (escala), sin luz real (Quest).
    /// </summary>
    public class PrismFlash : MonoBehaviour
    {
        [SerializeField, Tooltip("Malla emisiva del destello; empieza apagada.")] private GameObject flash;

        private SpellCaster caster;
        private Camera cam;
        private float until = -1f;

        public bool IsFlashing => until > Time.time;

        public void Configure(GameObject flashVisual) => flash = flashVisual;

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
            if (!PrismFlashRules.Catches(ir.valid, ir.sigilId) || canvas == null) return;
            if (cam == null) cam = Camera.main;
            Vector3 from = canvas.WorldCenter;
            Vector3 viewer = cam != null ? cam.transform.position : from - canvas.transform.forward;
            if (!PrismFlashRules.Hits(from, canvas.EmissionNormal(viewer), transform.position)) return;
            until = Time.time + PrismFlashRules.FlashSeconds;
            Show(true);
        }

        private void Update()
        {
            if (until < 0f) return;
            if (Time.time > until)
            {
                until = -1f;
                Show(false);
                return;
            }
            if (flash != null) flash.transform.localScale = Vector3.one * PrismFlashRules.Scale(Time.time);
        }

        private void Show(bool on)
        {
            if (flash == null) return;
            flash.SetActive(on);
            flash.transform.localScale = Vector3.one;
        }
    }

    /// <summary>Cuando un hechizo «le pasa cerca» al prisma y como late el destello. Logica pura.</summary>
    public static class PrismFlashRules
    {
        /// <summary>Sigilo del cristal (el mismo que SpellOutputController.CrystalSigil; lo verifica un test).</summary>
        public const string CrystalSigil = "crystal";
        /// <summary>
        /// Medio angulo (grados) del cono. El lienzo apunta a la lampara de la luz (pagina 1) y el prisma queda a ~19 grados: con el cono de
        /// la lampara (14) no destellaria nunca. 25 deja margen para el pulso y no alcanza otra cosa del rincon.
        /// </summary>
        public const float MaxAngle = 25f;
        public const float MaxDistance = 6f;
        public const float FlashSeconds = 6f;
        /// <summary>Periodo (s) y amplitud del latido del destello.</summary>
        public const float PulsePeriod = 0.5f, PulseAmount = 0.12f;

        public static bool Catches(bool valid, string sigilId) => valid && sigilId == CrystalSigil;

        public static bool Hits(Vector3 origin, Vector3 direction, Vector3 target)
        {
            Vector3 to = target - origin;
            float dist = to.magnitude;
            if (dist < 1e-4f) return true;
            if (dist > MaxDistance || direction.sqrMagnitude < 1e-8f) return false;
            return Vector3.Angle(direction, to) <= MaxAngle;
        }

        public static float Scale(float time) => 1f + PulseAmount * (0.5f + 0.5f * Mathf.Sin(time * (2f * Mathf.PI / PulsePeriod)));
    }
}

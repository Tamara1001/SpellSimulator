using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Player
{
    /// <summary>
    /// controles21 (Tamara): las herramientas y los lienzos que se sueltan sin envion caen lento un rato, asi es facil volver a
    /// agarrarlos si se soltaron sin querer. Sube el arrastre del cuerpo durante <see cref="SlowFallMath.Seconds"/> y despues lo
    /// devuelve (si nadie lo cambio mientras). Se corta si se vuelve a agarrar (cinematico). Lo arrojado vuela normal.
    /// </summary>
    public sealed class SlowFall : MonoBehaviour
    {
        private Rigidbody body;
        private float startedAt, savedDamping;

        /// <summary>Si corresponde (herramienta o lienzo, soltado a menos de <see cref="SlowFallMath.MaxSpeed"/>), empieza la caida lenta.</summary>
        public static void Begin(Rigidbody rb, float releaseSpeed)
        {
            if (rb == null || rb.isKinematic || !SlowFallMath.Applies(releaseSpeed)) return;
            if (!rb.TryGetComponent(out PhysicalTool _) && !rb.TryGetComponent(out PhysicalCanvas _)) return;
            if (!rb.TryGetComponent(out SlowFall fall)) fall = rb.gameObject.AddComponent<SlowFall>();
            fall.Arm(rb);
        }

        private void Arm(Rigidbody rb)
        {
            if (!enabled || body == null) savedDamping = rb.linearDamping;
            body = rb;
            startedAt = Time.time;
            enabled = true;
            body.linearDamping = SlowFallMath.Damping;
        }

        private void FixedUpdate()
        {
            if (body == null) { enabled = false; return; }
            bool caught = body.isKinematic || transform.parent != null;
            if (!caught && SlowFallMath.Active(Time.time - startedAt))
            {
                // El objeto (p. ej. el lienzo al acostarse) puede haber puesto su propio arrastre: se vuelve a subir.
                if (body.linearDamping < SlowFallMath.Damping) body.linearDamping = SlowFallMath.Damping;
                return;
            }
            if (Mathf.Approximately(body.linearDamping, SlowFallMath.Damping)) body.linearDamping = savedDamping;
            body = null;
            enabled = false;
        }
    }

    /// <summary>Caida lenta de lo soltado (pura, con test EditMode).</summary>
    public static class SlowFallMath
    {
        /// <summary>Cuanto dura (s) y que arrastre usa: con 6, cae a ~1,6 m/s en vez de acelerar (desde la mano, ~1 s hasta el piso).</summary>
        public const float Seconds = 1.5f, Damping = 6f;
        /// <summary>Soltado mas rapido que esto (m/s) es un tiro: vuela normal.</summary>
        public const float MaxSpeed = 1.5f;

        public static bool Applies(float releaseSpeed) => releaseSpeed < MaxSpeed;

        public static bool Active(float elapsed) => elapsed >= 0f && elapsed < Seconds;

        /// <summary>Velocidad limite (m/s) de una caida con ese arrastre (la de Unity: v = g / arrastre, aproximada).</summary>
        public static float TerminalSpeed(float gravity, float damping) => damping > 0f ? gravity / damping : float.PositiveInfinity;
    }
}

using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Player
{
    /// <summary>
    /// controles21/22 (Tamara): las herramientas y los lienzos que se sueltan sin envion caen lento un rato, asi es facil volver a
    /// agarrarlos. Sube el arrastre (y el de giro) del cuerpo durante <see cref="SlowFallMath.Seconds"/> y despues lo devuelve (si
    /// nadie lo cambio mientras). Las herramientas, ademas, dejan un rastro de motas mientras caen y al quedar quietas las marca
    /// <see cref="LostToolBeacon"/> (controles22: «desaparecen»). Se corta si se vuelve a agarrar (cinematico o con padre).
    /// </summary>
    public sealed class SlowFall : MonoBehaviour
    {
        private Rigidbody body;
        private float startedAt, savedDamping, savedAngular, nextMoteAt;
        private bool slow, tool, restored, landed;

        /// <summary>Si corresponde, empieza la caida lenta (herramienta o lienzo soltado despacio) y el seguimiento de la herramienta.</summary>
        public static void Begin(Rigidbody rb, float releaseSpeed)
        {
            if (rb == null || rb.isKinematic) return;
            bool isTool = rb.TryGetComponent(out PhysicalTool _);
            if (!isTool && !rb.TryGetComponent(out PhysicalCanvas _)) return;
            bool isSlow = SlowFallMath.Applies(releaseSpeed);
            if (!isSlow && !isTool) return;
            if (!rb.TryGetComponent(out SlowFall fall)) fall = rb.gameObject.AddComponent<SlowFall>();
            fall.Arm(rb, isSlow, isTool);
        }

        private void Arm(Rigidbody rb, bool isSlow, bool isTool)
        {
            if (!enabled || body == null || restored) { savedDamping = rb.linearDamping; savedAngular = rb.angularDamping; }
            body = rb;
            slow = isSlow;
            tool = isTool;
            restored = !isSlow;
            landed = false;
            startedAt = Time.time;
            nextMoteAt = 0f;
            enabled = true;
            if (TryGetComponent(out LostToolBeacon beacon)) beacon.Stop();
            if (slow)
            {
                body.linearDamping = SlowFallMath.Damping;
                body.angularDamping = SlowFallMath.AngularDamping;
            }
        }

        private void FixedUpdate()
        {
            if (body == null) { enabled = false; return; }
            float elapsed = Time.time - startedAt;
            bool caught = body.isKinematic || transform.parent != null || !gameObject.activeInHierarchy;
            if (caught) { Restore(); Finish(); return; }

            if (!restored)
            {
                if (SlowFallMath.Active(elapsed))
                {
                    // El objeto (p. ej. el lienzo al acostarse) puede haber puesto su propio arrastre: se vuelve a subir.
                    if (body.linearDamping < SlowFallMath.Damping) body.linearDamping = SlowFallMath.Damping;
                }
                else Restore();
            }

            if (!tool) { if (restored) Finish(); return; }
            float speed = body.linearVelocity.magnitude;
            if (!landed && SlowFallMath.Landed(elapsed, speed))
            {
                landed = true;
                if (!TryGetComponent(out LostToolBeacon beacon)) beacon = gameObject.AddComponent<LostToolBeacon>();
                beacon.Show();
            }
            else if (!landed && Time.time >= nextMoteAt)
            {
                nextMoteAt = Time.time + SlowFallMath.MoteInterval;
                LostToolBeacon.EmitMote(body.worldCenterOfMass, body.linearVelocity);
            }
            if (landed && restored) Finish();
            else if (elapsed > SlowFallMath.GiveUpSeconds) { Restore(); Finish(); }
        }

        private void Restore()
        {
            if (restored || body == null) return;
            restored = true;
            if (Mathf.Approximately(body.linearDamping, SlowFallMath.Damping)) body.linearDamping = savedDamping;
            if (Mathf.Approximately(body.angularDamping, SlowFallMath.AngularDamping)) body.angularDamping = savedAngular;
        }

        private void Finish()
        {
            body = null;
            enabled = false;
        }
    }

    /// <summary>Caida lenta de lo soltado y cuando se da por apoyado (pura, con test EditMode).</summary>
    public static class SlowFallMath
    {
        /// <summary>
        /// Cuanto dura (s) y que arrastre usa. controles22: 3 s con arrastre 10 (antes 1,5 s con 6): cae a ~1 m/s, desde la mano
        /// ~1,5 s hasta el piso, y se ve bajar.
        /// </summary>
        public const float Seconds = 3f, Damping = 10f, AngularDamping = 4f;
        /// <summary>Soltado mas rapido que esto (m/s) es un tiro: vuela normal (pero una herramienta igual se marca al caer).</summary>
        public const float MaxSpeed = 1.5f;
        /// <summary>Mas lento que esto (m/s), pasado <see cref="MinFlight"/> s, se da por apoyado.</summary>
        public const float LandSpeed = 0.08f, MinFlight = 0.3f;
        /// <summary>Cada cuanto (s) suelta una mota mientras cae, y cuando deja de seguirlo si nunca se apoya.</summary>
        public const float MoteInterval = 0.06f, GiveUpSeconds = 12f;

        public static bool Applies(float releaseSpeed) => releaseSpeed < MaxSpeed;

        public static bool Active(float elapsed) => elapsed >= 0f && elapsed < Seconds;

        public static bool Landed(float elapsed, float speed) => elapsed >= MinFlight && speed < LandSpeed;

        /// <summary>Velocidad limite (m/s) de una caida con ese arrastre (la de Unity: v = g / arrastre, aproximada).</summary>
        public static float TerminalSpeed(float gravity, float damping) => damping > 0f ? gravity / damping : float.PositiveInfinity;
    }
}

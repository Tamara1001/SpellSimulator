using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// manos18 (Tamara: «el rayo va para cualquier lado»): rayo de las manos como el «aim pose» de Meta / XRI. Sale de un punto estable de la
    /// mano (entre la muñeca y los nudillos: no se mueve al pellizcar) y apunta desde un hombro estimado con el giro del torso (no el de la
    /// cabeza). Filtro One Euro (poco corte quieto, mucho moviéndose), zona muerta chica y congelado durante el clic del pellizco.
    /// Pura, sin allocations; ejes del rig (espacio de rastreo).
    /// </summary>
    public static class HandAimMath
    {
        /// <summary>Cuánto del camino muñeca → nudillos (índice y mayor) está el punto de la mano del que sale el rayo.</summary>
        public const float AnchorAlong = 0.6f;
        /// <summary>Hombro respecto de los ojos (m): abajo, al costado y un poco atrás.</summary>
        public const float ShoulderDown = 0.18f, ShoulderSide = 0.16f, ShoulderBack = 0.05f;
        /// <summary>El torso sigue a la cabeza solo si se aleja más que esto (grados), y despacio (0,5/s) dentro de la zona.</summary>
        public const float TorsoDeadband = 25f, TorsoFollow = 0.5f;
        /// <summary>One Euro: corte mínimo (Hz), cuánto sube con la velocidad (por rad/s) y corte de la derivada (Hz).</summary>
        public const float MinCutoff = 0.8f, Beta = 4f, DerivativeCutoff = 1f;
        /// <summary>Zona muerta (grados): un temblor más chico no mueve el rayo; uno más grande lo mueve solo lo que sobra.</summary>
        public const float DeadZoneDeg = 0.4f;
        /// <summary>
        /// Clic: con los dedos a menos de esto (m) y acercándose, el rayo se congela hasta <see cref="FreezeAfter"/> s después de empezar el
        /// pellizco. Si se acercan pero no pellizcan, se suelta a los <see cref="FreezeMax"/> s.
        /// </summary>
        public const float FreezeDistance = 0.05f, FreezeAfter = 0.12f, FreezeMax = 0.35f;

        /// <summary>Punto de la mano del que sale el rayo.</summary>
        public static Vector3 Anchor(in HandSample s) =>
            Vector3.Lerp(s.Wrist, (s.IndexKnuckle + s.MiddleKnuckle) * 0.5f, AnchorAlong);

        /// <summary>Rumbo (grados) de un vector en el plano horizontal.</summary>
        public static float Yaw(Vector3 forward) => Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;

        /// <summary>Giro del torso: sigue a la cabeza con zona muerta y lento adentro de ella (girar la cabeza no mueve los hombros).</summary>
        public static float StepTorsoYaw(float torso, float head, float dt)
        {
            float delta = Mathf.DeltaAngle(torso, head);
            if (delta > TorsoDeadband) torso += delta - TorsoDeadband;
            else if (delta < -TorsoDeadband) torso += delta + TorsoDeadband;
            delta = Mathf.DeltaAngle(torso, head);
            return torso + delta * (1f - Mathf.Exp(-TorsoFollow * Mathf.Max(0f, dt)));
        }

        /// <summary>Hombro estimado desde los ojos y el giro del torso.</summary>
        public static Vector3 Shoulder(Vector3 eyes, float torsoYaw, bool right)
        {
            Vector3 flat = Quaternion.Euler(0f, torsoYaw, 0f) * Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, flat);
            return eyes + Vector3.down * ShoulderDown + side * (right ? ShoulderSide : -ShoulderSide) - flat * ShoulderBack;
        }

        /// <summary>Dirección cruda del rayo: hombro → punto de la mano.</summary>
        public static Vector3 RawDirection(Vector3 shoulder, Vector3 anchor, Vector3 fallback)
        {
            Vector3 d = anchor - shoulder;
            return d.sqrMagnitude < 1e-6f ? fallback : d.normalized;
        }

        private static float Alpha(float cutoff, float dt)
        {
            float tau = 1f / (2f * Mathf.PI * cutoff);
            return 1f / (1f + tau / Mathf.Max(dt, 1e-5f));
        }

        /// <summary>Estado del filtro de una mano.</summary>
        public struct AimFilter
        {
            public Vector3 Filtered, Velocity, Output;
            public float LastPinchDistance, FreezeSince, PinchSince;
            public bool Ready, Frozen, WasPinching;

            public static AimFilter Initial => new AimFilter { FreezeSince = -10f, PinchSince = -10f, LastPinchDistance = 1f };
        }

        /// <summary>
        /// Un paso del filtro: One Euro sobre la dirección, zona muerta y congelado del clic. <paramref name="pinchDistance"/> es la distancia
        /// pulgar-índice (m); <paramref name="pinching"/> si ya cuenta como pellizco. Devuelve la dirección filtrada (unitaria).
        /// </summary>
        public static Vector3 Step(ref AimFilter f, Vector3 raw, float pinchDistance, bool pinching, float now, float dt)
        {
            if (!f.Ready)
            {
                f = AimFilter.Initial;
                f.Filtered = f.Output = raw;
                f.Ready = true;
                f.LastPinchDistance = pinchDistance;
                return raw;
            }

            // Congelado del clic: los dedos se acercan → quieto hasta un rato después de empezar el pellizco.
            if (pinching && !f.WasPinching)
            {
                f.PinchSince = now;
                if (!f.Frozen) { f.Frozen = true; f.FreezeSince = now; } // pellizco rápido: congela desde que empieza
            }
            f.WasPinching = pinching;
            bool closing = pinchDistance < FreezeDistance && pinchDistance < f.LastPinchDistance - 0.0005f;
            if (!f.Frozen && closing && !pinching) { f.Frozen = true; f.FreezeSince = now; }
            if (f.Frozen)
            {
                bool done = pinching ? now - f.PinchSince > FreezeAfter : now - f.FreezeSince > FreezeMax || pinchDistance >= FreezeDistance;
                if (done) f.Frozen = false;
            }
            f.LastPinchDistance = pinchDistance;

            // One Euro sobre el vector (el corte sube con la velocidad angular).
            Vector3 velocity = (raw - f.Filtered) / Mathf.Max(dt, 1e-5f);
            f.Velocity = Vector3.Lerp(f.Velocity, velocity, Alpha(DerivativeCutoff, dt));
            float cutoff = MinCutoff + Beta * f.Velocity.magnitude;
            f.Filtered = Vector3.Lerp(f.Filtered, raw, Alpha(cutoff, dt));
            if (f.Filtered.sqrMagnitude > 1e-8f) f.Filtered.Normalize();
            if (f.Frozen) return f.Output;

            // Zona muerta suave: solo se mueve lo que pasa de DeadZoneDeg.
            float angle = Vector3.Angle(f.Output, f.Filtered);
            if (angle > DeadZoneDeg)
                f.Output = Vector3.Slerp(f.Output, f.Filtered, (angle - DeadZoneDeg) / angle).normalized;
            return f.Output;
        }
    }
}

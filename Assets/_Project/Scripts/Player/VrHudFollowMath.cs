using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Cómo sigue la mirada el HUD de VR (ui25-vr D6, R1.2 de Docs/HUD_ANALISIS.md): con zona muerta y acercamiento suave, en el giro
    /// y ahora también en la inclinación (mirando el lienzo de la mesa el panel baja con vos). Puro, con test EditMode.
    /// </summary>
    public static class VrHudFollowMath
    {
        /// <summary>Zona muerta de la inclinación (°) y límites: no sube más de 35° ni baja más de 55°.</summary>
        public const float PitchDeadZone = 15f, PitchUp = 35f, PitchDown = 55f;

        /// <summary>
        /// Un paso de seguimiento: si <paramref name="target"/> se aleja de <paramref name="current"/> más que la zona muerta, se acerca
        /// con velocidad <paramref name="speed"/> (exponencial, independiente de los cuadros por segundo). Ángulos en grados.
        /// </summary>
        public static float Follow(float current, float target, float deadZone, float speed, float dt)
        {
            float delta = Mathf.DeltaAngle(current, target);
            if (Mathf.Abs(delta) <= deadZone) return current;
            return current + delta * (1f - Mathf.Exp(-speed * dt));
        }

        /// <summary>Inclinación de la mirada (° , positivo = arriba), recortada a los límites del HUD.</summary>
        public static float PitchOf(Vector3 forward)
        {
            float horizontal = new Vector2(forward.x, forward.z).magnitude;
            float pitch = Mathf.Atan2(forward.y, horizontal) * Mathf.Rad2Deg;
            return Mathf.Clamp(pitch, -PitchDown, PitchUp);
        }

        /// <summary>Dirección con giro <paramref name="yaw"/> e inclinación <paramref name="pitch"/> (°, positivo = arriba).</summary>
        public static Vector3 Direction(float yaw, float pitch) => Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward;
    }
}

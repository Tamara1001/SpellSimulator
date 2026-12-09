using UnityEngine;

namespace SpellSimulator.World.Companion
{
    /// <summary>
    /// Agarrar al Brushbuddy (tanda brushbuddy-agarrar, prueba de Tamara): lógica pura. Agarrado, el modelo cuelga de la cabeza con
    /// la cola hacia abajo y se hamaca un poco (<see cref="DanglePose"/>). Al soltarlo, la reacción depende de cómo salió de la mano:
    /// dejado con cuidado se alegra; tirado se asusta (<see cref="LandingFor"/>).
    /// </summary>
    public static class BrushbuddyGrabMath
    {
        /// <summary>Rapidez (m/s) al salir de la mano desde la que cuenta como «tirado». Un soltar quieto sale con ~0; Q en PC con ~8.</summary>
        public const float ThrowSpeed = 2.5f;
        /// <summary>Cuánto se para (grados): 0 = acostado, 90 = la cabeza arriba y la cola colgando derecha.</summary>
        public const float HangPitch = 80f;
        /// <summary>Hamaca (grados) de lado a lado y de atrás para adelante, mientras cuelga.</summary>
        public const float SwayRoll = 7f, SwayPitch = 5f;
        /// <summary>Cuánto tarda en pasar de acostado a colgando, y al revés (1/s).</summary>
        public const float BlendSpeed = 6f;
        /// <summary>Después de soltarlo, cuánto tiempo (s) vuelve a ignorar al jugador en cada tick: el movedor y la gracia de HeldBodySafety reactivan el choque.</summary>
        public const float ReleaseIgnoreWindow = 3f;

        /// <summary>
        /// Pose (local a la raíz) del modelo colgando: rotación <c>rot</c> (se compone con la de reposo: <c>rot * reposo</c>) y posición tal
        /// que la cabeza queda en <paramref name="anchor"/>. <paramref name="headOffset"/> = cabeza − posición del modelo, en reposo,
        /// en el espacio de la raíz (cabeza hacia +Z). <paramref name="t"/>: tiempo, para la hamaca.
        /// </summary>
        public static void DanglePose(Vector3 headOffset, Vector3 anchor, float t, out Vector3 position, out Quaternion rotation)
        {
            float pitch = HangPitch + SwayPitch * Mathf.Sin(t * 2.3f);
            float roll = SwayRoll * Mathf.Sin(t * 1.7f);
            // Primero se para (la cabeza, +Z, gira hacia +Y) y después se hamaca de costado alrededor del eje vertical del cuerpo.
            rotation = Quaternion.AngleAxis(roll, Vector3.forward) * Quaternion.AngleAxis(-pitch, Vector3.right);
            position = anchor - rotation * headOffset;
        }

        /// <summary>Cómo reacciona al caer después de que lo soltaron (según la rapidez con que salió de la mano).</summary>
        public static BuddyLanding LandingFor(float releaseSpeed) => releaseSpeed >= ThrowSpeed ? BuddyLanding.Startled : BuddyLanding.Happy;
    }

    /// <summary>Reacción del Brushbuddy al caer después de que lo soltaron.</summary>
    public enum BuddyLanding { Happy, Startled }
}

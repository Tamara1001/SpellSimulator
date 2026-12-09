using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Flotacion con fisica (flotar-fisico, Tamara 2026-12-08: «que tengan fisica y puedan salir volando»): lo que queda flotando
    /// (<see cref="PinnedBody"/>) es un cuerpo dinamico sin gravedad. Un resorte amortiguado lo lleva a su altura de flotar y el aire
    /// lo frena de costado y de giro: si le pegan, lo empujan o le cae un hechizo, sale despedido, frena y sigue flotando donde quedo.
    /// Todo en <see cref="ForceMode.Acceleration"/>: un banco y una hoja vuelven igual de rapido. Logica pura (tests: FloatSpringMathTests).
    /// </summary>
    public static class FloatSpringMath
    {
        /// <summary>Resorte vertical (1/s²) y su amortiguacion (1/s): ω ≈ 4,2 rad/s, ζ ≈ 0,7; vuelve a su altura en ~1,5 s casi sin pasarse.</summary>
        public const float Stiffness = 18f, Damping = 6f;
        /// <summary>Freno del aire de costado (1/s): un empujon de 6 m/s lo lleva ~4 m y se queda quieto en ~3 s.</summary>
        public const float AirBrake = 1.4f;
        /// <summary>Freno del giro (1/s).</summary>
        public const float SpinBrake = 2.5f;
        /// <summary>Tope de la aceleracion del resorte (m/s²): un hechizo que lo sube 10 m no lo devuelve como una catapulta.</summary>
        public const float MaxAcceleration = 25f;
        /// <summary>Quieto: a menos de esto de su altura (m), mas lento que esto (m/s) y girando menos que esto (rad/s)...</summary>
        public const float SettleHeight = 0.02f, SettleSpeed = 0.05f, SettleSpin = 0.1f;
        /// <summary>... durante estos pasos de fisica seguidos: ahi se lo duerme (sin fuerzas, sin costo y sin poses por red).</summary>
        public const int SettleSteps = 10;

        /// <summary>Aceleracion lineal para un cuerpo a <paramref name="dy"/> m por debajo de su altura (positivo = tiene que subir).</summary>
        public static Vector3 Acceleration(float dy, Vector3 velocity)
        {
            var a = new Vector3(-AirBrake * velocity.x, Stiffness * dy - Damping * velocity.y, -AirBrake * velocity.z);
            return Vector3.ClampMagnitude(a, MaxAcceleration);
        }

        /// <summary>Aceleracion angular que frena el giro.</summary>
        public static Vector3 SpinAcceleration(Vector3 angularVelocity) => -SpinBrake * angularVelocity;

        /// <summary>¿Ya esta quieto en su altura?</summary>
        public static bool Settled(float dy, Vector3 velocity, Vector3 angularVelocity) =>
            Mathf.Abs(dy) < SettleHeight && velocity.sqrMagnitude < SettleSpeed * SettleSpeed && angularVelocity.sqrMagnitude < SettleSpin * SettleSpin;
    }
}

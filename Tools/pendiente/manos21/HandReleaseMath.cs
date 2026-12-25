using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// manos21 (Tamara: «al soltar, las cosas salen volando lejos»): con manos rastreadas, al abrir los dedos la pose de la mano gira y
    /// salta, y esa velocidad (más la palanca de la muñeca) lanzaba lo soltado. Ahora solo se arroja con un gesto claro: la palma venía
    /// rápida (pico de los últimos ~0,25 s, sin contar el abrir). Si no, cae casi quieto. Pura.
    /// </summary>
    public static class HandReleaseMath
    {
        /// <summary>Velocidad de la palma (m/s, pico reciente) desde la que soltar es arrojar.</summary>
        public const float ThrowMin = 1.4f;
        /// <summary>Sin gesto de tirar: fracción de la velocidad que se conserva y tope (m/s): cae, no sale despedido.</summary>
        public const float DropKeep = 0.3f, DropMaxSpeed = 0.35f;
        /// <summary>Arrojando con la mano: cuánto de la palanca de la muñeca se usa (el giro de la pose es ruidoso).</summary>
        public const float ThrowAngularKeep = 0.3f;
        /// <summary>Escala del lanzamiento con manos (con mandos es 1,3).</summary>
        public const float ThrowScale = 1f;
        /// <summary>Cuánto dura el pico de velocidad de la palma (s): el gesto de tirar se cuenta aunque la mano frene al abrir.</summary>
        public const float PeakSeconds = 0.25f;

        /// <summary>True si hubo un gesto claro de tirar.</summary>
        public static bool IsThrow(float palmPeakSpeed) => palmPeakSpeed >= ThrowMin;

        /// <summary>Ajusta la velocidad y el giro de la mano al soltar con manos rastreadas.</summary>
        public static void Filter(ref Vector3 velocity, ref Vector3 angular, float palmPeakSpeed)
        {
            if (IsThrow(palmPeakSpeed))
            {
                angular *= ThrowAngularKeep;
                return;
            }
            velocity = Vector3.ClampMagnitude(velocity * DropKeep, DropMaxSpeed);
            angular = Vector3.zero;
        }

        /// <summary>Pico de velocidad que decae en <see cref="PeakSeconds"/> (se llama cada cuadro con la velocidad suavizada de la palma).</summary>
        public static float StepPeak(float peak, float speed, float dt) =>
            Mathf.Max(speed, peak * Mathf.Exp(-Mathf.Max(0f, dt) / PeakSeconds));
    }
}

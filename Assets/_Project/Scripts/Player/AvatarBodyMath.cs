using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// manos13 (Tamara: el avatar del espejo y el cuerpo remoto se veían rígidos): giro de cadera con el paso, opuesto al de los
    /// hombros, cadera que baja del lado del pie que se levanta y un vaivén chico parado. Pura; ángulos en grados, marco del jugador.
    /// </summary>
    public static class AvatarBodyMath
    {
        /// <summary>Giro (yaw) de la cadera por unidad de balanceo de brazos, y cuánto más giran los hombros (contra la cadera).</summary>
        public const float PelvisYawDeg = 10f, ChestExtraYawDeg = 6f;
        /// <summary>Inclinación (roll) de la cadera por unidad de peso en un pie.</summary>
        public const float PelvisRollDeg = 4f;
        /// <summary>Vaivén parado: metros de lado a lado y frecuencia (Hz).</summary>
        public const float IdleSwayMeters = 0.008f, IdleSwayHz = 0.18f;

        /// <summary>
        /// Giro de la cadera en el marco del jugador. <paramref name="armSwing"/> es el del brazo izquierdo (+ = adelante, ya con el peso
        /// del andar); la cadera gira al revés que los hombros. <paramref name="weightShift"/> + = peso en el pie derecho (baja la izquierda).
        /// </summary>
        public static Quaternion PelvisTwist(float armSwing, float weightShift) =>
            Quaternion.Euler(0f, -armSwing * PelvisYawDeg, weightShift * PelvisRollDeg);

        /// <summary>Giro extra de los hombros (yaw) con el balanceo, sumado al del pecho.</summary>
        public static Quaternion ChestCounter(float armSwing) => Quaternion.Euler(0f, armSwing * ChestExtraYawDeg, 0f);

        /// <summary>Corrimiento lateral (m) de la cadera parado: vaivén lento, solo cuando está quieto (<paramref name="upright"/> 0..1).</summary>
        public static float IdleSway(float time, float upright) =>
            Mathf.Sin(time * 2f * Mathf.PI * IdleSwayHz) * IdleSwayMeters * Mathf.Clamp01(upright);

        /// <summary>Pose de un hueso en el marco del jugador (raíz con solo el giro en Y): lo que viaja por red.</summary>
        public static void ToPlayerFrame(Vector3 rootPosition, float rootYaw, Vector3 worldPosition, Quaternion worldRotation,
            out Vector3 localPosition, out Quaternion localRotation)
        {
            Quaternion inverse = Quaternion.Inverse(Quaternion.Euler(0f, rootYaw, 0f));
            localPosition = inverse * (worldPosition - rootPosition);
            localRotation = inverse * worldRotation;
        }
    }
}

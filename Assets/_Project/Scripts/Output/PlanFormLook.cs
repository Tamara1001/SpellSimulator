using UnityEngine;

namespace SpellSimulator.Output
{
    /// <summary>
    /// Como se ven y empujan las formas del plan (R-34 aguja, R-35 remolino; docs/animation-spec.md de la referencia).
    /// La referencia las dibuja en 2D; estos numeros son la traduccion a 3D de esta version. Logica pura, testeable.
    /// </summary>
    public static class PlanFormLook
    {
        /// <summary>R-34: la aguja es mas fina que el chorro con el mismo lente.</summary>
        public const float LanceRadiusScale = 0.4f;
        /// <summary>R-34: y mas rapida.</summary>
        public const float LanceSpeedGain = 1.8f;
        /// <summary>R-34: apertura maxima del cono de particulas de la aguja, en grados.</summary>
        public const float LanceMaxConeDeg = 4f;

        /// <summary>R-35: el remolino entra desde un borde a unos dos radios de anillo («nearly two ring radii out»).</summary>
        public const float WhirlpoolRimRings = 2f;
        /// <summary>R-35: giro minimo del remolino, aunque los pulls no tengan inclinacion.</summary>
        public const float WhirlpoolMinSwirl = 0.8f;

        /// <summary>
        /// Giro del remolino: el del pull si ya giraba, con un minimo. Sin inclinacion que diga para donde, gira antihorario
        /// (la referencia: «with no slant to say which way that is, the spout turns one way»).
        /// </summary>
        public static float WhirlpoolSwirl(float swirl)
        {
            float sign = swirl < 0f ? -1f : 1f;
            return sign * Mathf.Max(Mathf.Abs(swirl), WhirlpoolMinSwirl);
        }
    }
}

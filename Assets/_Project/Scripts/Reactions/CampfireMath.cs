using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Cuentas puras de la fogata (<see cref="Campfire"/>, Tamara 2026-12-07: «fogata con fuego», zona para experimentar): cuanto levanta
    /// la columna de aire caliente y cuanto calienta, segun la altura sobre el fuego.
    /// </summary>
    public static class CampfireMath
    {
        /// <summary>Aceleracion hacia arriba (m/s²) justo sobre el fuego: mas que la gravedad, asi lo liviano sube.</summary>
        public const float BaseLift = 15f;
        /// <summary>Altura (m) de la columna: arriba de esto ya no empuja.</summary>
        public const float ColumnHeight = 4.5f;
        /// <summary>Solo sube lo liviano (kg): papeles, plumas, farolitos, hojas.</summary>
        public const float MaxLiftMass = 1.5f;
        /// <summary>Calor por segundo (en la escala de <see cref="Exposure.Heat"/>) pegado a las llamas.</summary>
        public const float BaseHeat = 1.2f;
        /// <summary>Altura (m) hasta donde llega el calor que prende cosas.</summary>
        public const float HeatHeight = 1.2f;

        /// <summary>Empuje hacia arriba a <paramref name="height"/> m sobre el fuego, a <paramref name="radial"/> m del eje de una columna de radio <paramref name="radius"/>.</summary>
        public static float Lift(float height, float radial, float radius, float mass)
        {
            if (mass > MaxLiftMass || height < -0.2f || height > ColumnHeight || radial > radius) return 0f;
            float up = 1f - Mathf.Clamp01(height / ColumnHeight);
            float side = 1f - Mathf.Clamp01(radial / Mathf.Max(radius, 0.01f));
            return BaseLift * up * (0.4f + 0.6f * side);
        }

        /// <summary>Calor a esa altura (0 desde <see cref="HeatHeight"/>).</summary>
        public static float Heat(float height, float radial, float radius)
        {
            if (height < -0.2f || height > HeatHeight || radial > radius) return 0f;
            return BaseHeat * (1f - Mathf.Clamp01(height / HeatHeight)) * (1f - 0.5f * Mathf.Clamp01(radial / Mathf.Max(radius, 0.01f)));
        }

        /// <summary>Altura donde lo liviano queda flotando (el empuje en el eje iguala la gravedad).</summary>
        public static float HoverHeight(float gravity) => ColumnHeight * (1f - Mathf.Clamp01(gravity / BaseLift));
    }
}

using SpellSimulator.Rendering;

namespace SpellSimulator.World.Ambient
{
    /// <summary>
    /// Cuentas puras de las motitas de las baldosas brillantes (ambiente 4): tope por calidad y VR, y cuantas motitas por
    /// segundo suelta una baldosa segun su brillo (<see cref="GlowTile.Level"/>). Baratas a proposito: un solo sistema para todas.
    /// </summary>
    public static class AmbientTileMath
    {
        /// <summary>Tope de motitas vivas (aparte del de AmbientMotes): Alta 48, Media 32, Baja 24, VR 20.</summary>
        public const int CapHigh = 48, CapMedium = 32, CapLow = 24, CapVr = 20;
        /// <summary>Motitas por segundo de una baldosa en reposo (tenue, siempre) y extra a brillo pleno (al pisarla).</summary>
        public const float RestRate = 0.06f, LitRate = 4f;
        /// <summary>Solo sueltan las baldosas a menos de estos metros del jugador (en VR menos).</summary>
        public const float Radius = 22f, RadiusVr = 14f;

        public static int Cap(GraphicsQualityLevel level, bool isVr)
        {
            if (isVr) return CapVr;
            switch (level)
            {
                case GraphicsQualityLevel.Low: return CapLow;
                case GraphicsQualityLevel.Medium: return CapMedium;
                default: return CapHigh;
            }
        }

        /// <summary>Motitas por segundo de una baldosa con brillo <paramref name="level"/> (0..1), escalado por el presupuesto global.</summary>
        public static float Rate(float level, float budgetScale)
        {
            float l = level < 0f ? 0f : level > 1f ? 1f : level;
            float s = budgetScale < 0f ? 0f : budgetScale;
            return (RestRate + LitRate * l) * s;
        }

        /// <summary>
        /// Suma al acumulador de una baldosa lo que le toca en <paramref name="dt"/> y devuelve cuantas motitas soltar ahora (0, 1 o
        /// mas), dejando el resto en el acumulador. Nunca suelta mas de <paramref name="maxPerStep"/> de una vez.
        /// </summary>
        public static int Accumulate(ref float accumulator, float rate, float dt, int maxPerStep)
        {
            accumulator += rate * (dt > 0f ? dt : 0f);
            int n = (int)accumulator;
            if (n > maxPerStep) { n = maxPerStep; accumulator = 0f; }
            else accumulator -= n;
            return n;
        }
    }
}

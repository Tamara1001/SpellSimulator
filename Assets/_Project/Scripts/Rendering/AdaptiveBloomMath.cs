using UnityEngine;

namespace SpellSimulator.Rendering
{
    /// <summary>Clasificación de la luz y curva de adaptación del umbral de bloom.</summary>
    public static class AdaptiveBloomMath
    {
        public enum LightLevel { Dark, Indoor, Bright }

        private const float MinDuration = 0.5f;
        private const float MaxDuration = 5f;
        private const float SecondsForMaxDuration = 5f;

        public static float Threshold(LightLevel level) => level switch
        {
            LightLevel.Dark => 0.25f,
            LightLevel.Bright => 1f,
            _ => 0.5f
        };

        public static LightLevel Classify(float luminance, LightLevel previous, float darkBoundary, float brightBoundary)
        {
            // La banda anterior conserva un margen para evitar cambios por pequeñas variaciones al mirar alrededor.
            const float hysteresis = 0.05f;
            float dark = darkBoundary * (previous == LightLevel.Dark ? 1f + hysteresis : 1f - hysteresis);
            float bright = brightBoundary * (previous == LightLevel.Bright ? 1f - hysteresis : 1f + hysteresis);
            if (luminance < dark) return LightLevel.Dark;
            if (luminance > bright) return LightLevel.Bright;
            return LightLevel.Indoor;
        }

        public static LightLevel RetainBrightLevel(LightLevel measured, LightLevel previous, float secondsSinceBright)
        {
            // Una mirada breve hacia algo oscuro no corta de inmediato la adaptación a una luz intensa.
            const float brightMemorySeconds = 0.8f;
            return previous == LightLevel.Bright && secondsSinceBright < brightMemorySeconds ? LightLevel.Bright : measured;
        }

        public static float Duration(float secondsAtPreviousLevel) =>
            Mathf.Lerp(MinDuration, MaxDuration, secondsAtPreviousLevel / SecondsForMaxDuration);

        public static float Interpolate(float from, float to, float elapsed, float duration) =>
            Mathf.SmoothStep(from, to, elapsed / duration);
    }
}

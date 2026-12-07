using UnityEngine;

namespace SpellSimulator.Rendering
{
    /// <summary>Clasificación de la luz y curva de adaptación del umbral de bloom.</summary>
    public static class AdaptiveBloomMath
    {
        public enum LightLevel { Dark, Indoor, Bright }

        public static float Threshold(LightLevel level, float dark, float indoor, float bright) => level switch
        {
            LightLevel.Dark => dark,
            LightLevel.Bright => bright,
            _ => indoor
        };

        public static LightLevel Classify(float luminance, LightLevel previous,
            float darkBoundary, float brightBoundary, float hysteresis)
        {
            // La banda anterior conserva un margen para evitar cambios por pequeñas variaciones al mirar alrededor.
            float dark = darkBoundary * (previous == LightLevel.Dark ? 1f + hysteresis : 1f - hysteresis);
            float bright = Mathf.Max(dark, brightBoundary * (previous == LightLevel.Bright ? 1f - hysteresis : 1f + hysteresis));
            if (luminance < dark) return LightLevel.Dark;
            if (luminance > bright) return LightLevel.Bright;
            return LightLevel.Indoor;
        }

        public static LightLevel RetainBrightLevel(LightLevel measured, LightLevel previous,
            float secondsSinceBright, float brightMemorySeconds) =>
            previous == LightLevel.Bright && secondsSinceBright < brightMemorySeconds ? LightLevel.Bright : measured;

        public static float Duration(float secondsAtPreviousLevel, float minimum, float maximum, float secondsForMaximum) =>
            Mathf.Lerp(minimum, Mathf.Max(minimum, maximum), secondsAtPreviousLevel / Mathf.Max(0.01f, secondsForMaximum));

        public static float Interpolate(float from, float to, float elapsed, float duration) =>
            duration > 0f ? Mathf.SmoothStep(from, to, elapsed / duration) : to;
    }
}

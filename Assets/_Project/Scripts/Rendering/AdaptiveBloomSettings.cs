using UnityEngine;
using static SpellSimulator.Rendering.AdaptiveBloomMath;

namespace SpellSimulator.Rendering
{
    /// <summary>Ajustes editables para calibrar el bloom del renderer de PC.</summary>
    public sealed class AdaptiveBloomSettings : ScriptableObject
    {
        [SerializeField, InspectorName("Adaptación activa")]
        private bool adaptationEnabled = true;

        [Header("Umbral del bloom")]
        [SerializeField, Min(0f), InspectorName("Zona oscura")]
        private float darkThreshold = 0.25f;
        [SerializeField, Min(0f), InspectorName("Luz media")]
        private float indoorThreshold = 0.5f;
        [SerializeField, Min(0f), InspectorName("Zona clara")]
        private float brightThreshold = 1f;

        [Header("Medición de luz")]
        [SerializeField, Min(0f), InspectorName("Corte oscuro"), Tooltip("Luminancia que separa una zona oscura de una de luz media.")]
        private float darkBoundary = 0.12f;
        [SerializeField, Min(0f), InspectorName("Corte claro"), Tooltip("Luminancia que separa una zona de luz media de una clara.")]
        private float brightBoundary = 0.32f;
        [SerializeField, Range(0f, 0.5f), InspectorName("Margen entre zonas"), Tooltip("Margen proporcional que evita alternar entre dos niveles junto a un corte.")]
        private float hysteresis = 0.05f;
        [SerializeField, Range(0f, 1f), InspectorName("Peso de zonas brillantes"), Tooltip("Cuánto influyen las zonas brillantes en el promedio de la imagen.")]
        private float highlightWeight = 0.25f;
        [SerializeField, Range(0f, 1f), InspectorName("Peso del centro"), Tooltip("Cuánto influyen las luces pequeñas alrededor de la mira, como el sol.")]
        private float centerWeight = 0.5f;

        [Header("Transición")]
        [SerializeField, Min(0f), InspectorName("Duración mínima (s)")]
        private float minDuration = 0.5f;
        [SerializeField, Min(0f), InspectorName("Duración máxima (s)")]
        private float maxDuration = 5f;
        [SerializeField, Min(0.01f), InspectorName("Permanencia para el máximo (s)"), Tooltip("Tiempo en el nivel anterior para que la siguiente transición use la duración máxima.")]
        private float secondsForMaxDuration = 5f;
        [SerializeField, Min(0f), InspectorName("Memoria de luz intensa (s)"), Tooltip("Cuánto se conserva el nivel claro después de la última muestra de luz intensa.")]
        private float brightMemorySeconds = 0.8f;

        /// <summary>Activa el ajuste de umbral de bloom de PC.</summary>
        public bool Enabled => adaptationEnabled;
        internal float HighlightWeight => highlightWeight;
        internal float CenterWeight => centerWeight;

        internal void SetLuminanceBoundaries(float dark, float bright)
        {
            darkBoundary = dark;
            brightBoundary = bright;
        }

        internal float ThresholdFor(LightLevel level) => Threshold(level, darkThreshold, indoorThreshold, brightThreshold);

        internal LightLevel MeasureLevel(float luminance, LightLevel previous) =>
            Classify(luminance, previous, darkBoundary, brightBoundary, hysteresis);

        internal LightLevel RetainLevel(LightLevel measured, LightLevel previous, float secondsSinceBright) =>
            RetainBrightLevel(measured, previous, secondsSinceBright, brightMemorySeconds);

        internal float TransitionDuration(float secondsAtLevel) =>
            Duration(secondsAtLevel, minDuration, maxDuration, secondsForMaxDuration);
    }
}

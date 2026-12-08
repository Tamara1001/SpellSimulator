using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Curva del efecto de pantalla al cruzar un portal: sube rapido, se sostiene un instante y se disuelve.
    /// Logica pura (sin MonoBehaviour) para testear en EditMode.
    /// </summary>
    public static class PortalTransitionMath
    {
        /// <summary>Duracion total del efecto, en segundos.</summary>
        public const float Duration = 1.25f;
        private const float RiseSeconds = 0.12f, HoldSeconds = 0.18f;

        /// <summary>Intensidad 0..1 a <paramref name="elapsed"/> segundos del cruce. Fuera de [0, Duration] vale 0.</summary>
        public static float Strength(float elapsed)
        {
            if (elapsed < 0f || elapsed >= Duration) return 0f;
            if (elapsed < RiseSeconds) return Mathf.SmoothStep(0f, 1f, elapsed / RiseSeconds);
            if (elapsed < RiseSeconds + HoldSeconds) return 1f;
            float fall = (elapsed - RiseSeconds - HoldSeconds) / (Duration - RiseSeconds - HoldSeconds);
            return 1f - Mathf.SmoothStep(0f, 1f, fall);
        }

        /// <summary>Avance 0..1 del efecto (lo usa el aro que entra desde los bordes).</summary>
        public static float Phase(float elapsed) => Mathf.Clamp01(elapsed / Duration);
    }

    /// <summary>
    /// Estado global del efecto de portal: lo dispara <see cref="Portal.Traveled"/> (viaje del jugador local) y lo lee
    /// <see cref="PortalTransitionRendererFeature"/> cada frame. En VR el feature usa la variante suave (solo vineteado de color).
    /// </summary>
    public static class PortalTransition
    {
        private static float startTime = float.NegativeInfinity;

        /// <summary>Segundos desde el ultimo cruce (tiempo sin escala: el efecto no se congela con la pausa).</summary>
        public static float Elapsed => Time.unscaledTime - startTime;
        public static float Strength => PortalTransitionMath.Strength(Elapsed);
        public static float Phase => PortalTransitionMath.Phase(Elapsed);
        public static bool Active => Strength > 0f;

        /// <summary>Arranca el efecto ahora; <paramref name="alreadyElapsed"/> lo adelanta (para capturas del harness).</summary>
        public static void Play(float alreadyElapsed = 0f) => startTime = Time.unscaledTime - alreadyElapsed;

        /// <summary>Corta el efecto.</summary>
        public static void Stop() => startTime = float.NegativeInfinity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() => startTime = float.NegativeInfinity;

        // Portal limpia sus eventos en SubsystemRegistration: suscribirse despues.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Subscribe()
        {
            Portal.Traveled -= OnTraveled;
            Portal.Traveled += OnTraveled;
        }

        private static void OnTraveled(Portal from, Portal to) => Play();
    }
}

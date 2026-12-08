using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SpellSimulator.Player;

namespace SpellSimulator.Rendering
{
    /// <summary>Valores del postproceso de VR para las opciones Bajo, Medio y Alto de Ajustes → Video.</summary>
    public static class VrPostProcess
    {
        // El perfil de escena queda por debajo. El ajuste global de bloom puede apagarlo con prioridad 1000.
        private const float Priority = 100f;
        private static Volume volume;
        private static ColorAdjustments color;
        private static Bloom bloom;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            GraphicsQuality.Changed -= Apply;
            GraphicsQuality.Changed += Apply;
            Apply(GraphicsQuality.Current);
        }

        private static void Apply(GraphicsQualityLevel _)
        {
            GraphicsProfile options = GraphicsQuality.Profile;
            if (!PlatformDetector.IsVR || options.PostQuality <= GraphicsOptions.PostOff)
            {
                if (volume != null) volume.enabled = false;
                return;
            }

            if (volume == null)
            {
                var go = new GameObject("PostProcesoVR");
                Object.DontDestroyOnLoad(go);
                volume = go.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = Priority;
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.hideFlags = HideFlags.HideAndDontSave;
                volume.sharedProfile = profile;

                color = profile.Add<ColorAdjustments>();
                bloom = profile.Add<Bloom>();
                bloom.downscale.Override(BloomDownscaleMode.Quarter);
                bloom.highQualityFiltering.Override(false);
                bloom.scatter.Override(0.55f);
            }

            int grade = options.PostQuality;
            color.postExposure.Override(grade == GraphicsOptions.PostHigh ? 0.24f : grade == GraphicsOptions.PostMedium ? 0.17f : 0.1f);
            color.saturation.Override(grade == GraphicsOptions.PostHigh ? 16f : grade == GraphicsOptions.PostMedium ? 12f : 8f);
            color.contrast.Override(grade == GraphicsOptions.PostHigh ? 16f : grade == GraphicsOptions.PostMedium ? 12f : 8f);
            bloom.threshold.Override(grade == GraphicsOptions.PostHigh ? 1.15f : 1.3f);
            bloom.intensity.Override(grade == GraphicsOptions.PostHigh ? 0.42f : grade == GraphicsOptions.PostMedium ? 0.3f : 0.18f);
            bloom.maxIterations.Override(grade == GraphicsOptions.PostHigh ? 4 : 3);
            volume.enabled = true;
        }
    }
}

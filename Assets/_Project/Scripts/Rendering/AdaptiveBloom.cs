using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static SpellSimulator.Rendering.AdaptiveBloomMath;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Dónde corre el bloom adaptativo (post-vr19): en PC con la propuesta visual y en el visor (mismo PcAdaptiveBloom, mismo rango).
    /// WebGL no: sin lectura asíncrona de la GPU. En el Editor, el visor también con GraphicsQuality.PlatformOverride (capturas).
    /// </summary>
    public static class AdaptiveBloomGate
    {
        /// <summary>Lógica pura: ¿hay adaptación en esta plataforma? <paramref name="pcProposal"/> = propuesta visual de PC prendida.</summary>
        public static bool Allows(GraphicsPlatform platform, bool pcProposal) =>
            platform == GraphicsPlatform.Vr || (platform == GraphicsPlatform.Pc && pcProposal);

        internal static bool Enabled => Application.isPlaying && Allows(GraphicsQuality.Platform, PcVisuals.ProposalEnabled);

        internal static bool Uses(Camera camera) => Enabled && camera != null
            && camera.cameraType == CameraType.Game && camera == Camera.main;
    }

    /// <summary>Aplica al Volume de la cámara (PC y visor) el umbral de bloom que corresponde a la luz medida.</summary>
    [DisallowMultipleComponent]
    public sealed class AdaptiveBloom : MonoBehaviour
    {
        private const float SampleTimeout = 1f;

        private AdaptiveBloomRendererFeature rendererFeature;
        private Volume volume;
        private VolumeProfile profile;
        private Bloom bloom;
        private LightLevel level;
        private float secondsAtLevel;
        private float elapsed;
        private float duration;
        private float from;
        private float lastSampleTime;
        private float lastBrightSampleTime;
        private bool hasSample;

        /// <summary>Medición y estado visible durante la calibración del bloom.</summary>
        public bool IsApplying => volume != null && volume.enabled;
        public float Luminance { get; private set; }
        public LightLevel MeasuredLevel { get; private set; }
        public LightLevel TargetLevel => level;
        public float AppliedThreshold => bloom.threshold.value;
        public float TargetThreshold { get; private set; }
        public float SecondsAtLevel => secondsAtLevel;
        public float TransitionRemaining => duration - elapsed;

        private void Awake()
        {
            var host = new GameObject("Bloom adaptativo") { hideFlags = HideFlags.DontSave };
            host.transform.SetParent(transform, false);
            volume = host.AddComponent<Volume>();
            volume.enabled = false;
            volume.isGlobal = true;
            volume.priority = 100f;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;
            bloom = profile.Add<Bloom>(false);
            bloom.threshold.overrideState = true;
        }

        internal void Measure(float luminance, AdaptiveBloomRendererFeature feature)
        {
            if (!AdaptiveBloomGate.Enabled || !isActiveAndEnabled || !feature.AdaptationEnabled) return;

            rendererFeature = feature;
            var settings = feature.ActiveSettings;
            lastSampleTime = Time.unscaledTime;
            Luminance = luminance;

            float now = Time.time;
            var previous = hasSample ? level : LightLevel.Indoor;
            MeasuredLevel = settings.MeasureLevel(luminance, previous);
            if (MeasuredLevel == LightLevel.Bright) lastBrightSampleTime = now;
            var next = settings.RetainLevel(MeasuredLevel, previous, now - lastBrightSampleTime);
            float threshold = settings.ThresholdFor(next);
            bool changedLevel = !hasSample || next != level;
            if (changedLevel || !Mathf.Approximately(threshold, TargetThreshold))
            {
                from = hasSample ? bloom.threshold.value : settings.ThresholdFor(LightLevel.Indoor);
                duration = settings.TransitionDuration(secondsAtLevel);
                elapsed = 0f;
                level = next;
                TargetThreshold = threshold;
            }

            if (changedLevel) secondsAtLevel = 0f;
            hasSample = true;
        }

        internal bool RefreshVolume()
        {
            bool proposal = AdaptiveBloomGate.Enabled && rendererFeature != null && rendererFeature.AdaptationEnabled;
            if (proposal && hasSample && Time.unscaledTime - lastSampleTime > SampleTimeout)
                ResetAdaptation();

            bool apply = proposal && hasSample;
            if (volume.enabled != apply) volume.enabled = apply;
            return apply;
        }

        private void Update()
        {
            if (!RefreshVolume()) return;
            secondsAtLevel += Time.deltaTime;
            elapsed = Mathf.Min(elapsed + Time.deltaTime, duration);
            bloom.threshold.value = Interpolate(from, TargetThreshold, elapsed, duration);
        }

        private void OnDisable() => ResetAdaptation();

        private void ResetAdaptation()
        {
            hasSample = false;
            secondsAtLevel = 0f;
            if (volume != null) volume.enabled = false;
        }

        private void OnDestroy()
        {
            if (volume != null) Destroy(volume.gameObject);
            Destroy(bloom);
            Destroy(profile);
        }
    }
}

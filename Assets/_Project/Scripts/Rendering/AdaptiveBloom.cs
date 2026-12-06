using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static SpellSimulator.Rendering.AdaptiveBloomMath;

namespace SpellSimulator.Rendering
{
    /// <summary>Aplica al Volume de la cámara de PC el umbral de bloom que corresponde a la luz medida.</summary>
    [DisallowMultipleComponent]
    public sealed class AdaptiveBloom : MonoBehaviour
    {
        private const float SampleTimeout = 1f;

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

        private void Awake()
        {
            var host = new GameObject("Bloom adaptativo PC") { hideFlags = HideFlags.DontSave };
            host.transform.SetParent(transform, false);
            volume = host.AddComponent<Volume>();
            volume.enabled = false;
            volume.isGlobal = true;
            volume.priority = 100f;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;
            bloom = profile.Add<Bloom>(false);
            bloom.threshold.Override(Threshold(LightLevel.Indoor));
        }

        internal void Measure(float luminance, float darkBoundary, float brightBoundary)
        {
            if (!PcVisuals.ProposalEnabled || !isActiveAndEnabled) return;

            lastSampleTime = Time.unscaledTime;
            float now = Time.time;
            var previous = hasSample ? level : LightLevel.Indoor;
            var measured = Classify(luminance, previous, darkBoundary, brightBoundary);
            if (measured == LightLevel.Bright) lastBrightSampleTime = now;
            var next = RetainBrightLevel(measured, previous, now - lastBrightSampleTime);
            if (!hasSample || next != level)
            {
                from = hasSample ? bloom.threshold.value : Threshold(LightLevel.Indoor);
                duration = Duration(secondsAtLevel);
                elapsed = 0f;
                secondsAtLevel = 0f;
                level = next;
            }

            hasSample = true;
        }

        internal bool RefreshVolume()
        {
            bool proposal = PcVisuals.ProposalEnabled;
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
            bloom.threshold.value = Interpolate(from, Threshold(level), elapsed, duration);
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

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SpellSimulator.Player;
using SpellSimulator.Reactions;

namespace SpellSimulator.Rendering
{
    /// <summary>Postproceso de PC y tinte bajo el agua según la posición de la cámara.</summary>
    [DefaultExecutionOrder(1000)]
    public sealed class PcVisuals : MonoBehaviour
    {
        private const string ProfilePath = "PcPostProcess";
        private const float FullTintDepth = 0.65f;
        private Volume grading;
        private Volume underwater;
        private VolumeProfile underwaterProfile;
        private ColorAdjustments underwaterColor;
        private bool proposal;

        public float UnderwaterWeight => underwater.weight;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (PlatformDetector.IsVR) return;
            var root = new GameObject("Visuales PC");
            DontDestroyOnLoad(root);
            root.AddComponent<PcVisuals>();
        }

        private void Awake()
        {
            grading = AddVolume("Color PC", 10f, Resources.Load<VolumeProfile>(ProfilePath));
            grading.weight = 1f;
            underwaterProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            underwaterColor = underwaterProfile.Add<ColorAdjustments>();
            underwaterColor.colorFilter.Override(new Color(0.38f, 0.73f, 1f));
            underwaterColor.postExposure.Override(-0.35f);
            underwater = AddVolume("Bajo el agua", 20f, underwaterProfile);
            SetProposal(true);
        }

        /// <summary>Activa los aportes de PC sobre el perfil global de la escena.</summary>
        public void SetProposal(bool enabled)
        {
            proposal = enabled;
            grading.enabled = enabled && grading.sharedProfile != null;
            underwater.enabled = enabled;
            LateUpdate();
        }

        private void LateUpdate()
        {
            float weight = 0f;
            var camera = proposal ? Camera.main : null;
            if (camera != null)
            {
                Vector3 view = camera.transform.position;
                var bodies = WaterVolume.All;
                for (int i = 0; i < bodies.Count; i++)
                {
                    Bounds bounds = bodies[i].Bounds;
                    if (bounds.Contains(view))
                        weight = Mathf.Max(weight, Mathf.Clamp01((bounds.max.y - view.y) / FullTintDepth));
                }
            }
            underwater.weight = weight;
        }

        private Volume AddVolume(string label, float priority, VolumeProfile profile)
        {
            var child = new GameObject(label);
            child.transform.SetParent(transform, false);
            var volume = child.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = priority;
            volume.weight = 0f;
            volume.sharedProfile = profile;
            return volume;
        }

        private void OnDestroy()
        {
            Destroy(underwaterColor);
            Destroy(underwaterProfile);
        }
    }
}

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SpellSimulator.Player;
using SpellSimulator.Reactions;

namespace SpellSimulator.Rendering
{
    /// <summary>Tinte de PC al cruzar la superficie del agua.</summary>
    [DefaultExecutionOrder(1000)]
    public sealed class PcVisuals : MonoBehaviour
    {
        private const float SurfaceTintWeight = 0.65f;
        private const float FullTintDepth = 0.30f;
        private Volume underwater;
        private VolumeProfile underwaterProfile;
        private ColorAdjustments underwaterColor;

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
            underwaterProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            underwaterColor = underwaterProfile.Add<ColorAdjustments>();
            underwaterColor.colorFilter.Override(new Color(0.38f, 0.73f, 1f));

            underwater = gameObject.AddComponent<Volume>();
            underwater.isGlobal = true;
            underwater.priority = 20f;
            underwater.sharedProfile = underwaterProfile;
            SetProposal(true);
        }

        /// <summary>Activa el aporte subacuático sobre el Volume editado en la escena.</summary>
        public void SetProposal(bool enabled)
        {
            underwater.enabled = enabled;
            LateUpdate();
        }

        private void LateUpdate()
        {
            float weight = 0f;
            var camera = underwater.enabled ? Camera.main : null;
            if (camera != null)
            {
                Vector3 view = camera.transform.position;
                var bodies = WaterVolume.All;
                for (int i = 0; i < bodies.Count; i++)
                {
                    Bounds bounds = bodies[i].Bounds;
                    float depth = bounds.max.y - view.y;
                    if (depth > 0f && bounds.Contains(view))
                    {
                        float tint = Mathf.Lerp(SurfaceTintWeight, 1f, depth / FullTintDepth);
                        weight = Mathf.Max(weight, tint);
                    }
                }
            }
            underwater.weight = weight;
        }

        private void OnDestroy()
        {
            Destroy(underwaterColor);
            Destroy(underwaterProfile);
        }
    }
}

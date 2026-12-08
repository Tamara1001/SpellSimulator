using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using SpellSimulator.Player;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Aplica <see cref="GraphicsQuality"/> al URP asset activo en runtime (render scale, MSAA, sombras, HDR), a los
    /// contornos y, en VR, apaga el post-proceso de las cámaras y prende el foveated rendering. Se aplica al cargar cada
    /// escena y cada vez que cambia el nivel. En el Editor guarda los valores originales del asset y los restaura al salir
    /// de Play, para no ensuciar el asset. Los niveles de Quality de Unity (Mobile/PC) son por plataforma: no se tocan.
    /// </summary>
    public static class GraphicsQualityApplier
    {
        /// <summary>Foveated rendering en VR (0 = apagado, 1 = máximo): menos resolución en los bordes del lente.</summary>
        private const float VrFoveationLevel = 0.7f;

        private static bool hooked;
        private static readonly List<XRDisplaySubsystem> Displays = new List<XRDisplaySubsystem>();

#if UNITY_EDITOR
        private static UniversalRenderPipelineAsset savedAsset;
        private static float sScale, sDistance;
        private static int sCascades, sMsaa;
        private static bool sHdr;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (!hooked)
            {
                hooked = true;
                GraphicsQuality.Changed += Apply;
                SceneManager.sceneLoaded += (_, __) => Apply(GraphicsQuality.Current);
#if UNITY_EDITOR
                UnityEditor.EditorApplication.playModeStateChanged += OnPlayMode;
#endif
            }
            Apply(GraphicsQuality.Current);
        }

        public static void Apply(GraphicsQualityLevel level)
        {
            bool isVr = PlatformDetector.IsVR;
            var p = GraphicsQuality.Get(level, isVr);
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
#if UNITY_EDITOR
                if (savedAsset != urp)
                {
                    Restore();
                    savedAsset = urp;
                    sScale = urp.renderScale; sDistance = urp.shadowDistance; sCascades = urp.shadowCascadeCount;
                    sMsaa = urp.msaaSampleCount; sHdr = urp.supportsHDR;
                }
#endif
                urp.renderScale = p.RenderScale;
                urp.msaaSampleCount = p.MsaaSamples;
                urp.shadowDistance = p.ShadowDistance;
                urp.shadowCascadeCount = p.ShadowCascades;
                urp.supportsHDR = p.Hdr;
            }
            OutlineRendererFeature.SetGlobalStrength(p.Outline ? 1f : 0f);
            SetInkWidth(p.InkWidth);
            if (!isVr) return;
            ApplyCameraPostProcess(p.PostProcess);
            ApplyFoveation();
        }

        /// <summary>Prende o apaga el contorno de tinta (pass InkOutline de StylizedLit). Global en 0 = prendido (default).</summary>
        public static void SetInkOutline(bool on) => SetInkWidth(on ? 1f : 0f);

        /// <summary>Grosor del contorno de tinta: 1 completo, 0 apagado. El shader multiplica por (1 - _InkOutlineOff).</summary>
        public static void SetInkWidth(float width) => Shader.SetGlobalFloat(InkOutlineOffId, 1f - Mathf.Clamp01(width));

        private static readonly int InkOutlineOffId = Shader.PropertyToID("_InkOutlineOff");

        private static void ApplyCameraPostProcess(bool on)
        {
            var cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < cameras.Length; i++)
                if (cameras[i].TryGetComponent(out UniversalAdditionalCameraData data))
                    data.renderPostProcessing = on;
        }

        private static void ApplyFoveation()
        {
            SubsystemManager.GetSubsystems(Displays);
            for (int i = 0; i < Displays.Count; i++) Displays[i].foveatedRenderingLevel = VrFoveationLevel;
        }

#if UNITY_EDITOR
        private static void OnPlayMode(UnityEditor.PlayModeStateChange state)
        {
            if (state == UnityEditor.PlayModeStateChange.ExitingPlayMode) Restore();
        }

        private static void Restore()
        {
            if (savedAsset == null) return;
            savedAsset.renderScale = sScale; savedAsset.shadowDistance = sDistance;
            savedAsset.shadowCascadeCount = sCascades; savedAsset.msaaSampleCount = sMsaa;
            savedAsset.supportsHDR = sHdr;
        }
#endif
    }
}

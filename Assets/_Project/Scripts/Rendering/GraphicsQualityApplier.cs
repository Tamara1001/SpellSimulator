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
    /// Aplica <see cref="GraphicsQuality.Profile"/> (calidad + ajustes sueltos de Ajustes → Video) al URP asset activo en runtime
    /// (render scale, MSAA, sombras, HDR), al bloom, a los contornos y, en VR y WebGL, al post-proceso de las cámaras; en VR prende el
    /// foveated rendering. En WebGL la escala sale del tope de píxeles 3D y se recalcula si cambia el tamaño del lienzo, y el paso
    /// máximo de tiempo baja a 0,1 s. Se aplica al cargar cada escena y cada vez que cambia algo. En el Editor guarda los valores
    /// originales del asset y los restaura al salir de Play, para no ensuciar el asset. Los niveles de Quality de Unity (Mobile/PC)
    /// son por plataforma: no se tocan.
    /// </summary>
    public static class GraphicsQualityApplier
    {
        /// <summary>Foveated rendering en VR (0 = apagado, 1 = máximo): menos resolución en los bordes del lente.</summary>
        private const float VrFoveationLevel = 0.7f;
        /// <summary>WebGL: con pocos cuadros, la física no corre más de 5 pasos por cuadro (antes, hasta 16 con 0,333 s).</summary>
        private const float WebGlMaxDeltaTime = 0.1f;
        private const float BloomOffPriority = 1000f;

        private static int lastWidth, lastHeight;
        private static Volume bloomOff;
        private static Volume motionBlurOff;
        private static Light sun;
        private static LightShadows sunShadows;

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
                RenderPipelineManager.beginContextRendering += FollowCanvasSize;
#if UNITY_EDITOR
                UnityEditor.EditorApplication.playModeStateChanged += OnPlayMode;
#endif
            }
            Apply(GraphicsQuality.Current);
        }

        public static void Apply(GraphicsQualityLevel level)
        {
            bool isVr = PlatformDetector.IsVR;
            bool isWeb = PlatformDetector.IsWebGL;
            GraphicsProfile p = GraphicsQuality.Profile;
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
                lastWidth = Screen.width;
                lastHeight = Screen.height;
                urp.renderScale = GraphicsOptions.CappedScale(p.RenderScale, p.PixelCap, lastWidth, lastHeight);
                urp.msaaSampleCount = p.MsaaSamples;
                urp.shadowDistance = p.ShadowDistance;
                urp.shadowCascadeCount = p.ShadowCascades;
                urp.supportsHDR = p.Hdr;
            }
            SetSunShadows(p.ShadowDistance > 0f);
            SetBloom(p.Bloom);
            // En WebGL el motion blur de cámara deja un arrastre fijo: lo cercano (manos, grimorio, avatares) se mezcla con el fondo
            // y parece transparente; en VR marea. Solo queda en PC (ya suave en el perfil).
            SetMotionBlur(PostProcessPolicy.IsActive(PostProcessEffect.MotionBlur, isVr) && !isWeb);
            OutlineRendererFeature.SetGlobalStrength(p.OutlineStrength);
            SetInkWidth(p.InkWidth);
            if (isWeb) Time.maximumDeltaTime = WebGlMaxDeltaTime;
            // En PC el post-proceso queda siempre como lo pone la escena; en VR y WebGL lo decide el perfil.
            if (isVr || isWeb) ApplyCameraPostProcess(p.PostProcess);
            if (isVr) ApplyFoveation();
        }

        /// <summary>Con tope de píxeles (WebGL), si cambia el tamaño del lienzo (ventana, pantalla completa) se recalcula la escala.</summary>
        private static void FollowCanvasSize(ScriptableRenderContext context, List<Camera> cameras)
        {
            if (Screen.width == lastWidth && Screen.height == lastHeight) return;
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            GraphicsProfile p = GraphicsQuality.Profile;
            if (p.PixelCap <= 0) return;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
                urp.renderScale = GraphicsOptions.CappedScale(p.RenderScale, p.PixelCap, lastWidth, lastHeight);
        }

        /// <summary>Sin sombras: además de la distancia en 0, el sol deja de proyectarlas (se recuerda cómo estaba para volver).</summary>
        private static void SetSunShadows(bool on)
        {
            Light light = RenderSettings.sun;
            if (light == null)
            {
                var lights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
                for (int i = 0; i < lights.Length && light == null; i++)
                    if (lights[i].type == LightType.Directional) light = lights[i];
            }
            if (light == null) return;
            if (light != sun) { sun = light; sunShadows = light.shadows; }
            if (sunShadows == LightShadows.None) return;
            light.shadows = on ? sunShadows : LightShadows.None;
        }

        /// <summary>Sin brillo: un Volume global de prioridad alta deja el bloom en 0 sin tocar el perfil de la escena (ni el adaptativo).</summary>
        private static void SetBloom(bool on)
        {
            if (on || !Application.isPlaying)
            {
                if (bloomOff != null) bloomOff.enabled = false;
                return;
            }
            if (bloomOff == null)
            {
                var go = new GameObject("BloomApagado");
                Object.DontDestroyOnLoad(go);
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.name = "BloomApagado";
                profile.hideFlags = HideFlags.HideAndDontSave;
                Bloom bloom = profile.Add<Bloom>(true);
                bloom.intensity.Override(0f);
                bloomOff = go.AddComponent<Volume>();
                bloomOff.isGlobal = true;
                bloomOff.priority = BloomOffPriority;
                bloomOff.sharedProfile = profile;
            }
            bloomOff.enabled = true;
        }

        /// <summary>Sin motion blur: un Volume global de prioridad alta deja la intensidad en 0 sin tocar el perfil de la escena.</summary>
        private static void SetMotionBlur(bool on)
        {
            if (on || !Application.isPlaying)
            {
                if (motionBlurOff != null) motionBlurOff.enabled = false;
                return;
            }
            if (motionBlurOff == null)
            {
                var go = new GameObject("MotionBlurApagado");
                Object.DontDestroyOnLoad(go);
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.name = "MotionBlurApagado";
                profile.hideFlags = HideFlags.HideAndDontSave;
                MotionBlur blur = profile.Add<MotionBlur>(true);
                blur.intensity.Override(0f);
                motionBlurOff = go.AddComponent<Volume>();
                motionBlurOff.isGlobal = true;
                motionBlurOff.priority = BloomOffPriority;
                motionBlurOff.sharedProfile = profile;
            }
            motionBlurOff.enabled = true;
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

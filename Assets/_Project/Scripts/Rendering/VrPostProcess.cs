using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Qué deja prendido el post-proceso del visor en cada nivel (post-vr19, lógica pura; tests: VrPostProcessTests). El rango del bloom
    /// (umbral, intensidad, dispersión, tonemapping) es el de PC: lo ponen el perfil de la escena y el bloom adaptativo con el mismo
    /// <c>PcAdaptiveBloom</c>. Acá solo se decide lo que cuesta: AO, iteraciones del bloom.
    /// </summary>
    public static class VrPostPolicy
    {
        /// <summary>
        /// Desde qué nivel de post-proceso va la oclusión ambiental (SSAO a media resolución, 4 muestras, desenfoque Kawase; estimado
        /// Quest 2 ≈ 3–4 ms, Quest 3 ≈ 1,5–2 ms). En Bajo no da: queda apagada. Si en el Quest 2 Medio no llega a 72 Hz, subir a PostHigh.
        /// </summary>
        public const int AmbientOcclusionMinPost = GraphicsOptions.PostMedium;

        /// <summary>¿Va la oclusión ambiental con este nivel de post-proceso del visor?</summary>
        public static bool AmbientOcclusion(int postQuality) => postQuality >= AmbientOcclusionMinPost;

        /// <summary>
        /// Iteraciones del bloom desde un cuarto de resolución: 5 llega al mismo radio que PC (6 desde la mitad); Medio y Bajo se
        /// quedan más cerca del brillo (menos pases). Sin post-proceso, 0.
        /// </summary>
        public static int BloomIterations(int postQuality)
        {
            if (postQuality <= GraphicsOptions.PostOff) return 0;
            if (postQuality >= GraphicsOptions.PostHigh) return 5;
            return postQuality == GraphicsOptions.PostMedium ? 4 : 3;
        }
    }

    /// <summary>
    /// Post-proceso del visor para Bajo, Medio y Alto de Ajustes → Video. El color, el tonemapping y el rango del bloom son los de la
    /// escena (iguales a PC, con HDR); este Volume solo baja el costo del bloom. La oclusión ambiental es la feature SSAO del
    /// Mobile_Renderer (la agrega Render &gt; Post VR) y se prende por nivel; en WebGL, que comparte ese renderer, queda apagada.
    /// </summary>
    public static class VrPostProcess
    {
        // Debajo del bloom adaptativo (que solo pisa el umbral) y del «Brillo: No» (prioridad 1000).
        private const float Priority = 90f;
        /// <summary>Nombre de la feature SSAO del visor en Mobile_RPAsset (la de PC_Renderer no se toca).</summary>
        public const string AmbientOcclusionFeatureName = "SSAO VR";
        private static Volume volume;
        private static Bloom bloom;
        private static ScreenSpaceAmbientOcclusion ambientOcclusion;
        private static UniversalRenderPipelineAsset ambientOcclusionAsset;
#if UNITY_EDITOR
        private static bool savedAmbientOcclusion;
        private static ScreenSpaceAmbientOcclusion savedAmbientOcclusionFeature;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            GraphicsQuality.Changed -= Apply;
            GraphicsQuality.Changed += Apply;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged -= OnPlayMode;
            UnityEditor.EditorApplication.playModeStateChanged += OnPlayMode;
#endif
            Apply(GraphicsQuality.Current);
        }

        private static void Apply(GraphicsQualityLevel _)
        {
            GraphicsProfile options = GraphicsQuality.Profile;
            // Tabla del visor (en el Editor también con GraphicsQuality.PlatformOverride, para las capturas del harness).
            bool vr = GraphicsQuality.Platform == GraphicsPlatform.Vr;
            bool on = vr && options.PostQuality > GraphicsOptions.PostOff && options.PostProcess;
            SetAmbientOcclusion(on && VrPostPolicy.AmbientOcclusion(options.PostQuality));
            if (!on)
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

                bloom = profile.Add<Bloom>();
                bloom.downscale.Override(BloomDownscaleMode.Quarter);
                bloom.highQualityFiltering.Override(false);
            }

            bloom.maxIterations.Override(VrPostPolicy.BloomIterations(options.PostQuality));
            volume.enabled = true;
        }

        /// <summary>Prende o apaga la SSAO del renderer en uso (si la tiene). Solo recorre las features al cambiar el nivel.</summary>
        private static void SetAmbientOcclusion(bool on)
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp == null) return;
            if (urp != ambientOcclusionAsset)
            {
                ambientOcclusionAsset = urp;
                ambientOcclusion = FindAmbientOcclusion(urp);
#if UNITY_EDITOR
                if (ambientOcclusion != null && ambientOcclusion != savedAmbientOcclusionFeature)
                {
                    RestoreAmbientOcclusion();
                    savedAmbientOcclusionFeature = ambientOcclusion;
                    savedAmbientOcclusion = ambientOcclusion.isActive;
                }
#endif
            }
            if (ambientOcclusion == null) return;
            if (ambientOcclusion.isActive != on) ambientOcclusion.SetActive(on);
        }

        private static ScreenSpaceAmbientOcclusion FindAmbientOcclusion(UniversalRenderPipelineAsset urp)
        {
            var renderers = urp.rendererDataList;
            for (int r = 0; r < renderers.Length; r++)
            {
                if (renderers[r] == null) continue;
                var features = renderers[r].rendererFeatures;
                for (int i = 0; i < features.Count; i++)
                    if (features[i] is ScreenSpaceAmbientOcclusion ssao && ssao.name == AmbientOcclusionFeatureName) return ssao;
            }
            return null;
        }

#if UNITY_EDITOR
        // En el Editor SetActive cambia el asset del renderer: al salir de Play vuelve como estaba (como GraphicsQualityApplier).
        private static void OnPlayMode(UnityEditor.PlayModeStateChange state)
        {
            if (state != UnityEditor.PlayModeStateChange.ExitingPlayMode) return;
            RestoreAmbientOcclusion();
            ambientOcclusionAsset = null;
            ambientOcclusion = null;
        }

        private static void RestoreAmbientOcclusion()
        {
            if (savedAmbientOcclusionFeature != null && savedAmbientOcclusionFeature.isActive != savedAmbientOcclusion)
                savedAmbientOcclusionFeature.SetActive(savedAmbientOcclusion);
            savedAmbientOcclusionFeature = null;
        }
#endif
    }
}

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
    /// (render scale, MSAA, sombras, HDR), al bloom, a los contornos, a la calidad del post-proceso, a la distancia del follaje
    /// (<see cref="GraphicsQualityFoliage"/>) y, en VR y WebGL, al post-proceso de las cámaras; en VR prende el
    /// foveated rendering. En WebGL la escala sale del tope de píxeles 3D y se recalcula si cambia el tamaño del lienzo, y el paso
    /// máximo de tiempo baja a 0,1 s. Se aplica al cargar cada escena y cada vez que cambia algo. En el Editor guarda los valores
    /// originales del asset y los restaura al salir de Play, para no ensuciar el asset. Los niveles de Quality de Unity (Mobile/PC)
    /// son por plataforma: no se tocan.
    /// </summary>
    public static class GraphicsQualityApplier
    {
        /// <summary>
        /// Con pocos cuadros, la física no corre más de 5 pasos por cuadro (antes, hasta 16 con 0,333 s): primero solo en WebGL, desde la
        /// fase B de optimización en todas las plataformas. Es el mismo valor que deja <c>PhysicsSettingsSetup</c> en el TimeManager; acá se
        /// asegura aunque el asset todavía no se haya actualizado.
        /// </summary>
        private const float MaxPhysicsDeltaTime = 0.1f;
        private const float BloomOffPriority = 1000f;

        private static int lastWidth, lastHeight;
        private static Volume bloomOff;
        private static Volume motionBlurOff;
        private static Volume postTrim;
        private static VolumeComponent[] postTrimParts;
        private static readonly List<UniversalAdditionalCameraData> PcPostOff = new List<UniversalAdditionalCameraData>();

        /// <summary>Efectos que el ajuste «Post-proceso» puede apagar (el resto: tonemapping, color y bloom, que tiene su ajuste).</summary>
        private static readonly PostProcessEffect[] TrimmableEffects =
        {
            PostProcessEffect.Vignette, PostProcessEffect.FilmGrain, PostProcessEffect.DepthOfField,
            PostProcessEffect.ChromaticAberration, PostProcessEffect.LensDistortion, PostProcessEffect.MotionBlur,
        };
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
                // rendimiento26 (W12): sin foco, «En segundo plano: Ahorra» baja los cuadros; la red sigue (el bucle no se para).
                Application.focusChanged += _ => ApplyFrameRate(GraphicsQuality.Profile);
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
            SetPostTrim(p.PostQuality, isVr);
            GraphicsQualityFoliage.SetFoliage(p.FoliageDistance, p.GrassDensity);
            OutlineRendererFeature.SetGlobalStrength(p.OutlineStrength);
            SetInkWidth(p.InkWidth);
            SetInkPass(p.InkWidth > 0.001f);
            SetLiteShading(UsesLiteShading(isVr, isWeb, GraphicsQuality.CurrentPreset));
            if (Time.maximumDeltaTime > MaxPhysicsDeltaTime) Time.maximumDeltaTime = MaxPhysicsDeltaTime;
            // En VR y WebGL lo decide el perfil en todas las cámaras; en PC queda como lo pone la escena salvo que el jugador lo apague.
            if (isVr || isWeb) ApplyCameraPostProcess(p.PostProcess);
            else SetPcPostProcess(p.PostProcess);
            if (isVr)
            {
                ApplyFoveation(p.Foveation);
                VrRefreshRate.Request(p.RefreshRate);
            }
            else ApplyFrameRate(p);
        }

        /// <summary>
        /// Tope de cuadros (rendimiento26, W1) y ahorro sin foco (W12), fuera del visor (el visor manda con su frecuencia). Los perfiles de
        /// calidad tienen vSync apagado, así que el tope se cumple.
        /// </summary>
        private static void ApplyFrameRate(GraphicsProfile p)
        {
            if (PlatformDetector.IsVR) return;
            Application.targetFrameRate = GraphicsOptions.TargetFrameRate(p.FrameRate, p.BackgroundSaving, Application.isFocused);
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

        /// <summary>
        /// Calidad del post-proceso: un Volume global de prioridad alta apaga los efectos que el nivel no deja (viñeta, grano, profundidad
        /// de campo, aberración, distorsión, motion blur) sin tocar los perfiles de la escena; lo que queda prendido usa sus valores.
        /// </summary>
        private static void SetPostTrim(int level, bool isVr)
        {
            bool any = false;
            for (int i = 0; i < TrimmableEffects.Length; i++)
                if (!PostProcessPolicy.IsActive(TrimmableEffects[i], isVr, level)) any = true;
            if (!any || level <= GraphicsOptions.PostOff || !Application.isPlaying)
            {
                if (postTrim != null) postTrim.enabled = false;
                return;
            }
            if (postTrim == null)
            {
                var go = new GameObject("PostProcesoRecortado");
                Object.DontDestroyOnLoad(go);
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.name = "PostProcesoRecortado";
                profile.hideFlags = HideFlags.HideAndDontSave;
                Vignette vignette = profile.Add<Vignette>(true);
                vignette.intensity.Override(0f);
                FilmGrain grain = profile.Add<FilmGrain>(true);
                grain.intensity.Override(0f);
                DepthOfField dof = profile.Add<DepthOfField>(true);
                dof.mode.Override(DepthOfFieldMode.Off);
                ChromaticAberration chroma = profile.Add<ChromaticAberration>(true);
                chroma.intensity.Override(0f);
                LensDistortion lens = profile.Add<LensDistortion>(true);
                lens.intensity.Override(0f);
                MotionBlur blur = profile.Add<MotionBlur>(true);
                blur.intensity.Override(0f);
                // Mismo orden que TrimmableEffects.
                postTrimParts = new VolumeComponent[] { vignette, grain, dof, chroma, lens, blur };
                postTrim = go.AddComponent<Volume>();
                postTrim.isGlobal = true;
                postTrim.priority = BloomOffPriority;
                postTrim.sharedProfile = profile;
            }
            for (int i = 0; i < TrimmableEffects.Length; i++)
                postTrimParts[i].active = !PostProcessPolicy.IsActive(TrimmableEffects[i], isVr, level);
            postTrim.enabled = true;
        }

        /// <summary>
        /// PC: con «Post-proceso: No» se apaga en las cámaras que lo tenían; al volver a prenderlo se prende solo en esas (las cámaras que
        /// la escena dejó sin post-proceso siguen así).
        /// </summary>
        private static void SetPcPostProcess(bool on)
        {
            if (on)
            {
                for (int i = 0; i < PcPostOff.Count; i++)
                    if (PcPostOff[i] != null) PcPostOff[i].renderPostProcessing = true;
                PcPostOff.Clear();
                return;
            }
            var cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < cameras.Length; i++)
                if (cameras[i].TryGetComponent(out UniversalAdditionalCameraData data) && data.renderPostProcessing)
                {
                    data.renderPostProcessing = false;
                    PcPostOff.Add(data);
                }
        }

        /// <summary>Prende o apaga el contorno de tinta (pass InkOutline de StylizedLit). Global en 0 = prendido (default).</summary>
        public static void SetInkOutline(bool on) => SetInkWidth(on ? 1f : 0f);

        /// <summary>Grosor del contorno de tinta: 1 completo, 0 apagado. El shader multiplica por (1 - _InkOutlineOff).</summary>
        public static void SetInkWidth(float width) => Shader.SetGlobalFloat(InkOutlineOffId, 1f - Mathf.Clamp01(width));

        private static readonly int InkOutlineOffId = Shader.PropertyToID("_InkOutlineOff");

        /// <summary>
        /// KI-253 (quest-shader): ¿va la variante liviana de StylizedLit (keyword global <c>_STYLIZED_LITE</c>)? En el visor en Bajo y Medio
        /// (Alto deja la completa para comparar) y en el navegador en Bajo. La variante solo existe en plataformas móviles (Android, WebGL):
        /// en PC prender la keyword no cambia nada.
        /// </summary>
        public static bool UsesLiteShading(bool isVr, bool isWeb, int preset)
        {
            if (isVr) return preset <= GraphicsOptions.PresetMedium;
            if (isWeb) return preset <= GraphicsOptions.PresetLow;
            return false;
        }

        private static readonly GlobalKeyword LiteShadingKeyword = GlobalKeyword.Create("_STYLIZED_LITE");

        /// <summary>Prende o apaga la variante liviana de StylizedLit (también la usa <see cref="GraphicsBench"/> con «lite» / «completo»).</summary>
        public static void SetLiteShading(bool on) => Shader.SetKeyword(LiteShadingKeyword, on);

        // red31 (KI-253): con el contorno en «No» el casco de tinta se dibujaba igual (pegado detrás de la malla, invisible): cada objeto
        // se pintaba otra vez. En el Quest 3 eso cuesta ~8-11 cuadros. Apagar el pase del material lo evita. Solo en el juego instalado:
        // en el Editor SetShaderPassEnabled escribe el .mat.
        private const string InkPassTag = "SRPDefaultUnlit", InkShaderName = "SpellSimulator/StylizedLit";
        private static readonly HashSet<Material> InkPassOff = new HashSet<Material>();
        private static Shader inkShader;

        /// <summary>Prende o apaga el pase InkOutline de los StylizedLit; solo vuelve a prender los que apagó él (los «sin tinta» de siempre quedan así).</summary>
        private static void SetInkPass(bool on)
        {
            if (Application.isEditor) return;
            InkPassOff.RemoveWhere(m => m == null); // materiales ya destruidos (cambio de escena): si no, Count nunca vuelve a 0
            if (on && InkPassOff.Count == 0) return;
            Material[] all = Resources.FindObjectsOfTypeAll<Material>();
            for (int i = 0; i < all.Length; i++)
            {
                Material m = all[i];
                if (m == null) continue;
                Shader sh = m.shader;
                if (sh == null) continue;
                // shader.name crea un string por material: se compara por referencia una vez hallado.
                if (inkShader == null) { if (sh.name != InkShaderName) continue; inkShader = sh; }
                else if (sh != inkShader) continue;
                if (on) { if (InkPassOff.Remove(m)) m.SetShaderPassEnabled(InkPassTag, true); }
                else if (m.GetShaderPassEnabled(InkPassTag)) { m.SetShaderPassEnabled(InkPassTag, false); InkPassOff.Add(m); }
            }
        }

        private static void ApplyCameraPostProcess(bool on)
        {
            var cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < cameras.Length; i++)
                if (cameras[i].TryGetComponent(out UniversalAdditionalCameraData data))
                    data.renderPostProcessing = on;
        }

        /// <summary>
        /// Foveated rendering del visor (rendimiento26, V3: nivel del ajuste; antes fijo en 0,7). Con seguimiento de ojos (Quest Pro) el
        /// centro nítido sigue la mirada: se permite siempre y el runtime lo usa solo si el visor lo tiene.
        /// </summary>
        private static void ApplyFoveation(float level)
        {
            SubsystemManager.GetSubsystems(Displays);
            for (int i = 0; i < Displays.Count; i++)
            {
                Displays[i].foveatedRenderingLevel = level;
                // quest2_27: el centro nítido sigue la mirada solo si el visor puede tener seguimiento de ojos (Quest Pro, o uno que no se
                // reconoció); en Quest 2 / 3 / 3S queda fijo al centro sin pedirlo.
                Displays[i].foveatedRenderingFlags = level > 0f && HeadsetModel.MayHaveEyeTracking(PlatformDetector.Headset)
                    ? XRDisplaySubsystem.FoveatedRenderingFlags.GazeAllowed
                    : XRDisplaySubsystem.FoveatedRenderingFlags.None;
            }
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

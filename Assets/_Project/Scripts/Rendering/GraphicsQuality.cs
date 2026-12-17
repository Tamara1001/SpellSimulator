using System;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Rendering
{
    public enum GraphicsQualityLevel { Low = 0, Medium = 1, High = 2 }

    /// <summary>Efectos de pantalla completa cuyo estado se decide segun la plataforma.</summary>
    public enum PostProcessEffect { Vignette, MotionBlur, DepthOfField, FilmGrain, LensDistortion, ChromaticAberration, Bloom, Tonemapping, ColorAdjustments }

    /// <summary>Politica pura de efectos de post-procesado por plataforma.</summary>
    public static class PostProcessPolicy
    {
        /// <summary>En PC conserva el estado del perfil; en VR desactiva efectos costosos o de confort.</summary>
        public static bool IsActive(PostProcessEffect effect, bool isVr)
        {
            if (!isVr) return true;
            switch (effect)
            {
                case PostProcessEffect.Vignette:
                case PostProcessEffect.MotionBlur:
                case PostProcessEffect.DepthOfField:
                case PostProcessEffect.FilmGrain:
                case PostProcessEffect.LensDistortion:
                case PostProcessEffect.ChromaticAberration:
                    return false;
                default:
                    return true;
            }
        }

        /// <summary>
        /// Con el ajuste «Post-proceso» (<see cref="GraphicsOptions.PostLow"/>..<see cref="GraphicsOptions.PostHigh"/>): Bajo deja solo
        /// tonemapping, color y bloom; Medio suma la viñeta; Alto deja todo lo que traiga el perfil de la escena (los valores son del perfil,
        /// no de acá). En el visor, motion blur, profundidad de campo, distorsión y aberración quedan siempre apagados (marean); la viñeta y
        /// el grano siguen al nivel, para que el post-proceso de VR pueda recuperar el look.
        /// </summary>
        public static bool IsActive(PostProcessEffect effect, bool isVr, int level)
        {
            if (level <= GraphicsOptions.PostOff) return false;
            switch (effect)
            {
                case PostProcessEffect.Tonemapping:
                case PostProcessEffect.ColorAdjustments:
                case PostProcessEffect.Bloom:
                    return true;
                case PostProcessEffect.Vignette:
                    return level >= GraphicsOptions.PostMedium;
                case PostProcessEffect.FilmGrain:
                    return level >= GraphicsOptions.PostHigh;
                default:
                    return level >= GraphicsOptions.PostHigh && !isVr;
            }
        }
    }

    /// <summary>
    /// Presupuesto y multiplicadores de particulas segun perfil de calidad y visor VR (VFX-02).
    /// Constantes aprobadas: Quest/PCVR = 0.5 (tope 2.000); PC Baja = 0.5 (tope 2.500);
    /// PC Media = 0.75 (tope 4.500); PC Alta = 1.0 (tope 8.000).
    /// </summary>
    public static class ParticleBudget
    {
        public const float VrScale = 0.5f;
        public const int VrMaxAlive = 2000;

        public const float LowScale = 0.5f;
        public const int LowMaxAlive = 2500;

        public const float MediumScale = 0.75f;
        public const int MediumMaxAlive = 4500;

        public const float HighScale = 1.0f;
        public const int HighMaxAlive = 8000;

        /// <summary>Calculo estatico y puro del multiplicador segun perfil y plataforma VR.</summary>
        public static float CalculateScale(GraphicsQualityLevel level, bool isVr)
        {
            if (isVr) return VrScale;
            switch (level)
            {
                case GraphicsQualityLevel.Low: return LowScale;
                case GraphicsQualityLevel.Medium: return MediumScale;
                case GraphicsQualityLevel.High: return HighScale;
                default: return HighScale;
            }
        }

        public static float CalculateScale(GraphicsQualityLevel level) => CalculateScale(level, false);

        /// <summary>Calculo estatico y puro del tope global de particulas vivas segun perfil y VR.</summary>
        public static int CalculateMaxAlive(GraphicsQualityLevel level, bool isVr)
        {
            if (isVr) return VrMaxAlive;
            switch (level)
            {
                case GraphicsQualityLevel.Low: return LowMaxAlive;
                case GraphicsQualityLevel.Medium: return MediumMaxAlive;
                case GraphicsQualityLevel.High: return HighMaxAlive;
                default: return HighMaxAlive;
            }
        }

        public static int CalculateMaxAlive(GraphicsQualityLevel level) => CalculateMaxAlive(level, false);

        /// <summary>Multiplicador de particulas activo (0..1): el ajuste «Partículas» (por defecto, el de la calidad y la plataforma).</summary>
        public static float Scale => GraphicsQuality.Profile.ParticleScale;

        /// <summary>Tope global de particulas vivas para el ajuste actual.</summary>
        public static int MaxAlive => GraphicsQuality.Profile.ParticleMaxAlive;
    }

    /// <summary>
    /// Calidad grafica elegida en las Opciones del grimorio (Baja / Media / Alta). Logica pura: niveles, valores por nivel,
    /// default segun plataforma y ciclado. El guardado va en PlayerPrefs y la aplicacion a URP en
    /// <see cref="GraphicsQualityApplier"/>.
    /// </summary>
    public static class GraphicsQuality
    {
        public const string PrefKey = "gfxQuality";

        /// <summary>Valores que cambian con el nivel.</summary>
        public readonly struct Preset
        {
            public readonly float RenderScale, ShadowDistance, ParticleScale;
            public readonly int ShadowCascades, MsaaSamples;
            public readonly bool SoftShadows, Outline, Hdr, PostProcess;
            /// <summary>Grosor del contorno de tinta de las mallas (1 = completo, 0 = sin contorno).</summary>
            public readonly float InkWidth;

            public Preset(float renderScale, float shadowDistance, int cascades, bool softShadows, int msaa, bool outline, float particleScale)
                : this(renderScale, shadowDistance, cascades, softShadows, msaa, outline, particleScale, outline ? 1f : 0f, true, true) { }

            public Preset(float renderScale, float shadowDistance, int cascades, bool softShadows, int msaa, bool outline, float particleScale,
                float inkWidth, bool hdr, bool postProcess)
            {
                RenderScale = renderScale; ShadowDistance = shadowDistance; ShadowCascades = cascades;
                SoftShadows = softShadows; MsaaSamples = msaa; Outline = outline; ParticleScale = particleScale;
                InkWidth = inkWidth; Hdr = hdr; PostProcess = postProcess;
            }
        }

        // VR (Quest, GPU por mosaicos): MSAA 4x es barato, lo caro son los pases a pantalla completa. Sin contorno de pantalla
        // (pide un prepase de normales), tinta mas fina. post-vr19: HDR y post-proceso en los tres niveles (bloom con el rango de PC;
        // la AO y las iteraciones del bloom dependen del nivel, ver VrPostPolicy).
        private static readonly Preset[] VrPresets =
        {
            new Preset(0.85f, 12f, 1, false, 1, false, ParticleBudget.VrScale, 0f, false, false),   // 2026-12-17: Baja sin brillo/HDR ni post (KI-253)
            new Preset(0.9f, 20f, 1, false, 2, false, ParticleBudget.VrScale, 0.5f, true, true),   // 2026-12-17: Media al 90 % (KI-253)
            new Preset(1.15f, 30f, 1, false, 4, false, ParticleBudget.VrScale, 0.5f, true, true),
        };

        private static readonly Preset[] Presets =
        {
            new Preset(0.7f, 15f, 1, false, 1, false, ParticleBudget.LowScale),
            new Preset(0.85f, 30f, 2, false, 2, true, ParticleBudget.MediumScale),
            new Preset(1f, 60f, 4, true, 4, true, ParticleBudget.HighScale),
        };

        public static Preset Get(GraphicsQualityLevel level) => Get(level, false);

        public static Preset Get(GraphicsQualityLevel level, bool isVr) => (isVr ? VrPresets : Presets)[Clamp((int)level)];

        /// <summary>Default: WebGL y Android (Quest) = Media, el resto (PC) = Alta.</summary>
        public static GraphicsQualityLevel DefaultFor(RuntimePlatform platform) =>
            platform == RuntimePlatform.WebGLPlayer || platform == RuntimePlatform.Android
                ? GraphicsQualityLevel.Medium
                : GraphicsQualityLevel.High;

        /// <summary>Baja -> Media -> Alta -> Baja.</summary>
        public static GraphicsQualityLevel Next(GraphicsQualityLevel level) => (GraphicsQualityLevel)((Clamp((int)level) + 1) % 3);

        /// <summary>Nombre para el boton.</summary>
        public static string Label(GraphicsQualityLevel level)
        {
            switch (level)
            {
                case GraphicsQualityLevel.Low: return "Baja";
                case GraphicsQualityLevel.Medium: return "Media";
                default: return "Alta";
            }
        }

        /// <summary>Un valor guardado que no es un nivel valido cae al default.</summary>
        public static GraphicsQualityLevel Sanitize(int stored, GraphicsQualityLevel fallback) =>
            stored >= 0 && stored <= 2 ? (GraphicsQualityLevel)stored : fallback;

        private static int Clamp(int i) => Math.Max(0, Math.Min(2, i));

        // ---------------------------------------------------------------- estado guardado

        private static int cached = -1;
        /// <summary>Visor con el que se calculó <see cref="cached"/> (el preset del primer arranque depende de él, quest2_27).</summary>
        private static HeadsetKind cachedHeadset;

        /// <summary>Se dispara al cambiar el nivel o un ajuste (lo aplica <see cref="GraphicsQualityApplier"/>).</summary>
        public static event Action<GraphicsQualityLevel> Changed;

        /// <summary>Calidad equivalente del preset (Ultra = Alta): la usan los presets de siempre y los harness.</summary>
        public static GraphicsQualityLevel Current
        {
            get => GraphicsOptions.LevelOf(CurrentPreset);
            set => CurrentPreset = (int)value;
        }

        /// <summary>
        /// Preset de Ajustes → Rendimiento (rendimiento26): Bajo, Medio, Alto y, en PC, Ultra. Se guarda en la misma clave que la calidad de
        /// antes (0-2 siguen valiendo igual, ver <see cref="GraphicsOptions.SanitizePreset"/>). Elegirlo descarta los ajustes sueltos.
        /// </summary>
        public static int CurrentPreset
        {
            get
            {
                HeadsetKind headset = PlatformDetector.Headset;
                if (cached < 0 || headset != cachedHeadset)
                {
                    // quest2_27: sin preset guardado, un Quest 2 (o 1) arranca en Bajo; lo que el jugador ya eligió no se toca.
                    int firstRun = HeadsetModel.FirstRunPreset(Platform == GraphicsPlatform.Vr, headset, (int)DefaultFor(Application.platform));
                    cached = GraphicsOptions.SanitizePreset(PlayerPrefs.GetInt(PrefKey, -1), Platform, firstRun);
                    cachedHeadset = headset;
                    profileValid = false;
                }
                return GraphicsOptions.ClampPreset(cached, Platform);
            }
            set
            {
                cached = GraphicsOptions.ClampPreset(value, Platform);
                PlayerPrefs.SetInt(PrefKey, cached);
                // El preset pone los valores por defecto: elegirlo descarta los ajustes sueltos.
                for (int i = 0; i < GraphicsOptions.SettingCount; i++)
                {
                    choices[i] = GraphicsOptions.Auto;
                    PlayerPrefs.DeleteKey(ChoiceKeys[i]);
                }
                profileValid = false;
                Changed?.Invoke(Current);
            }
        }

        /// <summary>[Medición, GraphicsBench] Pone un preset y opciones solo en esta corrida: no escribe PlayerPrefs.</summary>
        internal static void ForceForRun(int preset, int[] forced)
        {
            _ = CurrentPreset; // deja anotado el visor: si no, la próxima lectura volvería a lo guardado
            cached = GraphicsOptions.ClampPreset(preset, Platform);
            for (int i = 0; i < choices.Length; i++) choices[i] = i < forced.Length ? forced[i] : GraphicsOptions.Auto;
            profileValid = false;
            Changed?.Invoke(Current);
        }

        /// <summary>Preset siguiente (o anterior) de la plataforma, dando la vuelta.</summary>
        public static int NextPreset(int dir) => GraphicsOptions.Step(CurrentPreset, dir, GraphicsOptions.PresetCount(Platform));

        /// <summary>¿Algún ajuste suelto cambia lo que pone el preset? (la hoja muestra «Personalizado»).</summary>
        public static bool IsCustom
        {
            get
            {
                for (int i = 0; i < GraphicsOptions.SettingCount; i++) Choice((GraphicsSetting)i);
                return GraphicsOptions.IsCustom(Platform, CurrentPreset, choices);
            }
        }

        /// <summary>Texto del botón del preset: su nombre o «Personalizado».</summary>
        public static string PresetText => IsCustom ? "Personalizado" : GraphicsOptions.PresetLabel(CurrentPreset);

        // ---------------------------------------------------------------- ajustes sueltos (Ajustes → Video)

        // El orden es el de GraphicsSetting (los de rendimiento26, del 8 en adelante).
        private static readonly string[] ChoiceKeys =
        {
            "gfxResolution", "gfxShadows", "gfxBloom", "gfxOutline", "gfxParticles", "gfxShadowDistance", "gfxPost", "gfxFoliage",
            "gfxFrameRate", "gfxRefreshRate", "gfxFoveation", "gfxGrass", "gfxAmbient", "gfxRemote", "gfxDebris", "gfxCanvas",
            "gfxMirror", "gfxMsaa", "gfxBackground", "gfxSpaceWarp",
        };
        private const int NotRead = -2;
        private static readonly int[] choices = NewChoices();

        private static int[] NewChoices()
        {
            var c = new int[GraphicsOptions.SettingCount];
            for (int i = 0; i < c.Length; i++) c[i] = NotRead;
            return c;
        }
        private static GraphicsProfile profile;
        private static GraphicsPlatform profilePlatform;
        private static bool profileValid;

        private static GraphicsPlatform? platformOverride;

        /// <summary>Tabla de valores de esta plataforma: visor, navegador o PC.</summary>
        public static GraphicsPlatform Platform =>
            platformOverride ?? (PlatformDetector.IsVR ? GraphicsPlatform.Vr : PlatformDetector.IsWebGL ? GraphicsPlatform.WebGL : GraphicsPlatform.Pc);

        /// <summary>
        /// [Harness] Muestra y aplica la tabla de otra plataforma (capturas de la hoja de Ajustes de WebGL y del visor desde el Editor).
        /// null = la plataforma real. No lo usa el juego.
        /// </summary>
        public static GraphicsPlatform? PlatformOverride
        {
            get => platformOverride;
            set
            {
                platformOverride = value;
                profileValid = false;
                Changed?.Invoke(Current);
            }
        }

        /// <summary>Elección guardada del ajuste (<see cref="GraphicsOptions.Auto"/> = la de la calidad).</summary>
        public static int Choice(GraphicsSetting setting)
        {
            int i = (int)setting;
            if (choices[i] == NotRead) choices[i] = PlayerPrefs.GetInt(ChoiceKeys[i], GraphicsOptions.Auto);
            return choices[i];
        }

        /// <summary>Opción en uso del ajuste (la elegida o la de la calidad).</summary>
        public static int Option(GraphicsSetting setting) => GraphicsOptions.EffectiveAt(setting, Platform, CurrentPreset, Choice(setting));

        /// <summary>Texto del valor en uso, para el botón.</summary>
        public static string OptionLabel(GraphicsSetting setting) => GraphicsOptions.Label(setting, Platform, ShownOption(setting));

        /// <summary>La opción que muestra la hoja: la frecuencia, la más cercana que el visor ofrezca (quest2_27).</summary>
        private static int ShownOption(GraphicsSetting setting)
        {
            int option = Option(setting);
            if (setting == GraphicsSetting.RefreshRate && Platform == GraphicsPlatform.Vr)
                option = GraphicsOptions.NearestSupportedRefreshOption(option, VrRefreshRate.SupportedRates);
            return option;
        }

        /// <summary>Pasa a la opción siguiente (o anterior) del ajuste, la guarda y la aplica.</summary>
        public static void StepOption(GraphicsSetting setting, int dir)
        {
            int i = (int)setting;
            // quest2_27: la frecuencia saltea las que el visor no ofrece (el Quest 2 no siempre tiene 120 Hz; el Quest 1, solo 72).
            choices[i] = setting == GraphicsSetting.RefreshRate && Platform == GraphicsPlatform.Vr
                ? GraphicsOptions.StepRefresh(ShownOption(setting), dir, VrRefreshRate.SupportedRates)
                : GraphicsOptions.Step(Option(setting), dir, GraphicsOptions.Count(setting, Platform));
            PlayerPrefs.SetInt(ChoiceKeys[i], choices[i]);
            profileValid = false;
            Changed?.Invoke(Current);
        }

        /// <summary>Valores de video en uso (calidad + ajustes sueltos), recalculados solo al cambiar algo o la plataforma.</summary>
        public static GraphicsProfile Profile
        {
            get
            {
                GraphicsPlatform platform = Platform;
                if (!profileValid || platform != profilePlatform)
                {
                    for (int i = 0; i < GraphicsOptions.SettingCount; i++) Choice((GraphicsSetting)i);
                    profile = GraphicsOptions.Resolve(platform, CurrentPreset, choices);
                    profilePlatform = platform;
                    profileValid = true;
                }
                return profile;
            }
        }

        /// <summary>Nivel equivalente del ajuste de partículas de los hechizos.</summary>
        public static GraphicsQualityLevel ParticleLevel => Profile.ParticleLevel;

        /// <summary>Nivel del ambiente vivo (rendimiento26: topes de las motas, pétalos y luciérnagas, aparte de los hechizos).</summary>
        public static GraphicsQualityLevel AmbientLevel => Profile.AmbientLevel;

        /// <summary>Escala de maxParticles para el nivel actual (ElementVfx.Apply).</summary>
        public static float ParticleScale => ParticleBudget.Scale;
    }
}

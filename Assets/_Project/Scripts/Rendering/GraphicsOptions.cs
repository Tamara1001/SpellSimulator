using System;

namespace SpellSimulator.Rendering
{
    /// <summary>Plataforma para los valores de video: cada una tiene su tabla (PC, visor, navegador).</summary>
    public enum GraphicsPlatform { Pc = 0, Vr = 1, WebGL = 2 }

    /// <summary>Ajustes de video que se cambian sueltos en Ajustes → Video. La calidad (Baja/Media/Alta) pone sus valores por defecto.</summary>
    public enum GraphicsSetting { Resolution = 0, Shadows = 1, Bloom = 2, Outline = 3, Particles = 4 }

    /// <summary>Valores de video ya resueltos (preset + ajustes sueltos) que aplica <see cref="GraphicsQualityApplier"/>.</summary>
    public readonly struct GraphicsProfile
    {
        /// <summary>Escala de render fija (PC y VR) o 1 si manda el tope de píxeles (WebGL).</summary>
        public readonly float RenderScale;
        /// <summary>Tope de píxeles 3D (ancho × alto); 0 = sin tope.</summary>
        public readonly int PixelCap;
        public readonly int MsaaSamples;
        /// <summary>Distancia de sombras (m); 0 = sin sombras.</summary>
        public readonly float ShadowDistance;
        public readonly int ShadowCascades;
        public readonly bool Hdr, Bloom, PostProcess;
        /// <summary>Contorno de pantalla (0 o 1) y grosor del contorno de tinta de las mallas (0..1).</summary>
        public readonly float OutlineStrength, InkWidth;
        public readonly float ParticleScale;
        public readonly int ParticleMaxAlive;
        /// <summary>Nivel equivalente de las partículas (topes del ambiente: motas, pétalos).</summary>
        public readonly GraphicsQualityLevel ParticleLevel;

        public GraphicsProfile(float renderScale, int pixelCap, int msaa, float shadowDistance, int cascades, bool hdr, bool bloom, bool postProcess,
            float outline, float ink, float particleScale, int particleMaxAlive, GraphicsQualityLevel particleLevel)
        {
            RenderScale = renderScale; PixelCap = pixelCap; MsaaSamples = msaa; ShadowDistance = shadowDistance; ShadowCascades = cascades;
            Hdr = hdr; Bloom = bloom; PostProcess = postProcess; OutlineStrength = outline; InkWidth = ink;
            ParticleScale = particleScale; ParticleMaxAlive = particleMaxAlive; ParticleLevel = particleLevel;
        }
    }

    /// <summary>
    /// Tablas puras de los ajustes de video sueltos (Tamara, tanda webgl-perfil, 2026-12-08): opciones por plataforma, valor por defecto
    /// de cada calidad y resolución del perfil final. Los valores por defecto de PC y del visor son los de siempre; WebGL tiene su
    /// perfil liviano (tope de píxeles 3D, sin HDR ni MSAA en Media, sombras cortas, contorno fino, menos partículas).
    /// Una elección es un índice en la lista de su ajuste; <see cref="Auto"/> (-1) = lo que pone la calidad.
    /// </summary>
    public static class GraphicsOptions
    {
        public const int Auto = -1;
        public const int SettingCount = 5;

        // Resolución: escala de render (PC y VR) o tope de píxeles 3D (WebGL: el navegador dibuja con el devicePixelRatio de la pantalla).
        private static readonly float[] PcScales = { 0.5f, 0.7f, 0.85f, 1f };
        private static readonly float[] VrScales = { 0.7f, 0.85f, 1f, 1.15f };
        private static readonly int[] WebCapWidth = { 1280, 1920, 2560, 0 };
        private static readonly int[] WebCapHeight = { 720, 1080, 1440, 0 };
        private static readonly string[] WebCapLabels = { "720p", "1080p", "1440p", "Nativa" };

        // Sombras: 0 = sin sombras; después cerca, media y lejos (distancia en m y cascadas).
        private static readonly string[] ShadowLabels = { "No", "Cerca", "Media", "Lejos" };
        private static readonly float[] PcShadowDistance = { 0f, 15f, 30f, 60f };
        private static readonly int[] PcShadowCascades = { 1, 1, 2, 4 };
        private static readonly float[] VrShadowDistance = { 0f, 12f, 20f, 30f };
        private static readonly int[] VrShadowCascades = { 1, 1, 1, 1 };
        private static readonly float[] WebShadowDistance = { 0f, 12f, 20f, 30f };
        private static readonly int[] WebShadowCascades = { 1, 1, 1, 2 };

        private static readonly string[] BloomLabels = { "No", "Sí" };

        // Contornos: (pantalla, tinta de las mallas).
        private static readonly string[] OutlineLabels = { "No", "Finos", "Completos" };
        private static readonly float[] OutlineScreen = { 0f, 0f, 1f };
        private static readonly float[] OutlineInk = { 0f, 0.5f, 1f };

        // Partículas: cantidad (multiplicador) y tope de vivas; en el visor los topes son más bajos.
        private static readonly string[] ParticleLabels = { "Pocas", "Normales", "Muchas" };
        private static readonly float[] ParticleScales = { ParticleBudget.LowScale, ParticleBudget.MediumScale, ParticleBudget.HighScale };
        private static readonly int[] ParticleMax = { ParticleBudget.LowMaxAlive, ParticleBudget.MediumMaxAlive, ParticleBudget.HighMaxAlive };
        private static readonly int[] ParticleMaxVr = { ParticleBudget.VrMaxAlive, 3000, 4000 };

        // MSAA y post-proceso no se cambian sueltos: los pone la calidad.
        private static readonly int[] PcMsaa = { 1, 2, 4 };
        private static readonly int[] WebMsaa = { 1, 1, 2 };

        /// <summary>Cuántas opciones tiene el ajuste en esa plataforma.</summary>
        public static int Count(GraphicsSetting setting, GraphicsPlatform platform)
        {
            switch (setting)
            {
                case GraphicsSetting.Resolution: return platform == GraphicsPlatform.WebGL ? WebCapLabels.Length : 4;
                case GraphicsSetting.Shadows: return ShadowLabels.Length;
                case GraphicsSetting.Bloom: return BloomLabels.Length;
                case GraphicsSetting.Outline: return OutlineLabels.Length;
                default: return ParticleLabels.Length;
            }
        }

        /// <summary>Opción que pone la calidad. PC y visor: los valores de siempre; WebGL: el perfil liviano.</summary>
        public static int Default(GraphicsSetting setting, GraphicsPlatform platform, GraphicsQualityLevel level)
        {
            int l = Math.Max(0, Math.Min(2, (int)level));
            switch (setting)
            {
                // PC 70/85/100 %, visor 85/100/115 %, WebGL 720p/1080p/1440p.
                case GraphicsSetting.Resolution: return platform == GraphicsPlatform.WebGL ? l : l + 1;
                case GraphicsSetting.Shadows: return l + 1;
                case GraphicsSetting.Bloom:
                    if (platform == GraphicsPlatform.Pc) return 1;
                    if (platform == GraphicsPlatform.Vr) return 0;
                    return l == 2 ? 1 : 0;
                case GraphicsSetting.Outline:
                    if (platform == GraphicsPlatform.Pc) return l == 0 ? 0 : 2;
                    if (platform == GraphicsPlatform.Vr) return l == 0 ? 0 : 1;
                    return l;
                default:
                    if (platform == GraphicsPlatform.Pc) return l;
                    if (platform == GraphicsPlatform.Vr) return 0;
                    return l == 2 ? 1 : 0;
            }
        }

        /// <summary>Una elección guardada fuera de rango (o <see cref="Auto"/>) cae al valor de la calidad.</summary>
        public static int Effective(GraphicsSetting setting, GraphicsPlatform platform, GraphicsQualityLevel level, int choice) =>
            choice >= 0 && choice < Count(setting, platform) ? choice : Default(setting, platform, level);

        /// <summary>Siguiente opción en la dirección pedida, dando la vuelta.</summary>
        public static int Step(int current, int dir, int count)
        {
            if (count <= 0) return 0;
            int next = (current + (dir < 0 ? -1 : 1)) % count;
            return next < 0 ? next + count : next;
        }

        /// <summary>Texto del botón.</summary>
        public static string Label(GraphicsSetting setting, GraphicsPlatform platform, int option)
        {
            int o = Math.Max(0, Math.Min(Count(setting, platform) - 1, option));
            switch (setting)
            {
                case GraphicsSetting.Resolution:
                    if (platform == GraphicsPlatform.WebGL) return WebCapLabels[o];
                    return Math.Round((platform == GraphicsPlatform.Vr ? VrScales : PcScales)[o] * 100f) + " %";
                case GraphicsSetting.Shadows: return ShadowLabels[o];
                case GraphicsSetting.Bloom: return BloomLabels[o];
                case GraphicsSetting.Outline: return OutlineLabels[o];
                default: return ParticleLabels[o];
            }
        }

        /// <summary>Perfil final: lo que pone la calidad, con cada ajuste suelto reemplazado si el jugador lo eligió.</summary>
        public static GraphicsProfile Resolve(GraphicsPlatform platform, GraphicsQualityLevel level,
            int resolution, int shadows, int bloom, int outline, int particles)
        {
            int l = Math.Max(0, Math.Min(2, (int)level));
            int res = Effective(GraphicsSetting.Resolution, platform, level, resolution);
            int sh = Effective(GraphicsSetting.Shadows, platform, level, shadows);
            bool bl = Effective(GraphicsSetting.Bloom, platform, level, bloom) == 1;
            int ol = Effective(GraphicsSetting.Outline, platform, level, outline);
            int pa = Effective(GraphicsSetting.Particles, platform, level, particles);

            float scale; int cap = 0, msaa;
            float shadowDistance; int cascades;
            bool presetPost;
            switch (platform)
            {
                case GraphicsPlatform.Vr:
                    scale = VrScales[res]; msaa = 4;
                    shadowDistance = VrShadowDistance[sh]; cascades = VrShadowCascades[sh];
                    presetPost = false;
                    break;
                case GraphicsPlatform.WebGL:
                    scale = 1f; cap = WebCapWidth[res] * WebCapHeight[res]; msaa = WebMsaa[l];
                    shadowDistance = WebShadowDistance[sh]; cascades = WebShadowCascades[sh];
                    presetPost = l > 0;
                    break;
                default:
                    scale = PcScales[res]; msaa = PcMsaa[l];
                    shadowDistance = PcShadowDistance[sh]; cascades = PcShadowCascades[sh];
                    presetPost = true;
                    break;
            }
            int maxAlive = platform == GraphicsPlatform.Vr ? ParticleMaxVr[pa] : ParticleMax[pa];
            // Con el brillo prendido hace falta el post-proceso aunque la calidad lo apague (visor, WebGL en Baja).
            return new GraphicsProfile(scale, cap, msaa, shadowDistance, cascades, bl, bl, presetPost || bl,
                OutlineScreen[ol], OutlineInk[ol], ParticleScales[pa], maxAlive, (GraphicsQualityLevel)pa);
        }

        /// <summary>
        /// Escala de render para no pasar el tope de píxeles 3D en una pantalla de <paramref name="width"/> × <paramref name="height"/>
        /// (en WebGL, píxeles reales del lienzo: tamaño CSS × devicePixelRatio). Sin tope, o si la pantalla ya entra, la escala base.
        /// </summary>
        public static float CappedScale(float baseScale, int pixelCap, int width, int height)
        {
            long pixels = (long)width * height;
            if (pixelCap <= 0 || pixels <= 0 || pixels <= pixelCap) return baseScale;
            float capScale = (float)Math.Sqrt((double)pixelCap / pixels);
            return Math.Max(0.25f, Math.Min(baseScale, capScale));
        }
    }
}

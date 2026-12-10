using System;

namespace SpellSimulator.Rendering
{
    /// <summary>Plataforma para los valores de video: cada una tiene su tabla (PC, visor, navegador).</summary>
    public enum GraphicsPlatform { Pc = 0, Vr = 1, WebGL = 2 }

    /// <summary>
    /// Ajustes de video que se cambian sueltos en Ajustes → Video. La calidad (Baja/Media/Alta) pone sus valores por defecto.
    /// El número es el índice de su clave guardada: los nuevos van al final.
    /// </summary>
    public enum GraphicsSetting
    {
        Resolution = 0, Shadows = 1, Bloom = 2, Outline = 3, Particles = 4,
        ShadowDistance = 5, PostProcess = 6, Foliage = 7,
    }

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
        /// <summary>Calidad del post-proceso: 0 apagado, 1 bajo, 2 medio, 3 alto (ver <see cref="PostProcessPolicy"/>).</summary>
        public readonly int PostQuality;
        /// <summary>Hasta dónde se dibujan el pasto, los arbustos y las flores (m); 0 = todo.</summary>
        public readonly float FoliageDistance;

        public GraphicsProfile(float renderScale, int pixelCap, int msaa, float shadowDistance, int cascades, bool hdr, bool bloom, bool postProcess,
            float outline, float ink, float particleScale, int particleMaxAlive, GraphicsQualityLevel particleLevel)
            : this(renderScale, pixelCap, msaa, shadowDistance, cascades, hdr, bloom, postProcess, outline, ink, particleScale, particleMaxAlive,
                particleLevel, postProcess ? GraphicsOptions.PostHigh : 0, 0f) { }

        public GraphicsProfile(float renderScale, int pixelCap, int msaa, float shadowDistance, int cascades, bool hdr, bool bloom, bool postProcess,
            float outline, float ink, float particleScale, int particleMaxAlive, GraphicsQualityLevel particleLevel, int postQuality, float foliageDistance)
        {
            RenderScale = renderScale; PixelCap = pixelCap; MsaaSamples = msaa; ShadowDistance = shadowDistance; ShadowCascades = cascades;
            Hdr = hdr; Bloom = bloom; PostProcess = postProcess; OutlineStrength = outline; InkWidth = ink;
            ParticleScale = particleScale; ParticleMaxAlive = particleMaxAlive; ParticleLevel = particleLevel;
            PostQuality = postQuality; FoliageDistance = foliageDistance;
        }
    }

    /// <summary>
    /// Tablas puras de los ajustes de video sueltos (Tamara, tanda webgl-perfil, 2026-12-08; reparto de la prueba del 8/12, punto 2 de la
    /// PC1): opciones por plataforma, valor por defecto de cada calidad y resolución del perfil final. Los valores por defecto de PC y del
    /// visor son los de siempre; WebGL tiene su perfil liviano (tope de píxeles 3D, sin HDR ni MSAA en Media, sombras cortas, contorno fino,
    /// menos partículas). «Sombras» es la calidad (cascadas) y «Distancia de sombras» el alcance; con los dos en su valor por defecto dan lo
    /// mismo que el ajuste único de antes. Una elección es un índice en la lista de su ajuste; <see cref="Auto"/> (-1) = lo que pone la calidad.
    /// </summary>
    public static class GraphicsOptions
    {
        public const int Auto = -1;
        public const int SettingCount = 8;
        public const int PostOff = 0, PostLow = 1, PostMedium = 2, PostHigh = 3;

        // Resolución: escala de render (PC y VR) o tope de píxeles 3D (WebGL: el navegador dibuja con el devicePixelRatio de la pantalla).
        private static readonly float[] PcScales = { 0.5f, 0.7f, 0.85f, 1f };
        private static readonly float[] VrScales = { 0.7f, 0.85f, 1f, 1.15f };
        private static readonly int[] WebCapWidth = { 1280, 1920, 2560, 0 };
        private static readonly int[] WebCapHeight = { 720, 1080, 1440, 0 };
        private static readonly string[] WebCapLabels = { "720p", "1080p", "1440p", "Nativa" };

        // Sombras (calidad): 0 = sin sombras; después baja, media y alta (cascadas). En el visor, una sola cascada: solo No / Sí.
        private static readonly string[] ShadowLabels = { "No", "Baja", "Media", "Alta" };
        private static readonly string[] VrShadowLabels = { "No", "Sí" };
        private static readonly int[] PcShadowCascades = { 1, 1, 2, 4 };
        private static readonly int[] WebShadowCascades = { 1, 1, 1, 2 };
        private const int VrShadowCascades = 1;

        // Distancia de sombras (m). Las tres primeras son las de Baja / Media / Alta de siempre; la cuarta, más lejos.
        private static readonly float[] PcShadowDistance = { 15f, 30f, 60f, 100f };
        private static readonly float[] VrShadowDistance = { 12f, 20f, 30f, 40f };
        private static readonly float[] WebShadowDistance = { 12f, 20f, 30f, 45f };

        private static readonly string[] BloomLabels = { "No", "Sí" };

        // Post-proceso: qué efectos del perfil de la escena quedan (los valores los pone el perfil, no esta tabla).
        private static readonly string[] PostLabels = { "No", "Bajo", "Medio", "Alto" };

        // Contornos: (pantalla, tinta de las mallas).
        private static readonly string[] OutlineLabels = { "No", "Finos", "Completos" };
        private static readonly float[] OutlineScreen = { 0f, 0f, 1f };
        private static readonly float[] OutlineInk = { 0f, 0.5f, 1f };

        // Partículas: cantidad (multiplicador) y tope de vivas; en el visor los topes son más bajos.
        private static readonly string[] ParticleLabels = { "Pocas", "Normales", "Muchas" };
        private static readonly float[] ParticleScales = { ParticleBudget.LowScale, ParticleBudget.MediumScale, ParticleBudget.HighScale };
        private static readonly int[] ParticleMax = { ParticleBudget.LowMaxAlive, ParticleBudget.MediumMaxAlive, ParticleBudget.HighMaxAlive };
        private static readonly int[] ParticleMaxVr = { ParticleBudget.VrMaxAlive, 3000, 4000 };

        // Follaje y pasto: hasta dónde se dibujan (m); 0 = todo el mapa (±60 m, como siempre en Alta).
        private static readonly string[] FoliageLabels = { "Cerca", "Media", "Lejos", "Todo" };
        private static readonly float[] FoliageDistances = { 30f, 50f, 80f, 0f };

        // MSAA no se cambia suelto: lo pone la calidad.
        private static readonly int[] PcMsaa = { 1, 2, 4 };
        private static readonly int[] WebMsaa = { 1, 1, 2 };

        /// <summary>Cuántas opciones tiene el ajuste en esa plataforma.</summary>
        public static int Count(GraphicsSetting setting, GraphicsPlatform platform)
        {
            switch (setting)
            {
                case GraphicsSetting.Resolution: return platform == GraphicsPlatform.WebGL ? WebCapLabels.Length : 4;
                case GraphicsSetting.Shadows: return platform == GraphicsPlatform.Vr ? VrShadowLabels.Length : ShadowLabels.Length;
                case GraphicsSetting.ShadowDistance: return PcShadowDistance.Length;
                case GraphicsSetting.Bloom: return BloomLabels.Length;
                case GraphicsSetting.PostProcess: return PostLabels.Length;
                case GraphicsSetting.Outline: return OutlineLabels.Length;
                case GraphicsSetting.Foliage: return FoliageLabels.Length;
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
                case GraphicsSetting.Shadows: return platform == GraphicsPlatform.Vr ? 1 : l + 1;
                case GraphicsSetting.ShadowDistance: return l;
                // post-vr19: el visor lleva brillo (y con él HDR) en los tres niveles, como PC.
                case GraphicsSetting.Bloom:
                    if (platform == GraphicsPlatform.Pc || platform == GraphicsPlatform.Vr) return 1;
                    return l == 2 ? 1 : 0;
                // PC y visor: bajo / medio / alto (post-vr19: en el visor el nivel también decide AO y pases, ver VrPostPolicy);
                // WebGL: apagado en Baja.
                // rendimiento25: en el visor, Media queda en Bajo (sin oclusion ambiental, 1,5-4 ms en Quest; ver VrPostPolicy); la AO va en Alta.
                case GraphicsSetting.PostProcess:
                    if (platform == GraphicsPlatform.Pc) return l + 1;
                    if (platform == GraphicsPlatform.Vr) return l == 2 ? PostHigh : PostLow;
                    return l;
                case GraphicsSetting.Outline:
                    if (platform == GraphicsPlatform.Pc) return l == 0 ? 0 : 2;
                    if (platform == GraphicsPlatform.Vr) return l == 0 ? 0 : 1;
                    return l;
                // PC: Alta dibuja todo, como siempre; Media hasta 80 m y Baja hasta 50 m. rendimiento25: visor y navegador, un escalon
                // mas cerca (30 / 50 / 80 m): el pasto y las matas son muchos dibujos transparentes y es lo que mas pesa en Quest y WebGL.
                case GraphicsSetting.Foliage: return platform == GraphicsPlatform.Pc ? l + 1 : l;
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
                case GraphicsSetting.Shadows: return (platform == GraphicsPlatform.Vr ? VrShadowLabels : ShadowLabels)[o];
                case GraphicsSetting.ShadowDistance: return Math.Round(ShadowDistances(platform)[o]) + " m";
                case GraphicsSetting.Bloom: return BloomLabels[o];
                case GraphicsSetting.PostProcess: return PostLabels[o];
                case GraphicsSetting.Outline: return OutlineLabels[o];
                case GraphicsSetting.Foliage: return FoliageLabels[o];
                default: return ParticleLabels[o];
            }
        }

        /// <summary>Nombre de la fila en la hoja de Ajustes (en el visor, la resolución es la escala de render del Quest).</summary>
        public static string RowName(GraphicsSetting setting, GraphicsPlatform platform)
        {
            switch (setting)
            {
                case GraphicsSetting.Resolution: return platform == GraphicsPlatform.Vr ? "Escala de render" : "Resolución 3D";
                case GraphicsSetting.Shadows: return "Sombras";
                case GraphicsSetting.ShadowDistance: return "Distancia de sombras";
                case GraphicsSetting.Bloom: return "Brillo (bloom)";
                case GraphicsSetting.PostProcess: return "Post-proceso";
                case GraphicsSetting.Outline: return "Contornos";
                case GraphicsSetting.Foliage: return "Follaje y pasto";
                default: return "Partículas";
            }
        }

        /// <summary>Nombre de la plataforma cuyos valores se están editando (nota de la hoja de Ajustes).</summary>
        public static string PlatformName(GraphicsPlatform platform) =>
            platform == GraphicsPlatform.Vr ? "el visor" : platform == GraphicsPlatform.WebGL ? "el navegador" : "la PC";

        private static float[] ShadowDistances(GraphicsPlatform platform) =>
            platform == GraphicsPlatform.Vr ? VrShadowDistance : platform == GraphicsPlatform.WebGL ? WebShadowDistance : PcShadowDistance;

        /// <summary>Perfil final con los cinco ajustes de antes; los nuevos (distancia de sombras, post-proceso, follaje) en automático.</summary>
        public static GraphicsProfile Resolve(GraphicsPlatform platform, GraphicsQualityLevel level,
            int resolution, int shadows, int bloom, int outline, int particles) =>
            Resolve(platform, level, resolution, shadows, bloom, outline, particles, Auto, Auto, Auto);

        /// <summary>Perfil final: lo que pone la calidad, con cada ajuste suelto reemplazado si el jugador lo eligió.</summary>
        public static GraphicsProfile Resolve(GraphicsPlatform platform, GraphicsQualityLevel level,
            int resolution, int shadows, int bloom, int outline, int particles, int shadowDistance, int postProcess, int foliage)
        {
            int l = Math.Max(0, Math.Min(2, (int)level));
            int res = Effective(GraphicsSetting.Resolution, platform, level, resolution);
            int sh = Effective(GraphicsSetting.Shadows, platform, level, shadows);
            int sd = Effective(GraphicsSetting.ShadowDistance, platform, level, shadowDistance);
            bool bl = Effective(GraphicsSetting.Bloom, platform, level, bloom) == 1;
            int ol = Effective(GraphicsSetting.Outline, platform, level, outline);
            int pa = Effective(GraphicsSetting.Particles, platform, level, particles);
            int pp = Effective(GraphicsSetting.PostProcess, platform, level, postProcess);
            int fo = Effective(GraphicsSetting.Foliage, platform, level, foliage);

            float scale; int cap = 0, msaa, cascades;
            switch (platform)
            {
                case GraphicsPlatform.Vr:
                    scale = VrScales[res]; msaa = 4;
                    cascades = VrShadowCascades;
                    break;
                case GraphicsPlatform.WebGL:
                    scale = 1f; cap = WebCapWidth[res] * WebCapHeight[res]; msaa = WebMsaa[l];
                    cascades = WebShadowCascades[sh];
                    break;
                default:
                    scale = PcScales[res]; msaa = PcMsaa[l];
                    cascades = PcShadowCascades[sh];
                    break;
            }
            float distance = sh == 0 ? 0f : ShadowDistances(platform)[sd];
            int maxAlive = platform == GraphicsPlatform.Vr ? ParticleMaxVr[pa] : ParticleMax[pa];
            // Con el brillo prendido hace falta el post-proceso aunque el ajuste lo apague (visor, WebGL en Baja): queda en Bajo.
            int post = bl && pp == PostOff ? PostLow : pp;
            return new GraphicsProfile(scale, cap, msaa, distance, cascades, bl, bl, post > PostOff,
                OutlineScreen[ol], OutlineInk[ol], ParticleScales[pa], maxAlive, (GraphicsQualityLevel)pa, post, FoliageDistances[fo]);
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

        /// <summary>
        /// ¿Se oculta una mata de follaje a <paramref name="sqrDistance"/> (distancia al cuadrado desde la cámara a su caja)? Con
        /// <paramref name="maxDistance"/> 0 se dibuja todo.
        /// </summary>
        public static bool FoliageHidden(float sqrDistance, float maxDistance) =>
            maxDistance > 0f && sqrDistance > maxDistance * maxDistance;
    }
}

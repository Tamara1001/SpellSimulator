using System;
using System.Collections.Generic;

namespace SpellSimulator.Rendering
{
    /// <summary>Plataforma para los valores de video: cada una tiene su tabla (PC, visor, navegador).</summary>
    public enum GraphicsPlatform { Pc = 0, Vr = 1, WebGL = 2 }

    /// <summary>
    /// Ajustes de rendimiento que se cambian sueltos en Ajustes → Rendimiento. El preset (Bajo/Medio/Alto/Ultra) pone sus valores por
    /// defecto. El número es el índice de su clave guardada: los nuevos van al final (rendimiento26 agregó del 8 en adelante).
    /// </summary>
    public enum GraphicsSetting
    {
        Resolution = 0, Shadows = 1, Bloom = 2, Outline = 3, Particles = 4,
        ShadowDistance = 5, PostProcess = 6, Foliage = 7,
        FrameRate = 8, RefreshRate = 9, Foveation = 10, GrassDensity = 11, AmbientLife = 12, RemotePlayers = 13, Debris = 14,
        CanvasResolution = 15, Mirror = 16, Msaa = 17, Background = 18,
        // spacewarp (KI-253): Application SpaceWarp del visor.
        SpaceWarp = 19,
    }

    /// <summary>Grupos de la hoja de Rendimiento (en el visor, una página por grupo).</summary>
    public enum GraphicsGroup { Image = 0, World = 1, Effects = 2, People = 3, Advanced = 4 }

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
        /// <summary>Nivel equivalente de las partículas de los hechizos.</summary>
        public readonly GraphicsQualityLevel ParticleLevel;
        /// <summary>Calidad del post-proceso: 0 apagado, 1 bajo, 2 medio, 3 alto (ver <see cref="PostProcessPolicy"/>).</summary>
        public readonly int PostQuality;
        /// <summary>Hasta dónde se dibujan el pasto, los arbustos y las flores (m); 0 = todo.</summary>
        public readonly float FoliageDistance;

        // rendimiento26: ajustes nuevos.
        /// <summary>Tope de cuadros por segundo (PC y navegador); 0 = sin tope (o el de la pantalla).</summary>
        public readonly int FrameRate;
        /// <summary>Frecuencia pedida al visor (Hz); 0 = no se toca.</summary>
        public readonly float RefreshRate;
        /// <summary>Foveated rendering del visor (0 = apagado, 1 = máximo); fuera del visor no se usa.</summary>
        public readonly float Foveation;
        /// <summary>Parte de los arbustos y manchones de flores que se dibuja (0,5 = la mitad, 1 = todo).</summary>
        public readonly float GrassDensity;
        /// <summary>Nivel del ambiente vivo (motas, pétalos, luciérnagas), aparte de las partículas de los hechizos.</summary>
        public readonly GraphicsQualityLevel AmbientLevel;
        /// <summary>Multiplicador de las distancias del LOD de los jugadores remotos (menor = se simplifican antes).</summary>
        public readonly float RemoteLodScale;
        /// <summary>Tope de escombros a la vez en todo el mundo.</summary>
        public readonly int DebrisCapacity;
        /// <summary>Resolución de los lienzos nuevos (1 = la de siempre, 0,5 = la mitad).</summary>
        public readonly float CanvasResolutionScale;
        /// <summary>Alcance del reflejo del espejo (1 = el de siempre, 0,5 = la mitad de cerca, 0 = espejo apagado: queda pintado).</summary>
        public readonly float MirrorRange;
        /// <summary>¿Bajar los cuadros cuando la ventana o la pestaña no tiene el foco? (la red sigue).</summary>
        public readonly bool BackgroundSaving;
        /// <summary>spacewarp (KI-253): Application SpaceWarp en el visor (dibuja a la mitad de la frecuencia; el runtime inventa el otro cuadro).</summary>
        public readonly bool SpaceWarp;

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
            // Lo de antes de rendimiento26: sin topes nuevos.
            FrameRate = 0; RefreshRate = 0f; Foveation = 0f; GrassDensity = 1f; AmbientLevel = particleLevel; RemoteLodScale = 1f;
            DebrisCapacity = GraphicsOptions.DebrisCapacityMax; CanvasResolutionScale = 1f; MirrorRange = 1f; BackgroundSaving = false;
            SpaceWarp = false;
        }

        /// <summary>El perfil <paramref name="b"/> con los ajustes nuevos de rendimiento26.</summary>
        public GraphicsProfile(GraphicsProfile b, int frameRate, float refreshRate, float foveation, float grassDensity, GraphicsQualityLevel ambientLevel,
            float remoteLodScale, int debrisCapacity, float canvasResolutionScale, float mirrorRange, bool backgroundSaving)
        {
            this = b;
            FrameRate = frameRate; RefreshRate = refreshRate; Foveation = foveation; GrassDensity = grassDensity; AmbientLevel = ambientLevel;
            RemoteLodScale = remoteLodScale; DebrisCapacity = debrisCapacity; CanvasResolutionScale = canvasResolutionScale;
            MirrorRange = mirrorRange; BackgroundSaving = backgroundSaving;
        }

        /// <summary>spacewarp: el perfil <paramref name="b"/> con Application SpaceWarp.</summary>
        public GraphicsProfile(GraphicsProfile b, bool spaceWarp)
        {
            this = b;
            SpaceWarp = spaceWarp;
        }
    }

    /// <summary>
    /// Tablas puras de los ajustes de rendimiento (Tamara, tanda webgl-perfil, 2026-12-08; rediseño rendimiento26, aprobado el 2026-12-09):
    /// opciones por plataforma, valor por defecto de cada preset y resolución del perfil final. Presets: Bajo, Medio, Alto y, solo en PC,
    /// Ultra (<see cref="PresetCount"/>); Bajo/Medio/Alto equivalen a la calidad Baja/Media/Alta de siempre (<see cref="GraphicsQualityLevel"/>).
    /// «Sombras» es la calidad (cascadas) y «Distancia de sombras» el alcance. Una elección es un índice en la lista de su ajuste;
    /// <see cref="Auto"/> (-1) = lo que pone el preset. Los ajustes que la plataforma no usa tienen una sola opción y no se muestran
    /// (<see cref="Visible"/>).
    /// </summary>
    public static class GraphicsOptions
    {
        public const int Auto = -1;
        public const int SettingCount = 20;
        public const int PostOff = 0, PostLow = 1, PostMedium = 2, PostHigh = 3;
        public const int PresetLow = 0, PresetMedium = 1, PresetHigh = 2, PresetUltra = 3;

        // Resolución: escala de render (PC y VR) o tope de píxeles 3D (WebGL: el navegador dibuja con el devicePixelRatio de la pantalla).
        private static readonly float[] PcScales = { 0.5f, 0.7f, 0.85f, 1f };
        private static readonly float[] VrScales = { 0.7f, 0.85f, 0.9f, 1f, 1.15f };   // 2026-12-17 (Tamara, KI-253): 90 % para Media
        private static readonly int[] WebCapWidth = { 1280, 1920, 2560, 0 };
        private static readonly int[] WebCapHeight = { 720, 1080, 1440, 0 };
        private static readonly string[] WebCapLabels = { "720p", "1080p", "1440p", "Nativa" };

        // Sombras (calidad): 0 = sin sombras; después baja, media y alta (cascadas). En el visor, una sola cascada: solo No / Sí.
        private static readonly string[] ShadowLabels = { "No", "Baja", "Media", "Alta" };
        private static readonly string[] VrShadowLabels = { "No", "Sí" };
        private static readonly int[] PcShadowCascades = { 1, 1, 2, 4 };
        private static readonly int[] WebShadowCascades = { 1, 1, 1, 2 };
        private const int VrShadowCascades = 1;

        // Distancia de sombras (m). Las tres primeras son las de Baja / Media / Alta de siempre; la cuarta, más lejos (en PC, la de Ultra:
        // 80 m con 4 cascadas, sugerencia de luz26; antes era 100 m).
        private static readonly float[] PcShadowDistance = { 15f, 30f, 60f, 80f };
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

        // MSAA (rendimiento26: fila propia; antes lo ponía la calidad). En el visor es fijo: 4x es barato en la GPU por mosaicos.
        private static readonly int[] PcMsaa = { 1, 2, 4, 8 };
        private static readonly string[] PcMsaaLabels = { "No", "2x", "4x", "8x" };
        private static readonly int[] WebMsaa = { 1, 2 };
        private static readonly string[] WebMsaaLabels = { "No", "2x" };
        // red31 (KI-253): en el Quest 3 el MSAA 4x cuesta ~15 cuadros con este shader: Baja 1x, Media 2x, Alta 4x (medido en el visor).
        private static readonly int[] VrMsaaByPreset = { 1, 2, 4 };

        // Tope de cuadros (W1): en PC y en el navegador. 0 = sin tope / el de la pantalla.
        private static readonly int[] PcFrameRates = { 30, 60, 90, 120, 0 };
        private static readonly string[] PcFrameRateLabels = { "30", "60", "90", "120", "Sin límite" };
        private static readonly int[] WebFrameRates = { 30, 60, 0 };
        private static readonly string[] WebFrameRateLabels = { "30", "60", "Pantalla" };

        // Frecuencia del visor (V4), Hz.
        private static readonly float[] VrRefreshRates = { 72f, 80f, 90f, 120f };
        private static readonly string[] VrRefreshLabels = { "72 Hz", "80 Hz", "90 Hz", "120 Hz" };

        // Foveated del visor (V3): antes, fijo en 0,7.
        private static readonly float[] Foveations = { 0f, 0.33f, 0.66f, 1f };
        private static readonly string[] LevelLabels4 = { "No", "Bajo", "Medio", "Alto" };

        // Densidad de matas y flores (W4 / V7): los trozos de pasto no se ralean (mallas de 20 m), los arbustos y flores sí.
        private static readonly float[] GrassDensities = { 0.5f, 0.75f, 1f };
        private static readonly string[] GrassLabels = { "50 %", "75 %", "100 %" };

        // Ambiente vivo (W8 / V12): nivel propio de las motas, pétalos y luciérnagas.
        private static readonly string[] AmbientLabels = { "Poco", "Normal", "Mucho" };

        // Jugadores lejanos (V8): multiplicador de las distancias de RemoteLodMath.
        private static readonly float[] RemoteLodScales = { 0.66f, 1f, 1.5f };
        private static readonly string[] RemoteLabels = { "Simples", "Normal", "Detallados" };

        // Escombros a la vez (W11 / V10): tope global; antes, 80 en el visor y 160 en PC.
        private static readonly int[] DebrisCapacities = { 40, 80, 160 };
        public const int DebrisCapacityMax = 160;

        // Resolución de los lienzos nuevos: la de siempre o la mitad.
        private static readonly float[] CanvasScales = { 0.5f, 1f };
        private static readonly string[] CanvasLabels = { "Media", "Alta" };

        // Espejo (W10 / V11): alcance del reflejo. No es «cada 2 cuadros»: los clones del reflejo comparten los huesos del cuerpo (se pielan
        // igual cada cuadro) y el pelo se dibuja con RenderMesh en cada cuadro; saltear cuadros haría parpadear el pelo sin ahorrar el pielado.
        // Lo que ahorra de verdad es prenderlo menos: más cerca, o nunca (la luna queda pintada).
        private static readonly float[] MirrorRanges = { 0f, 0.5f, 1f };
        private static readonly string[] MirrorLabels = { "Apagado", "Cerca", "Normal" };

        // Segundo plano (W12): sin foco, la ventana baja a pocos cuadros (la red sigue andando).
        private static readonly string[] BackgroundLabels = { "Sigue igual", "Ahorra" };
        /// <summary>Cuadros por segundo con «Ahorra» y la ventana o la pestaña sin foco.</summary>
        public const int BackgroundFrameRate = 10;

        // SpaceWarp (spacewarp, KI-253): solo en el visor. Prendido en Bajo y Medio (no llegan a 72 sin él), apagado en Alto (a confirmar con
        // la medición de la PC1). Si el visor no lo soporta, la fila no se muestra (AppSpaceWarp.Available) y no hace nada.
        private static readonly string[] SpaceWarpLabels = { "No", "Sí" };

        // ---------------------------------------------------------------- presets

        /// <summary>Presets de la plataforma: Bajo, Medio, Alto y, en PC, Ultra.</summary>
        public static int PresetCount(GraphicsPlatform platform) => platform == GraphicsPlatform.Pc ? 4 : 3;

        /// <summary>El preset dentro de los de la plataforma.</summary>
        public static int ClampPreset(int preset, GraphicsPlatform platform) => Math.Max(0, Math.Min(PresetCount(platform) - 1, preset));

        /// <summary>Calidad equivalente del preset (Ultra = Alta).</summary>
        public static GraphicsQualityLevel LevelOf(int preset) => (GraphicsQualityLevel)Math.Max(0, Math.Min(2, preset));

        private static readonly string[] PresetLabels = { "Bajo", "Medio", "Alto", "Ultra" };

        /// <summary>Nombre del preset para el botón.</summary>
        public static string PresetLabel(int preset) => PresetLabels[Math.Max(0, Math.Min(3, preset))];

        /// <summary>
        /// Migración: el preset guardado (clave <c>gfxQuality</c>; antes 0-2 = Baja/Media/Alta, que siguen valiendo igual). Ultra en una
        /// plataforma sin Ultra queda en Alto; lo que no es un preset cae al <paramref name="fallback"/>.
        /// </summary>
        public static int SanitizePreset(int stored, GraphicsPlatform platform, int fallback)
        {
            if (stored >= 0 && stored < PresetCount(platform)) return stored;
            if (stored == PresetUltra) return PresetHigh;
            return ClampPreset(fallback, platform);
        }

        // ---------------------------------------------------------------- opciones

        /// <summary>¿La plataforma usa este ajuste? (si no, tiene una sola opción y la hoja no lo muestra).</summary>
        public static bool Visible(GraphicsSetting setting, GraphicsPlatform platform)
        {
            switch (setting)
            {
                case GraphicsSetting.RefreshRate:
                case GraphicsSetting.Foveation:
                case GraphicsSetting.SpaceWarp: return platform == GraphicsPlatform.Vr;
                case GraphicsSetting.FrameRate:
                case GraphicsSetting.Msaa:
                case GraphicsSetting.Background: return platform != GraphicsPlatform.Vr;
                default: return true;
            }
        }

        /// <summary>Cuántas opciones tiene el ajuste en esa plataforma (1 si no lo usa).</summary>
        public static int Count(GraphicsSetting setting, GraphicsPlatform platform)
        {
            if (!Visible(setting, platform)) return 1;
            switch (setting)
            {
                case GraphicsSetting.Resolution: return platform == GraphicsPlatform.WebGL ? WebCapLabels.Length : platform == GraphicsPlatform.Vr ? VrScales.Length : 4;
                case GraphicsSetting.Shadows: return platform == GraphicsPlatform.Vr ? VrShadowLabels.Length : ShadowLabels.Length;
                case GraphicsSetting.ShadowDistance: return PcShadowDistance.Length;
                case GraphicsSetting.Bloom: return BloomLabels.Length;
                case GraphicsSetting.PostProcess: return PostLabels.Length;
                case GraphicsSetting.Outline: return OutlineLabels.Length;
                case GraphicsSetting.Foliage: return FoliageLabels.Length;
                case GraphicsSetting.FrameRate: return platform == GraphicsPlatform.WebGL ? WebFrameRates.Length : PcFrameRates.Length;
                case GraphicsSetting.RefreshRate: return VrRefreshRates.Length;
                case GraphicsSetting.Foveation: return Foveations.Length;
                case GraphicsSetting.GrassDensity: return GrassDensities.Length;
                case GraphicsSetting.AmbientLife: return AmbientLabels.Length;
                case GraphicsSetting.RemotePlayers: return RemoteLodScales.Length;
                case GraphicsSetting.Debris: return DebrisCapacities.Length;
                case GraphicsSetting.CanvasResolution: return CanvasScales.Length;
                case GraphicsSetting.Mirror: return MirrorRanges.Length;
                case GraphicsSetting.Msaa: return platform == GraphicsPlatform.WebGL ? WebMsaa.Length : PcMsaa.Length;
                case GraphicsSetting.Background: return BackgroundLabels.Length;
                case GraphicsSetting.SpaceWarp: return SpaceWarpLabels.Length;
                default: return ParticleLabels.Length;
            }
        }

        /// <summary>Opción que pone la calidad (Baja/Media/Alta = preset Bajo/Medio/Alto).</summary>
        public static int Default(GraphicsSetting setting, GraphicsPlatform platform, GraphicsQualityLevel level) =>
            DefaultAt(setting, platform, (int)level);

        /// <summary>
        /// Opción que pone el preset (tabla 2.5 de rendimiento25). Bajo/Medio/Alto: los valores de siempre de PC y del visor y el perfil
        /// liviano de WebGL; Ultra (solo PC): Alto con sombras a 80 m y MSAA 8x.
        /// </summary>
        public static int DefaultAt(GraphicsSetting setting, GraphicsPlatform platform, int preset)
        {
            if (!Visible(setting, platform)) return 0;
            int p = ClampPreset(preset, platform);
            int l = Math.Min(2, p);
            bool pc = platform == GraphicsPlatform.Pc, vr = platform == GraphicsPlatform.Vr;
            switch (setting)
            {
                // PC 70/85/100 %, visor 85/90/115 % (2026-12-17, Tamara: Media al 90 % por KI-253), WebGL 720p/1080p/1440p.
                case GraphicsSetting.Resolution:
                    if (vr) return l == 0 ? 1 : l == 1 ? 2 : 4;
                    return platform == GraphicsPlatform.WebGL ? l : l + 1;
                case GraphicsSetting.Shadows: return vr ? 1 : l + 1;
                case GraphicsSetting.ShadowDistance: return p == PresetUltra ? 3 : l;
                // post-vr19: el visor lleva brillo (y con él HDR) como PC; 2026-12-17 (Tamara, KI-253): en Baja no (~5 cuadros; los brillos
                // quedan con el camino LDR de StylizedLit) y sin post-proceso, así URP dibuja directo a la imagen del visor.
                case GraphicsSetting.Bloom:
                    if (vr) return l == 0 ? 0 : 1;
                    if (pc) return 1;
                    return l == 2 ? 1 : 0;
                // PC: bajo / medio / alto; visor (rendimiento25): Bajo en Baja y Media (sin oclusión ambiental), Alto en Alta;
                // WebGL: apagado en Baja.
                case GraphicsSetting.PostProcess:
                    if (pc) return l + 1;
                    if (vr) return l == 2 ? PostHigh : l == 1 ? PostLow : PostOff;   // Baja sin post (2026-12-17, KI-253)
                    return l;
                case GraphicsSetting.Outline:
                    if (pc) return l == 0 ? 0 : 2;
                    if (vr) return l == 0 ? 0 : 1;
                    return l;
                // PC: Alta dibuja todo; Media hasta 80 m y Baja hasta 50 m. Visor y navegador (rendimiento25): 30 / 50 / 80 m.
                case GraphicsSetting.Foliage: return pc ? l + 1 : l;
                // PC sin tope; navegador 30 / 60 / la pantalla (en notebooks, 30 baja el calor y deja los cuadros parejos).
                case GraphicsSetting.FrameRate: return pc ? PcFrameRates.Length - 1 : l;
                // Visor: 72 / 72 / 90 Hz.
                case GraphicsSetting.RefreshRate: return l == 2 ? 2 : 0;
                // Visor: Alto / Alto / Medio (antes, fijo en 0,7 ≈ Medio).
                case GraphicsSetting.Foveation: return l == 2 ? 2 : 3;
                case GraphicsSetting.GrassDensity: return l;
                // Antes seguía a «Partículas»: PC Poco/Normal/Mucho; navegador Poco/Poco/Normal; visor Poco (ahora Normal en Alta).
                case GraphicsSetting.AmbientLife: return pc ? l : (l == 2 ? 1 : 0);
                case GraphicsSetting.RemotePlayers:
                    if (pc) return l == 2 ? 2 : 1;
                    return l == 0 ? 0 : 1;
                // PC 80 / 160 / 160; navegador 40 / 80 / 160; visor 40 / 80 / 80.
                case GraphicsSetting.Debris:
                    if (pc) return l == 0 ? 1 : 2;
                    if (vr) return l == 0 ? 0 : 1;
                    return l;
                case GraphicsSetting.CanvasResolution: return 1;
                // Espejo: PC siempre normal; navegador «Cerca» en Baja; visor «Cerca» en Baja y Media.
                case GraphicsSetting.Mirror:
                    if (pc) return 2;
                    if (vr) return l == 2 ? 2 : 1;
                    return l == 0 ? 1 : 2;
                // PC 1/2/4x (Ultra 8x); navegador 1/1/2x.
                case GraphicsSetting.Msaa: return pc ? p : (l == 2 ? 1 : 0);
                case GraphicsSetting.Background: return 1;
                // Visor: Sí / Sí / No.
                case GraphicsSetting.SpaceWarp: return l == 2 ? 0 : 1;
                default:
                    if (pc) return l;
                    if (vr) return 0;
                    return l == 2 ? 1 : 0;
            }
        }

        /// <summary>Una elección guardada fuera de rango (o <see cref="Auto"/>) cae al valor de la calidad.</summary>
        public static int Effective(GraphicsSetting setting, GraphicsPlatform platform, GraphicsQualityLevel level, int choice) =>
            EffectiveAt(setting, platform, (int)level, choice);

        /// <summary>Una elección guardada fuera de rango (o <see cref="Auto"/>) cae al valor del preset.</summary>
        public static int EffectiveAt(GraphicsSetting setting, GraphicsPlatform platform, int preset, int choice) =>
            choice >= 0 && choice < Count(setting, platform) ? choice : DefaultAt(setting, platform, preset);

        /// <summary>
        /// «Personalizado»: ¿alguna elección suelta (visible en la plataforma) cambia lo que pone el preset? Elegir el mismo valor que el
        /// preset no cuenta.
        /// </summary>
        public static bool IsCustom(GraphicsPlatform platform, int preset, IReadOnlyList<int> choices)
        {
            if (choices == null) return false;
            for (int i = 0; i < choices.Count && i < SettingCount; i++)
            {
                var setting = (GraphicsSetting)i;
                int c = choices[i];
                if (!Visible(setting, platform) || c < 0 || c >= Count(setting, platform)) continue;
                if (c != DefaultAt(setting, platform, preset)) return true;
            }
            return false;
        }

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
                case GraphicsSetting.FrameRate:
                    if (platform == GraphicsPlatform.Vr) return "Del visor";
                    return (platform == GraphicsPlatform.WebGL ? WebFrameRateLabels : PcFrameRateLabels)[o];
                case GraphicsSetting.RefreshRate: return platform == GraphicsPlatform.Vr ? VrRefreshLabels[o] : "—";
                case GraphicsSetting.Foveation: return platform == GraphicsPlatform.Vr ? LevelLabels4[o] : "—";
                case GraphicsSetting.GrassDensity: return GrassLabels[o];
                case GraphicsSetting.AmbientLife: return AmbientLabels[o];
                case GraphicsSetting.RemotePlayers: return RemoteLabels[o];
                case GraphicsSetting.Debris: return DebrisCapacities[o].ToString();
                case GraphicsSetting.CanvasResolution: return CanvasLabels[o];
                case GraphicsSetting.Mirror: return MirrorLabels[o];
                case GraphicsSetting.Msaa:
                    if (platform == GraphicsPlatform.Vr) return "4x";
                    return (platform == GraphicsPlatform.WebGL ? WebMsaaLabels : PcMsaaLabels)[o];
                case GraphicsSetting.Background: return platform == GraphicsPlatform.Vr ? "—" : BackgroundLabels[o];
                case GraphicsSetting.SpaceWarp: return platform == GraphicsPlatform.Vr ? SpaceWarpLabels[o] : "—";
                default: return ParticleLabels[o];
            }
        }

        /// <summary>Nombre de la fila en la hoja de Ajustes (en el visor, la resolución es la escala de render del Quest).</summary>
        public static string RowName(GraphicsSetting setting, GraphicsPlatform platform)
        {
            switch (setting)
            {
                case GraphicsSetting.Resolution:
                    if (platform == GraphicsPlatform.Vr) return "Escala de render";
                    return platform == GraphicsPlatform.WebGL ? "Tope de píxeles" : "Resolución 3D";
                case GraphicsSetting.Shadows: return "Sombras";
                case GraphicsSetting.ShadowDistance: return "Distancia de sombras";
                case GraphicsSetting.Bloom: return "Brillo (bloom)";
                case GraphicsSetting.PostProcess: return "Post-proceso";
                case GraphicsSetting.Outline: return "Contornos";
                case GraphicsSetting.Foliage: return "Follaje y pasto";
                case GraphicsSetting.FrameRate: return "Cuadros por segundo";
                case GraphicsSetting.RefreshRate: return "Frecuencia";
                case GraphicsSetting.Foveation: return "Foveated";
                case GraphicsSetting.GrassDensity: return "Densidad de matas y flores";
                case GraphicsSetting.AmbientLife: return "Ambiente vivo";
                case GraphicsSetting.RemotePlayers: return "Jugadores lejanos";
                case GraphicsSetting.Debris: return "Escombros a la vez";
                case GraphicsSetting.CanvasResolution: return "Resolución de lienzos";
                case GraphicsSetting.Mirror: return "Espejo";
                case GraphicsSetting.Msaa: return "Antialiasing (MSAA)";
                case GraphicsSetting.Background: return "En segundo plano";
                case GraphicsSetting.SpaceWarp: return "SpaceWarp";
                default: return "Partículas de hechizos";
            }
        }

        // ---------------------------------------------------------------- hoja: grupos y costo

        private static readonly GraphicsSetting[] ImageRows =
        {
            GraphicsSetting.Resolution, GraphicsSetting.Msaa, GraphicsSetting.FrameRate, GraphicsSetting.RefreshRate, GraphicsSetting.Foveation,
            GraphicsSetting.SpaceWarp,
        };
        private static readonly GraphicsSetting[] WorldRows =
        {
            GraphicsSetting.Foliage, GraphicsSetting.GrassDensity, GraphicsSetting.Shadows, GraphicsSetting.ShadowDistance,
            GraphicsSetting.AmbientLife,
        };
        private static readonly GraphicsSetting[] EffectsRows =
            { GraphicsSetting.Particles, GraphicsSetting.Bloom, GraphicsSetting.PostProcess, GraphicsSetting.Outline };
        private static readonly GraphicsSetting[] PeopleRows = { GraphicsSetting.RemotePlayers, GraphicsSetting.Debris };
        private static readonly GraphicsSetting[] AdvancedRows =
            { GraphicsSetting.CanvasResolution, GraphicsSetting.Mirror, GraphicsSetting.Background };

        public const int GroupCount = 5;

        /// <summary>Filas del grupo, en orden (incluye las que la plataforma no muestra: filtrar con <see cref="Visible"/>).</summary>
        public static IReadOnlyList<GraphicsSetting> Rows(GraphicsGroup group)
        {
            switch (group)
            {
                case GraphicsGroup.Image: return ImageRows;
                case GraphicsGroup.World: return WorldRows;
                case GraphicsGroup.Effects: return EffectsRows;
                case GraphicsGroup.People: return PeopleRows;
                default: return AdvancedRows;
            }
        }

        /// <summary>Título del grupo.</summary>
        public static string GroupName(GraphicsGroup group)
        {
            switch (group)
            {
                case GraphicsGroup.Image: return "Imagen";
                case GraphicsGroup.World: return "Mundo";
                case GraphicsGroup.Effects: return "Efectos";
                case GraphicsGroup.People: return "Gente y física";
                default: return "Avanzado";
            }
        }

        /// <summary>Costo del ajuste en esa plataforma: 1 bajo, 2 medio, 3 alto (qué conviene bajar primero).</summary>
        public static int Cost(GraphicsSetting setting, GraphicsPlatform platform)
        {
            bool pc = platform == GraphicsPlatform.Pc, vr = platform == GraphicsPlatform.Vr;
            switch (setting)
            {
                case GraphicsSetting.Resolution:
                case GraphicsSetting.FrameRate:
                case GraphicsSetting.RefreshRate:
                case GraphicsSetting.SpaceWarp:
                case GraphicsSetting.Foliage:
                case GraphicsSetting.Shadows: return 3;
                case GraphicsSetting.Msaa: return pc ? 2 : 3;
                case GraphicsSetting.PostProcess: return vr ? 3 : 2;
                case GraphicsSetting.AmbientLife:
                case GraphicsSetting.CanvasResolution:
                case GraphicsSetting.Background: return 1;
                default: return 2;
            }
        }

        private static readonly string[] CostMarks = { "●", "●●", "●●●" };

        /// <summary>Marca del costo (● / ●● / ●●●).</summary>
        public static string CostMark(GraphicsSetting setting, GraphicsPlatform platform) => CostMarks[Cost(setting, platform) - 1];

        /// <summary>Nombre de la plataforma cuyos valores se están editando (nota de la hoja de Ajustes).</summary>
        public static string PlatformName(GraphicsPlatform platform) =>
            platform == GraphicsPlatform.Vr ? "el visor" : platform == GraphicsPlatform.WebGL ? "el navegador" : "la PC";

        private static float[] ShadowDistances(GraphicsPlatform platform) =>
            platform == GraphicsPlatform.Vr ? VrShadowDistance : platform == GraphicsPlatform.WebGL ? WebShadowDistance : PcShadowDistance;

        // ---------------------------------------------------------------- perfil

        /// <summary>Perfil final con los cinco ajustes de antes; el resto en automático.</summary>
        public static GraphicsProfile Resolve(GraphicsPlatform platform, GraphicsQualityLevel level,
            int resolution, int shadows, int bloom, int outline, int particles) =>
            Resolve(platform, level, resolution, shadows, bloom, outline, particles, Auto, Auto, Auto);

        /// <summary>Perfil final con los ocho ajustes de antes de rendimiento26; los nuevos en automático.</summary>
        public static GraphicsProfile Resolve(GraphicsPlatform platform, GraphicsQualityLevel level,
            int resolution, int shadows, int bloom, int outline, int particles, int shadowDistance, int postProcess, int foliage)
        {
            var choices = new int[SettingCount];
            for (int i = 0; i < choices.Length; i++) choices[i] = Auto;
            choices[(int)GraphicsSetting.Resolution] = resolution;
            choices[(int)GraphicsSetting.Shadows] = shadows;
            choices[(int)GraphicsSetting.Bloom] = bloom;
            choices[(int)GraphicsSetting.Outline] = outline;
            choices[(int)GraphicsSetting.Particles] = particles;
            choices[(int)GraphicsSetting.ShadowDistance] = shadowDistance;
            choices[(int)GraphicsSetting.PostProcess] = postProcess;
            choices[(int)GraphicsSetting.Foliage] = foliage;
            return Resolve(platform, (int)level, choices);
        }

        /// <summary>
        /// Perfil final: lo que pone el <paramref name="preset"/>, con cada ajuste suelto reemplazado si el jugador lo eligió
        /// (<paramref name="choices"/>, por índice de <see cref="GraphicsSetting"/>; lo que falta o vale <see cref="Auto"/> = el preset).
        /// </summary>
        public static GraphicsProfile Resolve(GraphicsPlatform platform, int preset, IReadOnlyList<int> choices)
        {
            int p = ClampPreset(preset, platform);
            int Pick(GraphicsSetting s)
            {
                int i = (int)s;
                return EffectiveAt(s, platform, p, choices != null && i < choices.Count ? choices[i] : Auto);
            }
            int res = Pick(GraphicsSetting.Resolution);
            int sh = Pick(GraphicsSetting.Shadows);
            int sd = Pick(GraphicsSetting.ShadowDistance);
            bool bl = Pick(GraphicsSetting.Bloom) == 1;
            int ol = Pick(GraphicsSetting.Outline);
            int pa = Pick(GraphicsSetting.Particles);
            int pp = Pick(GraphicsSetting.PostProcess);
            int fo = Pick(GraphicsSetting.Foliage);
            int ms = Pick(GraphicsSetting.Msaa);

            float scale; int cap = 0, msaa, cascades, frameRate = 0;
            float refresh = 0f, foveation = 0f;
            switch (platform)
            {
                case GraphicsPlatform.Vr:
                    scale = VrScales[res]; msaa = VrMsaaByPreset[Math.Min(Math.Max(p, 0), VrMsaaByPreset.Length - 1)];
                    cascades = VrShadowCascades;
                    refresh = VrRefreshRates[Pick(GraphicsSetting.RefreshRate)];
                    foveation = Foveations[Pick(GraphicsSetting.Foveation)];
                    break;
                case GraphicsPlatform.WebGL:
                    scale = 1f; cap = WebCapWidth[res] * WebCapHeight[res]; msaa = WebMsaa[ms];
                    cascades = WebShadowCascades[sh];
                    frameRate = WebFrameRates[Pick(GraphicsSetting.FrameRate)];
                    break;
                default:
                    scale = PcScales[res]; msaa = PcMsaa[ms];
                    cascades = PcShadowCascades[sh];
                    frameRate = PcFrameRates[Pick(GraphicsSetting.FrameRate)];
                    break;
            }
            float distance = sh == 0 ? 0f : ShadowDistances(platform)[sd];
            int maxAlive = platform == GraphicsPlatform.Vr ? ParticleMaxVr[pa] : ParticleMax[pa];
            // Con el brillo prendido hace falta el post-proceso aunque el ajuste lo apague (visor, WebGL en Baja): queda en Bajo.
            int post = bl && pp == PostOff ? PostLow : pp;
            var basic = new GraphicsProfile(scale, cap, msaa, distance, cascades, bl, bl, post > PostOff,
                OutlineScreen[ol], OutlineInk[ol], ParticleScales[pa], maxAlive, (GraphicsQualityLevel)pa, post, FoliageDistances[fo]);
            var full = new GraphicsProfile(basic, frameRate, refresh, foveation,
                GrassDensities[Pick(GraphicsSetting.GrassDensity)],
                (GraphicsQualityLevel)Pick(GraphicsSetting.AmbientLife),
                RemoteLodScales[Pick(GraphicsSetting.RemotePlayers)],
                DebrisCapacities[Pick(GraphicsSetting.Debris)],
                CanvasScales[Pick(GraphicsSetting.CanvasResolution)],
                MirrorRanges[Pick(GraphicsSetting.Mirror)],
                platform != GraphicsPlatform.Vr && Pick(GraphicsSetting.Background) == 1);
            return new GraphicsProfile(full, platform == GraphicsPlatform.Vr && Pick(GraphicsSetting.SpaceWarp) == 1);
        }

        // ---------------------------------------------------------------- utilidades de los consumidores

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

        /// <summary>
        /// Densidad del pasto: ¿se deja de dibujar la mata número <paramref name="index"/>? Reparto estable (un hash del índice, no al azar
        /// en cada cuadro): con 0,5 se oculta la mitad, siempre las mismas, sin parpadeo al moverse.
        /// </summary>
        public static bool GrassThinned(int index, float density)
        {
            if (density >= 1f) return false;
            if (density <= 0f) return true;
            uint h = (uint)index * 2654435761u;
            h ^= h >> 16;
            return (h & 0xFFFF) / 65536f >= density;
        }

        /// <summary>Cuadros por segundo a pedir (-1 = sin tope): el del ajuste, o pocos si la ventana no tiene el foco y se ahorra.</summary>
        public static int TargetFrameRate(int frameRate, bool backgroundSaving, bool focused)
        {
            if (backgroundSaving && !focused) return BackgroundFrameRate;
            return frameRate > 0 ? frameRate : -1;
        }

        /// <summary>Hz de una opción de la fila «Frecuencia» (72 / 80 / 90 / 120).</summary>
        public static float RefreshRateOf(int option) => VrRefreshRates[Math.Max(0, Math.Min(VrRefreshRates.Length - 1, option))];

        /// <summary>¿El visor ofrece la frecuencia de esa opción? (±1 Hz; lista vacía o null = no se sabe: sí).</summary>
        public static bool RefreshOptionSupported(int option, IReadOnlyList<float> supported)
        {
            if (supported == null || supported.Count == 0) return true;
            float hz = RefreshRateOf(option);
            for (int i = 0; i < supported.Count; i++) if (Math.Abs(supported[i] - hz) <= 1f) return true;
            return false;
        }

        /// <summary>Cuántas opciones de la fila «Frecuencia» ofrece el visor (con menos de 2 la fila no se muestra).</summary>
        public static int SupportedRefreshCount(IReadOnlyList<float> supported)
        {
            int n = 0;
            for (int o = 0; o < VrRefreshRates.Length; o++) if (RefreshOptionSupported(o, supported)) n++;
            return n;
        }

        /// <summary>quest2_27: la opción siguiente (o anterior) de la frecuencia salteando las que el visor no ofrece.</summary>
        public static int StepRefresh(int current, int dir, IReadOnlyList<float> supported)
        {
            int count = VrRefreshRates.Length, next = Math.Max(0, Math.Min(count - 1, current));
            for (int k = 0; k < count; k++)
            {
                next = Step(next, dir, count);
                if (RefreshOptionSupported(next, supported)) return next;
            }
            return Math.Max(0, Math.Min(count - 1, current));
        }

        /// <summary>La opción ofrecida por el visor más cercana a <paramref name="option"/> (la misma si está; en empate, la menor).</summary>
        public static int NearestSupportedRefreshOption(int option, IReadOnlyList<float> supported)
        {
            option = Math.Max(0, Math.Min(VrRefreshRates.Length - 1, option));
            if (RefreshOptionSupported(option, supported)) return option;
            int best = option;
            float bestDiff = float.MaxValue, hz = VrRefreshRates[option];
            for (int o = 0; o < VrRefreshRates.Length; o++)
            {
                if (!RefreshOptionSupported(o, supported)) continue;
                float d = Math.Abs(VrRefreshRates[o] - hz);
                if (d < bestDiff - 0.01f) { best = o; bestDiff = d; }
            }
            return best;
        }

        /// <summary>
        /// La frecuencia del visor más cercana a la pedida entre las que el visor ofrece (<paramref name="supported"/>; vacía = no se toca:
        /// devuelve 0). En empate, la menor.
        /// </summary>
        public static float NearestRefreshRate(float wanted, IReadOnlyList<float> supported)
        {
            if (supported == null || supported.Count == 0 || wanted <= 0f) return 0f;
            float best = supported[0];
            for (int i = 1; i < supported.Count; i++)
            {
                float d = Math.Abs(supported[i] - wanted), bd = Math.Abs(best - wanted);
                if (d < bd - 0.01f || (Math.Abs(d - bd) <= 0.01f && supported[i] < best)) best = supported[i];
            }
            return best;
        }
    }
}

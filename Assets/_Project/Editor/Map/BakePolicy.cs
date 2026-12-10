using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Reglas de qué se puede preparar de la iluminación sin romper lo dinámico (bake25). Lógica pura: la aplica
    /// <see cref="LightingBakeSetup"/> en el Editor y la usa el smoke para chequear la escena en Play.
    /// <list type="bullet">
    /// <item>El mundo se dibuja con StylizedLit, que no lee lightmaps (sin LIGHTMAP_ON ni pase Meta; el ambiente sale de SampleSH):
    /// hornear lightmaps no cambia la imagen y en Quest solo suma memoria. Por eso el GI horneado va apagado y todas las luces quedan Realtime.</item>
    /// <item>Lo que se mueve, escala o reemplaza en runtime no puede tener flags estáticos: el static batching lo congela en su lugar.</item>
    /// <item>Solo ocluye (occlusion culling) lo opaco, grande y que no desaparece: si un oclusor se rompe o se quema, lo que estaba
    /// detrás quedaría invisible por el hueco.</item>
    /// </list>
    /// </summary>
    public static class BakePolicy
    {
        /// <summary>Componentes que mueven, escalan o reemplazan su objeto (y sus hijos) en runtime: nada debajo de ellos es estático.</summary>
        public static readonly string[] MovingComponents =
        {
            "Rigidbody", "ArticulationBody", "Animator", "Animation", "Cloth",
            "Movable", "Holdable", "NetBody", "Respawnable", "FracturedProp", "TutorialLampGlow",
        };

        /// <summary>
        /// Componentes cuyo contenido se ve "a través" de una pared: el espejo falso dibuja el cuarto reflejado (y las copias del avatar)
        /// detrás de la luna, del otro lado del muro de la torre. Nada debajo de ellos ocluye ni puede ser ocluido.
        /// </summary>
        public static readonly string[] SeenThroughWallsComponents = { "PlanarMirror" };

        /// <summary>
        /// Componentes de lo que puede desaparecer (romperse, consumirse, quemarse): puede seguir en el static batching (apagar un
        /// renderer estático funciona), pero no puede ocluir.
        /// </summary>
        public static readonly string[] VanishingComponents =
        {
            "Breakable", "ImpactBreakable", "FracturedProp", "ElementReactive", "FoliageBurn", "Respawnable",
        };

        /// <summary>Partes de nombres de shader que dejan ver lo de atrás (recorte, transparencia, tarjetas): no ocluyen.</summary>
        public static readonly string[] SeeThroughShaders =
        {
            "Foliage", "Grass", "Glass", "Water", "Waterfall", "Mirror", "Sprite", "Particle", "Barrier", "Decal", "Glow", "Fire", "Smoke",
        };

        /// <summary>Desde esta cola el material recorta (AlphaTest = 2450) o es transparente.</summary>
        public const int OpaqueQueueLimit = 2450;

        /// <summary>Lado mayor mínimo de un oclusor, en metros. Por debajo ocluye poco y encarece el bake.</summary>
        public const float OccluderMinLongSide = 1.2f;

        /// <summary>Segundo lado mínimo de un oclusor, en metros: un poste largo y fino no tapa nada.</summary>
        public const float OccluderMinSecondSide = 0.6f;

        /// <summary>Parámetros del bake de oclusión (metros): el oclusor más chico y el hueco más chico por el que se ve.</summary>
        public const float SmallestOccluder = 1.5f;
        public const float SmallestHole = 0.15f;
        public const float BackfaceThreshold = 100f;

        /// <summary>¿Alguno de estos componentes (del objeto o de un padre) lo mueve en runtime?</summary>
        public static bool MovesAtRuntime(IEnumerable<string> componentNames) => AnyOf(componentNames, MovingComponents);

        /// <summary>¿Alguno de estos componentes (del objeto o de un padre) lo puede hacer desaparecer?</summary>
        public static bool CanVanish(IEnumerable<string> componentNames) => AnyOf(componentNames, VanishingComponents);

        /// <summary>¿Alguno de estos componentes (del objeto o de un padre) se dibuja detrás de una pared, como el reflejo del espejo?</summary>
        public static bool SeenThroughWalls(IEnumerable<string> componentNames) => AnyOf(componentNames, SeenThroughWallsComponents);

        /// <summary>¿El shader deja ver lo que hay detrás?</summary>
        public static bool IsSeeThroughShader(string shaderName)
        {
            if (string.IsNullOrEmpty(shaderName)) return true;
            foreach (var part in SeeThroughShaders)
                if (shaderName.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        /// <summary>
        /// ¿Puede ser oclusor? Solo lo opaco (<paramref name="maxRenderQueue"/> &lt; 2450 y ningún shader transparente), que no desaparece y
        /// grande en dos lados (pared, piso, techo, roca, casa); <paramref name="size"/> es el tamaño del bounds en el mundo.
        /// </summary>
        public static bool CanOcclude(int maxRenderQueue, bool anySeeThroughShader, bool canVanish, Vector3 size)
        {
            if (anySeeThroughShader || canVanish || maxRenderQueue >= OpaqueQueueLimit) return false;
            float a = Mathf.Abs(size.x), b = Mathf.Abs(size.y), c = Mathf.Abs(size.z);
            float longest = Mathf.Max(a, Mathf.Max(b, c));
            float shortest = Mathf.Min(a, Mathf.Min(b, c));
            float second = a + b + c - longest - shortest;
            return longest >= OccluderMinLongSide && second >= OccluderMinSecondSide;
        }

        /// <summary>
        /// luz26c: modo de una luz con las Adaptive Probe Volumes.
        /// <list type="bullet">
        /// <item>El sol: Mixed (Baked Indirect): directa y sombras realtime, el rebote horneado en las probes.</item>
        /// <item>Las fijas (prendidas al hornear, que ningún script guarda y que no se mueven): Mixed, como el sol. Sin lightmaps una
        /// luz Baked solo llega por las probes (rebote suave) y la torre por dentro quedaba casi a oscuras (luzfix27): la directa vuelve a
        /// ser realtime, como antes de luz26c, y el rebote cálido sigue horneado.</item>
        /// <item>El resto (apagadas al hornear, guardadas por un script que las prende o anima, o colgadas de algo que se mueve): Realtime.</item>
        /// </list>
        /// </summary>
        public static LightmapBakeType LightModeFor(bool directional, bool enabledAtBake, bool referencedByScript, bool moves)
        {
            if (directional) return LightmapBakeType.Mixed;
            if (!enabledAtBake || referencedByScript || moves) return LightmapBakeType.Realtime;
            return LightmapBakeType.Mixed;   // luzfix27: Baked sin lightmaps dejaba los interiores sin luz directa (torre casi a oscuras)
        }

        /// <summary>luz26a: lado mayor por debajo del cual un objeto quieto no proyecta sombra (su sombra no se distingue y cuesta un draw en el pase de sombras).</summary>
        public const float SmallCaster = 0.35f;

        /// <summary>luz26a: shaders cuya sombra no aporta (tarjetas de pasto y flores, brillos, vidrio, agua, calcomanías).</summary>
        public static readonly string[] NoShadowShaders = { "Grass", "Flower", "Sprite", "Particle", "Glow", "Glass", "Water", "Decal", "Fire", "Smoke" };

        /// <summary>
        /// luz26a: ¿este renderer debería proyectar sombra? Lo que se mueve siempre (la sombra lo apoya en el piso: cajas, herramientas,
        /// papeles); lo quieto no si es chico (&lt; <see cref="SmallCaster"/>) o si su shader es de los que no aportan sombra.
        /// </summary>
        public static bool CastsShadow(Vector3 size, string shaderName, bool moves)
        {
            if (moves) return true;
            if (!string.IsNullOrEmpty(shaderName))
                foreach (var part in NoShadowShaders)
                    if (shaderName.IndexOf(part, System.StringComparison.OrdinalIgnoreCase) >= 0) return false;
            float longest = Mathf.Max(Mathf.Abs(size.x), Mathf.Max(Mathf.Abs(size.y), Mathf.Abs(size.z)));
            return longest >= SmallCaster;
        }

        /// <summary>
        /// Memoria de un juego de lightmaps, en MB, con mipmaps (+1/3): <paramref name="bitsPerPixel"/> 3,56 para ASTC 6x6 (Quest),
        /// 8 para ASTC 4x4, 4 para DXT1/BC1 (PC). Para el .md de bake25: por qué no se hornean lightmaps en Quest.
        /// </summary>
        public static float LightmapMegabytes(int resolution, int count, float bitsPerPixel)
        {
            if (resolution <= 0 || count <= 0 || bitsPerPixel <= 0f) return 0f;
            double bytes = (double)resolution * resolution * bitsPerPixel / 8.0 * count * 4.0 / 3.0;
            return (float)(bytes / (1024.0 * 1024.0));
        }

        private static bool AnyOf(IEnumerable<string> names, string[] list)
        {
            if (names == null) return false;
            foreach (var n in names)
                if (n != null && System.Array.IndexOf(list, n) >= 0) return true;
            return false;
        }
    }
}

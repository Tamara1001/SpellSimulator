using System.IO;
using UnityEngine;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Lee en el editor la mascara del suelo pintada por el equipo (tex_ground_splat: R arena, G tierra, B roca, magenta tierra 2, negro
    /// pasto; vista cenital que cubre [-HalfSize, HalfSize]). La usa el armado del mapa para no poner pasto 3D donde se
    /// pinto camino, arena o roca. Se lee el PNG del disco (no hace falta marcar la textura como legible).
    /// </summary>
    public static class GroundSplat
    {
        public const string TexturePath = "Assets/_Project/Art/Textures/Ground/tex_ground_splat_02.png";
        /// <summary>Por encima de esto (suma de arena + tierra + roca) el punto no es pasto.</summary>
        public const float NotGrassThreshold = 0.3f;

        private static Texture2D cached;
        private static System.DateTime cachedStamp;

        /// <summary>True si existe la mascara pintada.</summary>
        public static bool Available => File.Exists(TexturePath);

        /// <summary>Pesos pintados en (x, z): r arena, g tierra, b roca. Negro si no hay mascara.</summary>
        public static Color Sample(float x, float z)
        {
            var tex = Load();
            if (tex == null) return Color.black;
            float half = ValleyShape.HalfSize;
            return tex.GetPixelBilinear((x + half) / (2f * half), (z + half) / (2f * half));
        }

        /// <summary>True si en (x, z) se pinto algo que no es pasto.</summary>
        public static bool IsPaintedGround(float x, float z)
        {
            Color c = Sample(x, z);
            return c.r + c.g + c.b > NotGrassThreshold;
        }

        private static Texture2D Load()
        {
            if (!Available) return null;
            var stamp = File.GetLastWriteTimeUtc(TexturePath);
            if (cached != null && stamp == cachedStamp) return cached;
            if (cached != null) Object.DestroyImmediate(cached);
            cached = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            cached.LoadImage(File.ReadAllBytes(TexturePath));
            cached.wrapMode = TextureWrapMode.Clamp;
            cachedStamp = stamp;
            return cached;
        }
    }
}

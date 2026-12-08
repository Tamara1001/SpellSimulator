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

        /// <summary>Pesos pintados en (x, z), leidos donde los lee el shader del suelo (<see cref="Warp"/>): r arena, g tierra, b roca.
        /// Negro si no hay mascara.</summary>
        public static Color Sample(float x, float z)
        {
            var tex = Load();
            if (tex == null) return Color.black;
            float half = ValleyShape.HalfSize;
            Vector2 w = Warp(x, z);
            return tex.GetPixelBilinear((x + w.x + half) / (2f * half), (z + w.y + half) / (2f * half));
        }

        /// <summary>True si en (x, z) se pinto algo que no es pasto (con las islas de pasto de <see cref="GrassIsland"/>).</summary>
        public static bool IsPaintedGround(float x, float z)
        {
            Color c = Sample(x, z);
            return PaintedWeight(c, GrassIsland(x, z)) > NotGrassThreshold;
        }

        // ---- revision-pc1: las mismas cuentas que PaintedGround en StylizedLit.shader (SplatHash, SplatNoise, SplatValley) ----

        public const float WarpScale = 0.55f, WarpAmount = 1.6f, IslandScale = 0.35f, IslandCut = 0.85f;

        /// <summary>Peso de lo que no es pasto: magenta (r y b) es tierra 2; a la roca que queda le resta la isla de pasto.</summary>
        public static float PaintedWeight(Color c, float island)
        {
            float earth2 = Mathf.Min(c.r, c.b);
            return (c.r - earth2) + c.g + (c.b - earth2) * (1f - IslandCut * island) + earth2;
        }

        /// <summary>1 en el valle y 0 en la montaña (de 58 a 66 m del centro).</summary>
        public static float Valley(float x, float z) => 1f - Mathf.Clamp01((Mathf.Sqrt(x * x + z * z) - 58f) / 8f);

        /// <summary>Cuanto se corre la lectura de la mascara (borde ondulado, hasta 0,8 m; nada en la montaña).</summary>
        public static Vector2 Warp(float x, float z)
        {
            float v = Valley(x, z);
            if (v <= 0f) return Vector2.zero;
            float px = x * WarpScale, pz = z * WarpScale;
            return new Vector2(Noise(px + 17.3f, pz + 17.3f) - 0.5f, Noise(px - 41.7f, pz - 41.7f) - 0.5f) * (WarpAmount * v);
        }

        /// <summary>Isla de pasto dentro de la roca pintada (0..1, solo en el valle).</summary>
        public static float GrassIsland(float x, float z)
        {
            float n = Noise(x * IslandScale + 5.1f, z * IslandScale + 5.1f);
            return Smooth(0.55f, 0.75f, n) * Valley(x, z);
        }

        /// <summary>Hash sin seno (Hoskins), igual al del shader.</summary>
        public static float Hash(float x, float y)
        {
            float a = Frac(x * 0.1031f), b = Frac(y * 0.1031f), c = Frac(x * 0.1031f);
            float d = a * (b + 33.33f) + b * (c + 33.33f) + c * (a + 33.33f);
            a += d; b += d; c += d;
            return Frac((a + b) * c);
        }

        /// <summary>Ruido de valor 0..1 con <see cref="Hash"/> (smoothstep entre celdas), igual a SplatNoise.</summary>
        public static float Noise(float x, float y)
        {
            float ix = Mathf.Floor(x), iy = Mathf.Floor(y), fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float bottom = Mathf.Lerp(Hash(ix, iy), Hash(ix + 1f, iy), fx);
            float top = Mathf.Lerp(Hash(ix, iy + 1f), Hash(ix + 1f, iy + 1f), fx);
            return Mathf.Lerp(bottom, top, fy);
        }

        private static float Frac(float v) => v - Mathf.Floor(v);

        private static float Smooth(float e0, float e1, float v)
        {
            float t = Mathf.Clamp01((v - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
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

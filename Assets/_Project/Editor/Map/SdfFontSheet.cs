using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Hoja SDF de una fuente de TextMeshPro leída del texto de su .asset (mapa31), para escribir en una textura con la misma letra,
    /// los mismos avances y el mismo grosor de negrita que en el juego. Sin llamadas al motor: también corre fuera de Unity.
    /// </summary>
    public sealed class SdfFontSheet
    {
        public struct Glyph
        {
            public float Height, BearingX, BearingY, Advance;   // medidas a PointSize
            public float X, Y, W, H;                            // rectángulo en la hoja (px, fila 0 abajo)
        }

        private readonly Dictionary<char, Glyph> glyphs = new Dictionary<char, Glyph>();
        private byte[] atlas;
        private int width, height;
        private float boldSpacing, boldWeight, scaleRatio;

        public float PointSize { get; private set; }
        public float Ascent { get; private set; }
        public float Descent { get; private set; }
        public float CapLine { get; private set; }
        public float Padding { get; private set; }
        public float ItalicShear { get; private set; }

        public static SdfFontSheet Parse(string asset)
        {
            asset = asset.Replace("\r", "");
            var f = new SdfFontSheet
            {
                PointSize = Number(asset, "m_PointSize"), Ascent = Number(asset, "m_AscentLine"), Descent = Number(asset, "m_DescentLine"),
                CapLine = Number(asset, "m_CapLine"), Padding = Number(asset, "m_AtlasPadding"), ItalicShear = Number(asset, "italicStyle") * 0.01f,
                boldSpacing = Number(asset, "boldSpacing"), boldWeight = Number(asset, "- _WeightBold"), scaleRatio = Number(asset, "- _ScaleRatioA"),
                width = (int)Number(asset, "m_AtlasWidth"), height = (int)Number(asset, "m_AtlasHeight"),
            };
            const string key = "_typelessdata: ";
            int at = asset.IndexOf(key, StringComparison.Ordinal) + key.Length;
            f.atlas = new byte[f.width * f.height];
            for (int i = 0; i < f.atlas.Length; i++) f.atlas[i] = (byte)(Hex(asset[at + i * 2]) << 4 | Hex(asset[at + i * 2 + 1]));

            var byIndex = new Dictionary<int, Glyph>();
            const string n = @"([-\d.eE+]+)";
            foreach (Match m in Regex.Matches(asset, $@"- m_Index: (\d+)\n    m_Metrics:\n      m_Width: {n}\n      m_Height: {n}\n      m_HorizontalBearingX: {n}\n      m_HorizontalBearingY: {n}\n      m_HorizontalAdvance: {n}\n    m_GlyphRect:\n      m_X: {n}\n      m_Y: {n}\n      m_Width: {n}\n      m_Height: {n}"))
                byIndex[int.Parse(m.Groups[1].Value)] = new Glyph
                {
                    Height = F(m, 3), BearingX = F(m, 4), BearingY = F(m, 5), Advance = F(m, 6), X = F(m, 7), Y = F(m, 8), W = F(m, 9), H = F(m, 10),
                };
            foreach (Match m in Regex.Matches(asset, @"m_Unicode: (\d+)\n    m_GlyphIndex: (\d+)"))
                if (int.TryParse(m.Groups[1].Value, out int code) && code <= char.MaxValue && byIndex.TryGetValue(int.Parse(m.Groups[2].Value), out Glyph g)) f.glyphs[(char)code] = g;
            return f;
        }

        public bool TryGet(char c, out Glyph glyph) => glyphs.TryGetValue(c, out glyph);

        /// <summary>Avance a PointSize; TextMeshPro separa la negrita boldSpacing centésimos de em.</summary>
        public float Advance(in Glyph g, bool bold) => g.Advance + (bold ? boldSpacing * 0.01f * PointSize : 0f);

        /// <summary>Ancho del renglón a PointSize, sin la separación de negrita que sobra al final.</summary>
        public float Width(string text, bool bold)
        {
            float w = 0f;
            foreach (char c in text) if (glyphs.TryGetValue(c, out Glyph g)) w += Advance(g, bold);
            return bold && w > 0f ? w - boldSpacing * 0.01f * PointSize : w;
        }

        /// <summary>Lo más bajo y lo más alto dibujado del texto, a PointSize y desde la línea de base.</summary>
        public void Extents(string text, out float low, out float high)
        {
            low = float.MaxValue; high = float.MinValue;
            foreach (char c in text)
            {
                if (!glyphs.TryGetValue(c, out Glyph g) || g.W <= 0f) continue;
                low = Math.Min(low, g.BearingY - g.Height); high = Math.Max(high, g.BearingY);
            }
            if (low > high) low = high = 0f;
        }

        /// <summary>Valor de la hoja donde está el borde de la letra (el mismo que calcula el shader TMP_SDF).</summary>
        public float Threshold(bool bold) => 0.5f - (bold ? boldWeight / 4f * scaleRatio * 0.5f : 0f);

        /// <summary>Muestra bilineal de la hoja (0..1) en píxeles.</summary>
        public float Sample(float x, float y)
        {
            x -= 0.5f; y -= 0.5f;
            int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
            float fx = x - x0, fy = y - y0;
            return Mathf.Lerp(Mathf.Lerp(At(x0, y0), At(x0 + 1, y0), fx), Mathf.Lerp(At(x0, y0 + 1), At(x0 + 1, y0 + 1), fx), fy) / 255f;
        }

        private float At(int x, int y) => atlas[Math.Min(height - 1, Math.Max(0, y)) * width + Math.Min(width - 1, Math.Max(0, x))];

        private static float F(Match m, int group) => float.Parse(m.Groups[group].Value, CultureInfo.InvariantCulture);

        private static float Number(string asset, string key)
        {
            Match m = Regex.Match(asset, Regex.Escape(key) + @": ([-\d.eE+]+)");
            if (!m.Success) throw new FormatException($"la fuente no trae {key}");
            return F(m, 1);
        }

        private static int Hex(char c) => c <= '9' ? c - '0' : (c | 32) - 'a' + 10;
    }
}

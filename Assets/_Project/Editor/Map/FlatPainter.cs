using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using UnityEngine;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Pintor de dibujos planos a textura (mapa31): junta polígonos convexos, letras SDF y sombras suaves en metros del cuadro, cada
    /// uno con su z (más negativa = más adelante, igual que la malla que reemplaza), y los pasa a píxeles de atrás para adelante con
    /// 4 × 4 muestras por píxel. Todo en C# administrado, sin llamadas al motor: corre en el Build y también fuera de Unity
    /// (Tools/Offline/mapa_textura.mjs). Los colores se escriben tal cual: el shader del mundo los usa como los de vértice.
    /// </summary>
    public sealed class FlatPainter
    {
        private const int Samples = 4, BandRows = 32;

        private enum Kind { Polygon, Glyph, Shadow }

        private struct Item
        {
            public Kind Kind;
            public float Z;
            public int Order, First, Count;      // polígono: sus puntos en points
            public Color Color;
            public Vector2 A, B, C;              // letra: esquina, lado ancho y lado alto; sombra: centro y (radio lleno, radio final)
            public float U, V, W, H, Threshold;  // letra: rectángulo en la hoja SDF y umbral
        }

        private readonly List<Item> items = new List<Item>();
        private readonly List<Vector2> points = new List<Vector2>();
        private readonly SdfFontSheet font;

        /// <summary>Corrección de color de los polígonos (no toca letras ni sombras).</summary>
        public Func<Color, Color> Tone;

        public FlatPainter(SdfFontSheet font) => this.font = font;

        // ---------------------------------------------------------------- formas

        /// <summary>Polígono convexo (en cualquier sentido).</summary>
        public void Polygon(float z, Color color, params Vector2[] corners)
        {
            items.Add(new Item { Kind = Kind.Polygon, Z = z, Order = items.Count, First = points.Count, Count = corners.Length, Color = Tone != null ? Tone(color) : color });
            points.AddRange(corners);
        }

        public void Rect(Vector2 center, Vector2 size, float z, Color color)
        {
            Vector2 h = size * 0.5f;
            Polygon(z, color, center + new Vector2(-h.x, -h.y), center + new Vector2(h.x, -h.y), center + new Vector2(h.x, h.y), center + new Vector2(-h.x, h.y));
        }

        /// <summary>Raya recta de ancho <paramref name="width"/>, con el mismo largo extra en las puntas que tenía la de la malla.</summary>
        public void Line(Vector2 a, Vector2 c, float width, float z, Color color)
        {
            Vector2 d = c - a;
            if (d.sqrMagnitude < 1e-10f) return;
            d.Normalize();
            Vector2 along = d * (width * 0.3f), side = new Vector2(-d.y, d.x) * (width * 0.5f);
            Polygon(z, color, a - along - side, c + along - side, c + along + side, a - along + side);
        }

        /// <summary>Polígono regular de <paramref name="sides"/> lados.</summary>
        public void Disc(Vector2 center, float radius, int sides, float startAngle, float z, Color color)
        {
            var corners = new Vector2[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = startAngle + i * Mathf.PI * 2f / sides;
                corners[i] = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
            }
            Polygon(z, color, corners);
        }

        /// <summary>Sombra redonda: llena hasta <paramref name="inner"/> y se desvanece hasta <paramref name="outer"/>. El alfa del color es su fuerza.</summary>
        public void Shadow(Vector2 center, float inner, float outer, float z, Color color) =>
            items.Add(new Item { Kind = Kind.Shadow, Z = z, Order = items.Count, Color = color, A = center, B = new Vector2(inner, outer) });

        public enum Align { Center, Left }

        /// <summary>
        /// Texto en una línea con las medidas de TextMeshPro (letra 1 = 10 cm de em). <paramref name="byShape"/>: centra en alto lo
        /// dibujado (Midline) en vez del renglón (Center).
        /// </summary>
        public void Text(string text, Vector2 at, float fontSize, float z, Color color, Align align, bool bold = false, bool italic = false, bool byShape = false)
        {
            if (string.IsNullOrEmpty(text)) return;
            float k = fontSize * 0.1f / font.PointSize;
            float width = font.Width(text, bold) * k;
            float x = align == Align.Center ? at.x - width * 0.5f : at.x;
            font.Extents(text, out float low, out float high);
            float baseline = at.y - (byShape ? (low + high) * 0.5f : (font.Ascent + font.Descent) * 0.5f) * k;
            float shear = italic ? font.ItalicShear : 0f, pad = font.Padding;
            foreach (char c in text)
            {
                if (!font.TryGet(c, out SdfFontSheet.Glyph g)) throw new InvalidOperationException($"la fuente no tiene «{c}»");
                if (g.W > 0f)
                {
                    float w = g.W + 2f * pad, h = g.H + 2f * pad, bottom = g.BearingY - g.Height - pad;
                    float lean = shear * (bottom - font.CapLine * 0.5f);
                    items.Add(new Item
                    {
                        Kind = Kind.Glyph, Z = z, Order = items.Count, Color = color,
                        A = new Vector2(x + (g.BearingX - pad + lean) * k, baseline + bottom * k),
                        B = new Vector2(w * k, 0f), C = new Vector2(shear * h * k, h * k),
                        U = g.X - pad, V = g.Y - pad, W = w, H = h, Threshold = font.Threshold(bold),
                    });
                }
                x += font.Advance(g, bold) * k;
            }
        }

        // ---------------------------------------------------------------- a píxeles

        /// <summary>Pinta todo lo juntado dentro de <paramref name="region"/> de una imagen RGB de lado <paramref name="size"/> (fila 0 abajo).</summary>
        public void Render(byte[] rgb, int size, MapBoardAtlas.Region region, Color background, Func<Vector2, float> grain)
        {
            var sorted = new List<Item>(items);
            sorted.Sort((a, b) => a.Z != b.Z ? b.Z.CompareTo(a.Z) : a.Order.CompareTo(b.Order));
            RectInt px = region.Pixels;
            int bands = (px.height + BandRows - 1) / BandRows;
            uint clear = Pack(background);
            float det = region.AxisX.x * region.AxisY.y - region.AxisX.y * region.AxisY.x;
            Parallel.For(0, bands, new ParallelOptions { MaxDegreeOfParallelism = 3 }, band =>
            {
                int y0 = px.y + band * BandRows, rows = Math.Min(BandRows, px.yMax - y0), w = px.width * Samples, h = rows * Samples;
                var buffer = new uint[w * h];
                for (int i = 0; i < buffer.Length; i++) buffer[i] = clear;
                var corners = new Vector2[64];
                foreach (Item item in sorted)
                {
                    // De metros a muestras de esta banda (centro de la muestra = entero + 0,5).
                    Vector2 S(Vector2 p) => (region.ToPixel(p) - new Vector2(px.x, y0)) * Samples;
                    Vector2 D(Vector2 d) => (region.AxisX * d.x + region.AxisY * d.y) * Samples;
                    switch (item.Kind)
                    {
                        case Kind.Polygon:
                            for (int i = 0; i < item.Count; i++) corners[i] = S(points[item.First + i]);
                            FillPolygon(buffer, w, h, corners, item.Count, Pack(item.Color));
                            break;
                        case Kind.Glyph:
                            FillGlyph(buffer, w, h, S(item.A), D(item.B), D(item.C), item);
                            break;
                        default:
                            float k = region.AxisX.magnitude * Samples;
                            FillShadow(buffer, w, h, S(item.A), item.B.x * k, item.B.y * k, item.Color);
                            break;
                    }
                }
                for (int y = 0; y < rows; y++)
                    for (int x = 0; x < px.width; x++)
                    {
                        int r = 0, g = 0, b = 0;
                        for (int sy = 0; sy < Samples; sy++)
                        {
                            int at = (y * Samples + sy) * w + x * Samples;
                            for (int sx = 0; sx < Samples; sx++)
                            {
                                uint c = buffer[at + sx];
                                r += (int)(c & 255); g += (int)((c >> 8) & 255); b += (int)((c >> 16) & 255);
                            }
                        }
                        // Grano del papel en metros del cuadro: igual en la cara y en los parches, sin costura.
                        Vector2 d = new Vector2(px.x + x + 0.5f, y0 + y + 0.5f) - region.Origin;
                        var board = new Vector2((d.x * region.AxisY.y - d.y * region.AxisY.x) / det, (d.y * region.AxisX.x - d.x * region.AxisX.y) / det);
                        float m = (grain != null ? grain(board) : 1f) / (Samples * Samples);
                        int o = ((y0 + y) * size + px.x + x) * 3;
                        rgb[o] = ToByte(r * m); rgb[o + 1] = ToByte(g * m); rgb[o + 2] = ToByte(b * m);
                    }
            });
        }

        private static byte ToByte(float v) => (byte)Math.Min(255, Math.Max(0, (int)(v + 0.5f)));

        private static uint Pack(Color c) => ToByte(c.r * 255f) | (uint)ToByte(c.g * 255f) << 8 | (uint)ToByte(c.b * 255f) << 16;

        private static void FillPolygon(uint[] buffer, int w, int h, Vector2[] p, int n, uint color)
        {
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < n; i++) { min = Math.Min(min, p[i].y); max = Math.Max(max, p[i].y); }
            int from = Math.Max(0, (int)Math.Ceiling(min - 0.5f)), to = Math.Min(h - 1, (int)Math.Floor(max - 0.5f));
            for (int y = from; y <= to; y++)
            {
                float cy = y + 0.5f, left = float.MaxValue, right = float.MinValue;
                for (int i = 0; i < n; i++)
                {
                    Vector2 a = p[i], b = p[i + 1 < n ? i + 1 : 0];
                    if (a.y > cy == b.y > cy) continue;
                    float x = a.x + (b.x - a.x) * ((cy - a.y) / (b.y - a.y));
                    left = Math.Min(left, x); right = Math.Max(right, x);
                }
                if (left > right) continue;
                int x0 = Math.Max(0, (int)Math.Ceiling(left - 0.5f)), x1 = Math.Min(w - 1, (int)Math.Ceiling(right - 0.5f) - 1);
                for (int x = x0, at = y * w + x0; x <= x1; x++, at++) buffer[at] = color;
            }
        }

        private void FillGlyph(uint[] buffer, int w, int h, Vector2 o, Vector2 u, Vector2 v, in Item item)
        {
            float det = u.x * v.y - u.y * v.x;
            if (Math.Abs(det) < 1e-6f) return;
            float minX = o.x + Math.Min(0f, u.x) + Math.Min(0f, v.x), maxX = o.x + Math.Max(0f, u.x) + Math.Max(0f, v.x);
            float minY = o.y + Math.Min(0f, u.y) + Math.Min(0f, v.y), maxY = o.y + Math.Max(0f, u.y) + Math.Max(0f, v.y);
            int x0 = Math.Max(0, (int)minX), x1 = Math.Min(w - 1, (int)maxX), y0 = Math.Max(0, (int)minY), y1 = Math.Min(h - 1, (int)maxY);
            uint color = Pack(item.Color);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - o.x, dy = y + 0.5f - o.y;
                    float s = (dx * v.y - dy * v.x) / det, t = (dy * u.x - dx * u.y) / det;
                    if (s < 0f || s > 1f || t < 0f || t > 1f) continue;
                    if (font.Sample(item.U + s * item.W, item.V + t * item.H) >= item.Threshold) buffer[y * w + x] = color;
                }
        }

        private static void FillShadow(uint[] buffer, int w, int h, Vector2 c, float inner, float outer, Color color)
        {
            int x0 = Math.Max(0, (int)(c.x - outer)), x1 = Math.Min(w - 1, (int)(c.x + outer)), y0 = Math.Max(0, (int)(c.y - outer)), y1 = Math.Min(h - 1, (int)(c.y + outer));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - c.x, dy = y + 0.5f - c.y, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d >= outer) continue;
                    float t = d <= inner ? 1f : (outer - d) / (outer - inner);
                    float a = color.a * t * t * (3f - 2f * t);
                    uint p = buffer[y * w + x];
                    buffer[y * w + x] = Pack(new Color(
                        Mathf.Lerp((p & 255) / 255f, color.r, a), Mathf.Lerp(((p >> 8) & 255) / 255f, color.g, a), Mathf.Lerp(((p >> 16) & 255) / 255f, color.b, a)));
                }
        }

        // ---------------------------------------------------------------- PNG

        /// <summary>PNG RGB de 8 bits de una imagen cuadrada con la fila 0 abajo.</summary>
        public static byte[] EncodePng(byte[] rgb, int size)
        {
            int stride = size * 3;
            var raw = new byte[(stride + 1) * size];
            Parallel.For(0, size, new ParallelOptions { MaxDegreeOfParallelism = 3 }, row =>
            {
                int at = (size - 1 - row) * stride, up = row > 0 ? at + stride : -1, o = row * (stride + 1);
                raw[o] = 4;   // Paeth
                for (int i = 0; i < stride; i++)
                {
                    int a = i >= 3 ? rgb[at + i - 3] : 0, b = up >= 0 ? rgb[up + i] : 0, c = i >= 3 && up >= 0 ? rgb[up + i - 3] : 0;
                    int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
                    raw[o + 1 + i] = (byte)(rgb[at + i] - (pa <= pb && pa <= pc ? a : pb <= pc ? b : c));
                }
            });
            var file = new MemoryStream();
            file.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
            var head = new byte[13];
            BigEndian(head, 0, (uint)size); BigEndian(head, 4, (uint)size);
            head[8] = 8; head[9] = 2;
            Chunk(file, "IHDR", head);
            var data = new MemoryStream();
            data.WriteByte(0x78); data.WriteByte(0xDA);
            using (var deflate = new DeflateStream(data, System.IO.Compression.CompressionLevel.Optimal, true)) deflate.Write(raw, 0, raw.Length);
            uint s1 = 1, s2 = 0;
            foreach (byte x in raw) { s1 = (s1 + x) % 65521; s2 = (s2 + s1) % 65521; }
            var adler = new byte[4];
            BigEndian(adler, 0, s2 << 16 | s1);
            data.Write(adler, 0, 4);
            Chunk(file, "IDAT", data.ToArray());
            Chunk(file, "IEND", new byte[0]);
            return file.ToArray();
        }

        private static void BigEndian(byte[] into, int at, uint v)
        {
            into[at] = (byte)(v >> 24); into[at + 1] = (byte)(v >> 16); into[at + 2] = (byte)(v >> 8); into[at + 3] = (byte)v;
        }

        private static void Chunk(Stream file, string type, byte[] data)
        {
            var body = new byte[4 + data.Length];
            for (int i = 0; i < 4; i++) body[i] = (byte)type[i];
            Buffer.BlockCopy(data, 0, body, 4, data.Length);
            uint crc = 0xFFFFFFFF;
            foreach (byte x in body)
            {
                crc ^= x;
                for (int k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xEDB88320 ^ (crc >> 1) : crc >> 1;
            }
            var four = new byte[4];
            BigEndian(four, 0, (uint)data.Length); file.Write(four, 0, 4);
            file.Write(body, 0, body.Length);
            BigEndian(four, 0, ~crc); file.Write(four, 0, 4);
        }
    }
}

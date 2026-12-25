using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using SpellSimulator.Rendering;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Dibujo del mapa del valle en una sola textura (mapa31, tex_mapa_valle.png): pergamino, tinta, sellos numerados, portales,
    /// leyenda y títulos, que antes eran miles de triángulos y 58 textos por tablero. El reparto es el de <see cref="MapBoardAtlas"/>:
    /// la cara entera, la leyenda con las filas encendidas y un parche «Estás aquí» por tablero. Mismas medidas, colores y capas que
    /// la malla que reemplaza; el relieve de los sellos queda pintado (canto con luz desde arriba y una sombra corta).
    /// Sin llamadas al motor: la escribe el Build (MapTowerMap) y también Tools/Offline/mapa_textura.mjs, sin abrir Unity.
    /// </summary>
    public static class MapBoardPaint
    {
        /// <summary>Una zona o un portal, con su color y (los portales) su código de glifos.</summary>
        public sealed class Entry
        {
            public string Name = "";
            public Vector2 World;
            public Color Color;
            public List<List<List<Vector2>>> Code = new List<List<List<Vector2>>>();
        }

        private const float ColumnX = MapProjection.ColumnX, ColumnWidth = MapProjection.ColumnWidth;

        /// <summary>Cinta del título: centro Y y alto.</summary>
        private const float RibbonY = 0.452f, RibbonHeight = 0.058f, RibbonDepth = 0.003f;

        private const float TitleFontSize = 0.34f, NumberFontSize = 0.22f, HereFontSize = 0.17f;
        private const float LegendFontSize = 0.259f, LegendChipFontSize = 0.174f, LegendHeaderFontSize = 0.248f;

        // Capas de la pintura (z del frente de cada capa, desde la cara del pergamino hacia la habitación).
        private const float EdgeFront = 0.0016f, FrameLineFront = 0.003f, WashValley = 0.003f, WashHill = 0.004f, WashWater = 0.005f;
        private const float InkFlat = 0.007f, InkFront = 0.008f, AccentFront = 0.009f, HereFront = 0.010f;

        /// <summary>Separación (m) de la línea de adentro del recuadro al área del mapa.</summary>
        private const float FrameLineInner = 0.006f;

        /// <summary>Ancho de las líneas de tinta (m) y del trazo de los glifos en el mapa y en la leyenda.</summary>
        private const float InkLine = 0.0022f, GlyphLineMap = 0.0026f, GlyphLineLegend = 0.0022f;

        // Paleta: pergamino, tinta sepia, lavados de acuarela, lacre, dorado y rojo.
        private static readonly Color Parchment = new Color(0.94f, 0.87f, 0.70f);
        private static readonly Color ParchmentAged = new Color(0.86f, 0.74f, 0.52f);
        private static readonly Color Burnt = new Color(0.56f, 0.38f, 0.21f);
        public static readonly Color Ink = new Color(0.2f, 0.13f, 0.07f);
        private static readonly Color InkSoft = new Color(0.42f, 0.3f, 0.18f);
        private static readonly Color MountainShade = new Color(0.74f, 0.62f, 0.46f);
        private static readonly Color ValleyWash = new Color(0.79f, 0.83f, 0.6f);
        private static readonly Color HillWash = new Color(0.84f, 0.82f, 0.6f);
        private static readonly Color WaterWash = new Color(0.62f, 0.77f, 0.84f);
        private static readonly Color WaterInk = new Color(0.2f, 0.36f, 0.5f);
        private static readonly Color Forest = new Color(0.4f, 0.5f, 0.3f);
        private static readonly Color PathInk = new Color(0.47f, 0.32f, 0.17f);
        private static readonly Color Gold = new Color(0.86f, 0.68f, 0.3f);
        private static readonly Color GoldInk = new Color(0.52f, 0.37f, 0.12f);
        private static readonly Color Roundel = new Color(0.17f, 0.12f, 0.08f);
        private static readonly Color Red = new Color(0.66f, 0.13f, 0.1f);
        private static readonly Color RibbonColor = new Color(0.6f, 0.17f, 0.13f);
        private static readonly Color RibbonDark = new Color(0.42f, 0.11f, 0.09f);
        private static readonly Color LegendBar = new Color(0.95f, 0.8f, 0.42f);
        private static readonly Color Light = new Color(0.97f, 0.94f, 0.86f);
        /// <summary>Aro del marcador apuntado: el crema del contorno de lo que se apunta (AimOutline).</summary>
        private static readonly Color Cream = new Color(1f, 0.93f, 0.76f);
        private static readonly Color SealShadow = new Color(0.2f, 0.13f, 0.08f, 0.42f);

        /// <summary>Pinta la textura entera (RGB, fila 0 abajo) de lado <see cref="MapBoardAtlas.Size"/>.</summary>
        public static byte[] Render(Entry[] zones, Entry[] portals, MapBoardSite[] sites, SdfFontSheet font)
        {
            const int size = MapBoardAtlas.Size;
            var rgb = new byte[size * size * 3];
            Color fill = Lit(Parchment);
            for (int i = 0; i < size * size; i++)
            {
                rgb[i * 3] = (byte)(fill.r * 255f); rgb[i * 3 + 1] = (byte)(fill.g * 255f); rgb[i * 3 + 2] = (byte)(fill.b * 255f);
            }

            var face = new FlatPainter(font);
            PaintFace(face, zones, portals);
            PaintLegend(face, zones, portals, false);
            face.Render(rgb, size, MapBoardAtlas.Face(), Lit(Burnt), Grain);

            var lit = new FlatPainter(font);
            PaintLegend(lit, zones, portals, true);
            lit.Render(rgb, size, MapBoardAtlas.LitLegend(), Lit(Parchment), Grain);

            for (int i = 0; i < sites.Length && i < MapBoardAtlas.MaxPatches; i++)
            {
                Vector2 here = MapProjection.WorldToTable(sites[i].Viewer.x, sites[i].Viewer.y);
                var patch = new FlatPainter(font);
                PaintFace(patch, zones, portals);
                PaintHere(patch, here);
                patch.Render(rgb, size, MapBoardAtlas.Patch(i, here), Lit(Burnt), Grain);
            }

            RectInt s = MapBoardAtlas.Swatch;
            for (int y = s.y; y < s.yMax; y++)
                for (int x = s.x; x < s.xMax; x++)
                {
                    int o = (y * size + x) * 3;
                    rgb[o] = (byte)(Cream.r * 255f); rgb[o + 1] = (byte)(Cream.g * 255f); rgb[o + 2] = (byte)(Cream.b * 255f);
                }
            return rgb;
        }

        /// <summary>Código que decide cómo queda el dibujo: si cambia alguno, la textura se vuelve a pintar.</summary>
        private static readonly string[] Sources =
        {
            "Assets/_Project/Editor/Map/MapBoardPaint.cs", "Assets/_Project/Editor/Map/FlatPainter.cs", "Assets/_Project/Editor/Map/SdfFontSheet.cs",
            "Assets/_Project/Scripts/World/Map/MapBoardAtlas.cs", "Assets/_Project/Scripts/World/Map/MapProjection.cs", "Assets/_Project/Scripts/World/Map/ValleyShape.cs",
        };

        /// <summary>
        /// Firma de lo que se dibuja (nombres, colores, posiciones a 1 cm, glifos y el código que pinta). Se guarda en el .meta de la
        /// textura: con la misma firma, el Build no la repinta.
        /// </summary>
        public static string Signature(Entry[] zones, Entry[] portals, MapBoardSite[] sites, string projectRoot)
        {
            var text = new StringBuilder();
            void Number(float v) => text.Append(v.ToString("F2", CultureInfo.InvariantCulture)).Append(';');
            foreach (Entry[] list in new[] { zones, portals })
                foreach (Entry e in list)
                {
                    text.Append(e.Name).Append(';');
                    Number(e.World.x); Number(e.World.y);
                    Number(e.Color.r); Number(e.Color.g); Number(e.Color.b);
                    foreach (var glyph in e.Code) foreach (var stroke in glyph) foreach (Vector2 p in stroke) { Number(p.x); Number(p.y); }
                }
            foreach (MapBoardSite site in sites) { Number(site.Viewer.x); Number(site.Viewer.y); }
            foreach (string source in Sources) text.Append(File.ReadAllText(Path.Combine(projectRoot, source)).Replace("\r", ""));
            ulong hash = 14695981039346656037UL;   // FNV-1a
            foreach (char c in text.ToString()) hash = unchecked((hash ^ c) * 1099511628211UL);
            return "mapa31-" + hash.ToString("x16");
        }

        // ---------------------------------------------------------------- color

        /// <summary>
        /// Color de vértice → color de textura: la textura no pasa por el detalle triplanar del shader, así que lleva adentro lo que
        /// ese detalle oscurecía en promedio (medias de tex_detail_*.png con la fuerza 0,85 del material).
        /// </summary>
        private static Color Lit(Color c)
        {
            float mean;
            switch (DetailClassifier.Classify(c))
            {
                case DetailClassifier.Wood: mean = 0.838f; break;
                case DetailClassifier.Plaster: mean = 0.877f; break;
                case DetailClassifier.Stone: mean = 0.848f; break;
                case DetailClassifier.Cloth: mean = 0.867f; break;
                case DetailClassifier.Metal: mean = 0.858f; break;
                case DetailClassifier.Paper: mean = 0.916f; break;
                default: mean = 1f; break;
            }
            float k = Mathf.Lerp(1f, mean, 0.85f);
            return new Color(c.r * k, c.g * k, c.b * k, c.a);
        }

        /// <summary>Color de un texto de TextMeshPro (sin luz, sRGB) escrito en una textura lineal.</summary>
        private static Color TextColor(Color c) => new Color(ToLinear(c.r), ToLinear(c.g), ToLinear(c.b));

        private static float ToLinear(float v) => v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);

        /// <summary>Texto claro sobre colores oscuros y oscuro sobre claros.</summary>
        private static Color ContrastText(Color c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b > 0.6f ? Ink : Light;

        /// <summary>Grano del pergamino: manchas suaves de ~4 cm y fibra de ~3 mm, ±4 % en total.</summary>
        private static float Grain(Vector2 p) => 1f + 0.05f * (Noise(p * 26f, 3) - 0.5f) + 0.035f * (Noise(p * 340f, 11) - 0.5f);

        private static float Noise(Vector2 p, int seed)
        {
            int x = (int)Math.Floor(p.x), y = (int)Math.Floor(p.y);
            float fx = p.x - x, fy = p.y - y;
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(Hash(x, y, seed), Hash(x + 1, y, seed), fx), Mathf.Lerp(Hash(x, y + 1, seed), Hash(x + 1, y + 1, seed), fx), fy);
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 974634777);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        // ---------------------------------------------------------------- cara

        private static void PaintFace(FlatPainter b, Entry[] zones, Entry[] portals)
        {
            const float fz = MapProjection.FaceZ;
            b.Tone = Lit;
            b.Rect(Vector2.zero, new Vector2(MapBoardAtlas.HalfWidth, MapBoardAtlas.HalfHeight) * 2f, fz, Parchment);
            AgedEdge(b, MapBoardAtlas.HalfWidth, MapBoardAtlas.HalfHeight, fz);
            FrameLines(b, fz);
            Ribbon(b, fz);
            PaintValley(b, fz, zones, portals);

            for (int i = 0; i < zones.Length; i++)
            {
                Vector2 at = MapProjection.WorldToTable(zones[i].World.x, zones[i].World.y);
                Seal(b, at, zones[i].Color, MapProjection.MarkerRadius, fz - MapProjection.MarkerDepth, 14);
                b.Text((i + 1).ToString(), at, NumberFontSize, fz - MapProjection.MarkerDepth - MapProjection.TextLift, TextColor(ContrastText(zones[i].Color)), FlatPainter.Align.Center, bold: true);
            }
            foreach (Entry portal in portals)
                PortalRoundel(b, MapProjection.PortalToTable(portal.World.x, portal.World.y), portal.Code, fz - MapProjection.MarkerDepth + 0.004f);

            Vector2 compass = CompassAt();
            float textZ = fz - MapProjection.PaintTop - MapProjection.TextLift;
            b.Text("N", compass + new Vector2(0f, CompassRadius + 0.016f), HereFontSize, textZ, TextColor(Ink), FlatPainter.Align.Center, bold: true);
            b.Text("El Valle", new Vector2(ColumnX, RibbonY), TitleFontSize, fz - RibbonDepth - MapProjection.TextLift, TextColor(Light), FlatPainter.Align.Center, bold: true);
        }

        /// <summary>«Estás aquí»: cruz roja y rótulo donde se para quien lee.</summary>
        private static void PaintHere(FlatPainter b, Vector2 here)
        {
            const float fz = MapProjection.FaceZ, z = fz - HereFront, arm = 0.011f, w = 0.0042f;
            b.Line(here + new Vector2(-arm, -arm), here + new Vector2(arm, arm), w, z, Red);
            b.Line(here + new Vector2(-arm, arm), here + new Vector2(arm, -arm), w, z, Red);
            b.Text("Estás aquí", MapBoardAtlas.HereLabel(here), HereFontSize, fz - MapProjection.PaintTop - MapProjection.TextLift, TextColor(Red), FlatPainter.Align.Center, bold: true, italic: true);
        }

        /// <summary>
        /// Una fila por zona (sello con su número y el nombre), el título «Portales» y una fila por portal (su código de glifos y el
        /// nombre). Con <paramref name="lit"/>, todas las filas llevan la barra dorada: de ahí saca la capa la fila apuntada.
        /// </summary>
        private static void PaintLegend(FlatPainter b, Entry[] zones, Entry[] portals, bool lit)
        {
            const float fz = MapProjection.FaceZ;
            b.Tone = Lit;
            float rowH = MapProjection.LegendRowHeight(MapProjection.LegendRows(zones.Length, portals.Length));
            float k = rowH / MapProjection.LegendMaxRowHeight, glyph = rowH * 0.62f, glyphStep = glyph * 1.12f;
            float chipX = MapProjection.LegendChipX, chipZ = fz - MapProjection.LegendChipDepth, textZ = chipZ - MapProjection.TextLift;
            for (int e = 0; e < zones.Length + portals.Length; e++)
            {
                bool portal = e >= zones.Length;
                Entry entry = portal ? portals[e - zones.Length] : zones[e];
                float y = MapProjection.LegendRowCenterY(MapProjection.LegendRowOf(e, zones.Length), rowH), textLeft = MapProjection.LegendNameLeft;
                if (lit)
                {
                    const float accent = 0.006f;
                    b.Rect(new Vector2(ColumnX, y), new Vector2(ColumnWidth, rowH), fz - MapProjection.LegendBarDepth, LegendBar);
                    b.Rect(new Vector2(ColumnX - ColumnWidth * 0.5f + accent * 0.5f, y), new Vector2(accent, rowH), fz - MapProjection.LegendBarDepth - 0.001f, Red);
                }
                if (portal)
                {
                    float left = chipX - MapProjection.LegendChipRadius;
                    for (int i = 0; i < entry.Code.Count; i++)
                        InkGlyph(b, entry.Code[i], new Vector2(left + glyphStep * (i + 0.5f), y), glyph, chipZ, GlyphLineLegend, GoldInk);
                    if (entry.Code.Count == 0) b.Disc(new Vector2(left + glyphStep * 0.5f, y), glyph * 0.4f, 4, 0f, chipZ, GoldInk);
                    textLeft = left + Mathf.Max(1, entry.Code.Count) * glyphStep + 0.01f;
                }
                else
                {
                    Seal(b, new Vector2(chipX, y), entry.Color, MapProjection.LegendChipRadius, chipZ, 12);
                    b.Text((e + 1).ToString(), new Vector2(chipX, y), LegendChipFontSize * k, textZ, TextColor(ContrastText(entry.Color)), FlatPainter.Align.Center, bold: true);
                }
                b.Text(entry.Name, new Vector2(textLeft, y), LegendFontSize * k * (portal ? 0.92f : 1f), textZ, TextColor(Ink), FlatPainter.Align.Left, byShape: true);
            }
            if (portals.Length > 0)
                b.Text("Portales", new Vector2(ColumnX, MapProjection.LegendRowCenterY(zones.Length, rowH)), LegendHeaderFontSize * k, textZ, TextColor(Red),
                    FlatPainter.Align.Center, bold: true, italic: true, byShape: true);
        }

        // ---------------------------------------------------------------- marcadores

        /// <summary>Sello de lacre: borde oscuro, canto con luz desde arriba a la izquierda y disco del color de la zona, sobre una sombra corta.</summary>
        private static void Seal(FlatPainter b, Vector2 at, Color color, float radius, float z, int sides)
        {
            float k = radius / MapProjection.MarkerRadius;
            b.Shadow(at + new Vector2(0.0012f, -0.0022f) * k, radius, radius + 0.0075f * k, z + 0.0004f, SealShadow);
            Color rim = color * 0.62f; rim.a = 1f;
            b.Disc(at, radius + 0.0035f * k, sides, 0f, z + 0.0003f, rim);
            float turn = Mathf.PI / sides;
            for (int i = 0; i < sides; i++)
            {
                float a0 = turn + i * Mathf.PI * 2f / sides, a1 = a0 + Mathf.PI * 2f / sides, mid = (a0 + a1) * 0.5f;
                float light = 1f + 0.22f * Mathf.Cos(mid - Mathf.PI * 0.62f);
                b.Polygon(z + 0.0002f, new Color(Mathf.Min(1f, color.r * light), Mathf.Min(1f, color.g * light), Mathf.Min(1f, color.b * light)), at,
                    at + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radius, at + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * radius);
            }
            b.Disc(at, radius * 0.94f, sides, turn, z, color);
        }

        /// <summary>
        /// Símbolo de un portal en el mapa: medallón oscuro con aro dorado y el sigilo del portal (el mismo de sus anillos y de su
        /// escalón) en dorado encima. Sin código, un rombo dorado.
        /// </summary>
        private static void PortalRoundel(FlatPainter b, Vector2 at, List<List<List<Vector2>>> code, float z)
        {
            float r = MapProjection.PortalRadius + 0.004f;
            b.Shadow(at + new Vector2(0.001f, -0.002f), r + 0.001f, r + 0.0085f, z + 0.0004f, SealShadow);
            b.Disc(at, r + 0.0025f, 24, 0f, z + 0.0002f, Gold);
            b.Disc(at, r, 24, 0f, z, Roundel);
            if (code.Count > 0) InkGlyph(b, code[0], at, r * 1.45f, z - 0.0005f, GlyphLineMap, Gold);
            else b.Disc(at, r * 0.5f, 4, 0f, z - 0.001f, Gold);
        }

        // ---------------------------------------------------------------- pergamino y valle

        /// <summary>Borde del pergamino oscurecido: una banda quemada al filo y otra envejecida hacia adentro.</summary>
        private static void AgedEdge(FlatPainter b, float hw, float hh, float fz)
        {
            const float burnt = MapProjection.BurntEdge, aged = MapProjection.AgedEdge;
            Band(b, hw, hh, burnt, fz - EdgeFront, Burnt);
            Band(b, hw - burnt, hh - burnt, aged, fz - EdgeFront, ParchmentAged);
        }

        /// <summary>Marco rectangular hueco de ancho <paramref name="w"/>, por dentro del rectángulo ±hw × ±hh.</summary>
        private static void Band(FlatPainter b, float hw, float hh, float w, float z, Color color)
        {
            b.Rect(new Vector2(0f, hh - w * 0.5f), new Vector2(hw * 2f, w), z, color);
            b.Rect(new Vector2(0f, -hh + w * 0.5f), new Vector2(hw * 2f, w), z, color);
            b.Rect(new Vector2(-hw + w * 0.5f, 0f), new Vector2(w, hh * 2f - 2f * w), z, color);
            b.Rect(new Vector2(hw - w * 0.5f, 0f), new Vector2(w, hh * 2f - 2f * w), z, color);
        }

        /// <summary>Recuadro doble de tinta alrededor del mapa, doble filete entre el mapa y la columna y filete bajo lo apuntado.</summary>
        private static void FrameLines(FlatPainter b, float fz)
        {
            Vector2 c = MapProjection.TableCenter;
            float half = MapProjection.TableSide * 0.5f;
            float z = fz - FrameLineFront;
            foreach (float off in new[] { FrameLineInner, 0.012f })
            {
                float w = off == FrameLineInner ? InkLine * 0.7f : InkLine * 1.4f, s = half + off;
                Line(b, c + new Vector2(-s, s), c + new Vector2(s, s), w, z, Ink);
                Line(b, c + new Vector2(-s, -s), c + new Vector2(s, -s), w, z, Ink);
                Line(b, c + new Vector2(-s, -s + w * 0.5f), c + new Vector2(-s, s - w * 0.5f), w, z, Ink);
                Line(b, c + new Vector2(s, -s + w * 0.5f), c + new Vector2(s, s - w * 0.5f), w, z, Ink);
            }
            float x = c.x + half + 0.021f;
            Line(b, new Vector2(x, -half), new Vector2(x, half), InkLine * 0.7f, z, Ink);
            Line(b, new Vector2(x + 0.005f, -half), new Vector2(x + 0.005f, half), InkLine * 0.7f, z, Ink);
            // Filete con un rombito al medio, entre lo apuntado y la leyenda.
            float ry = MapProjection.LegendTop + 0.01f, rw = ColumnWidth * 0.42f;
            Line(b, new Vector2(ColumnX - rw, ry), new Vector2(ColumnX - 0.012f, ry), InkLine * 0.7f, z, Ink);
            Line(b, new Vector2(ColumnX + 0.012f, ry), new Vector2(ColumnX + rw, ry), InkLine * 0.7f, z, Ink);
            Flat(b, new Vector2(ColumnX - 0.008f, ry), new Vector2(ColumnX, ry + 0.005f), new Vector2(ColumnX + 0.008f, ry), fz - FrameLineFront, Ink);
            Flat(b, new Vector2(ColumnX - 0.008f, ry), new Vector2(ColumnX + 0.008f, ry), new Vector2(ColumnX, ry - 0.005f), fz - FrameLineFront, Ink);
        }

        /// <summary>Cinta del título arriba de la columna: banda roja con las puntas plegadas detrás.</summary>
        private static void Ribbon(FlatPainter b, float fz)
        {
            float w = ColumnWidth * 0.82f, h = RibbonHeight;
            b.Rect(new Vector2(ColumnX, RibbonY), new Vector2(w, h), fz - RibbonDepth, RibbonColor);
            foreach (float sx in new[] { -1f, 1f })
            {
                // Punta: un poco más abajo y detrás de la banda, con la muesca en V hecha con dos triángulos.
                float x0 = ColumnX + sx * (w * 0.5f - 0.01f), x1 = ColumnX + sx * (w * 0.5f + 0.035f);
                float top = RibbonY + h * 0.32f, bottom = RibbonY - h * 0.68f, mid = (top + bottom) * 0.5f, zt = fz - RibbonDepth * 0.4f;
                Flat(b, new Vector2(x0, top), new Vector2(x1, top), new Vector2(x1 - sx * 0.016f, mid), zt, RibbonDark);
                Flat(b, new Vector2(x0, top), new Vector2(x1 - sx * 0.016f, mid), new Vector2(x0, bottom), zt, RibbonDark);
                Flat(b, new Vector2(x0, bottom), new Vector2(x1 - sx * 0.016f, mid), new Vector2(x1, bottom), zt, RibbonDark);
            }
        }

        /// <summary>
        /// Pintura del valle: lavados (pradera, loma, lago y arroyo) con contorno de tinta, montañas sombreadas, bosques,
        /// caminos punteados y la rosa de los vientos. Todo de frente hacia −Z y en capas separadas.
        /// </summary>
        private static void PaintValley(FlatPainter b, float fz, Entry[] zones, Entry[] portals)
        {
            float s = MapProjection.Scale;
            Vector2 valley = MapProjection.WorldToTable(0f, 0f);
            float rValley = ValleyShape.PlayableRadius * s;
            Vector2 compass = CompassAt();

            // Lavados.
            Ellipse(b, valley, Vector2.one * rValley, fz - WashValley, ValleyWash, 64, 0.004f);
            Vector2 hill = MapProjection.WorldToTable(ValleyShape.TowerCenter.x, ValleyShape.TowerCenter.y);
            Ellipse(b, hill, Vector2.one * ValleyShape.HillRadius * s, fz - WashHill, HillWash, 32, 0f);
            Vector2 lake = MapProjection.WorldToTable(ValleyShape.LakeCenter.x, ValleyShape.LakeCenter.y);
            Ellipse(b, lake, ValleyShape.LakeRadii * s, fz - WashWater, WaterWash, 40, 0f);
            Strip(b, ValleyShape.FallFoot, ValleyShape.RiverEnd, ValleyShape.RiverHalfWidth * 2f * s, fz - WashWater, WaterWash);

            // Contornos de tinta (solo lo que cae dentro del recuadro) y olas en el lago.
            float inkZ = fz - InkFront;
            Ring(b, valley, Vector2.one * rValley, 72, InkLine, inkZ, InkSoft);
            Ring(b, hill, Vector2.one * ValleyShape.HillRadius * s, 36, InkLine * 0.7f, inkZ, InkSoft);
            Ring(b, lake, ValleyShape.LakeRadii * s, 44, InkLine, inkZ, WaterInk);
            for (int i = 0; i < 3; i++)
            {
                Vector2 w = lake + new Vector2((i - 1) * 0.03f, (i % 2 == 0 ? 0.012f : -0.012f));
                Line(b, w + new Vector2(-0.009f, 0f), w + new Vector2(-0.003f, 0.003f), InkLine * 0.6f, inkZ, WaterInk);
                Line(b, w + new Vector2(-0.003f, 0.003f), w + new Vector2(0.003f, 0f), InkLine * 0.6f, inkZ, WaterInk);
                Line(b, w + new Vector2(0.003f, 0f), w + new Vector2(0.009f, 0.003f), InkLine * 0.6f, inkZ, WaterInk);
            }

            // Montañas sombreadas en el borde (fuera del valle y lejos de la rosa).
            Vector2 c = MapProjection.TableCenter;
            float side = MapProjection.TableSide;
            const float step = 0.062f;
            int n = 0;
            for (float x = c.x - side * 0.5f + 0.04f; x <= c.x + side * 0.5f - 0.04f; x += step)
                for (float y = c.y - side * 0.5f + 0.03f; y <= c.y + side * 0.5f - 0.06f; y += step, n++)
                {
                    var p = new Vector2(x + ((n * 7) % 5 - 2) * 0.004f, y + ((n * 3) % 4 - 1.5f) * 0.004f);
                    if (Vector2.Distance(p, valley) < rValley + 0.03f || Vector2.Distance(p, compass) < CompassRadius + 0.05f) continue;
                    Mountain(b, p, 0.9f + (n % 3) * 0.12f, fz);
                }

            // Bosques: arbolitos donde crecen árboles de verdad, sin tapar sellos ni portales.
            var avoid = new List<Vector2>();
            foreach (Entry z in zones) avoid.Add(MapProjection.WorldToTable(z.World.x, z.World.y));
            foreach (Entry z in portals) avoid.Add(MapProjection.PortalToTable(z.World.x, z.World.y));
            int t = 0;
            for (float wx = -ValleyShape.PlayableRadius; wx <= ValleyShape.PlayableRadius; wx += 6.5f)
                for (float wz = -ValleyShape.PlayableRadius; wz <= ValleyShape.PlayableRadius; wz += 6.5f, t++)
                {
                    float jx = wx + ((t * 13) % 7 - 3) * 0.6f, jz = wz + ((t * 5) % 7 - 3) * 0.6f;
                    if (t % 4 != 0 || !ValleyShape.CanPlantTree(jx, jz)) continue;   // entrega: un cuarto de los arbolitos (estaba recargado)
                    Vector2 p = MapProjection.WorldToTable(jx, jz);
                    if (!MapProjection.InsideTable(p, 0.012f) || Near(p, avoid, MapProjection.MarkerRadius + 0.016f)) continue;
                    Tree(b, p, fz);
                }

            // Caminos punteados.
            foreach (Vector2[] path in ValleyShape.Paths)
                for (int i = 0; i + 1 < path.Length; i++)
                    Dashed(b, path[i], path[i + 1], fz);

            Compass(b, compass, fz);
        }

        private static bool Near(Vector2 p, List<Vector2> points, float distance)
        {
            foreach (Vector2 q in points) if ((p - q).sqrMagnitude < distance * distance) return true;
            return false;
        }

        /// <summary>Montaña de grabado: ladera izquierda sombreada, contorno de tinta y dos rayas de sombreado.</summary>
        private static void Mountain(FlatPainter b, Vector2 p, float k, float fz)
        {
            float w = 0.026f * k, h = 0.036f * k;
            Vector2 top = p + new Vector2(0f, h), left = p + new Vector2(-w, 0f), right = p + new Vector2(w, 0f), foot = p + new Vector2(w * 0.1f, 0f);
            Flat(b, left, top, foot, fz - InkFlat, MountainShade);
            float z = fz - InkFront;
            Line(b, left, top, InkLine * 0.8f, z, Ink);
            Line(b, top, right, InkLine * 0.8f, z, Ink);
            Line(b, left + new Vector2(w * 0.35f, h * 0.12f), left + new Vector2(w * 0.55f, h * 0.45f), InkLine * 0.5f, z, InkSoft);
            Line(b, left + new Vector2(w * 0.65f, h * 0.1f), left + new Vector2(w * 0.8f, h * 0.38f), InkLine * 0.5f, z, InkSoft);
        }

        /// <summary>Arbolito: copa redonda y tronco de tinta.</summary>
        private static void Tree(FlatPainter b, Vector2 p, float fz)
        {
            Line(b, p + new Vector2(0f, -0.007f), p, InkLine * 0.6f, fz - InkFront, Ink);
            Ellipse(b, p + new Vector2(0f, 0.002f), new Vector2(0.0058f, 0.0062f), fz - InkFlat, Forest, 10, 0f);
        }

        /// <summary>Tramo de camino punteado (rayitas de tinta), recortado al recuadro.</summary>
        private static void Dashed(FlatPainter b, Vector2 worldFrom, Vector2 worldTo, float fz)
        {
            const float dash = 0.008f, gap = 0.0055f;
            Vector2 a = MapProjection.WorldToTable(worldFrom.x, worldFrom.y), c = MapProjection.WorldToTable(worldTo.x, worldTo.y);
            float length = Vector2.Distance(a, c);
            if (length < 1e-5f) return;
            Vector2 dir = (c - a) / length;
            float z = fz - InkFront;
            for (float d = 0f; d < length; d += dash + gap)
            {
                Vector2 p0 = a + dir * d, p1 = a + dir * Mathf.Min(length, d + dash);
                if (!MapProjection.InsideTable(p0, 0.004f) || !MapProjection.InsideTable(p1, 0.004f)) continue;
                Line(b, p0, p1, InkLine * 1.2f, z, PathInk);
            }
        }

        private const float CompassRadius = 0.034f;

        /// <summary>Rosa de los vientos de 8 puntas (la del norte en rojo) con un aro de tinta.</summary>
        private static void Compass(FlatPainter b, Vector2 c, float fz)
        {
            float z = fz - AccentFront;
            Ring(b, c, Vector2.one * CompassRadius * 0.62f, 32, InkLine * 0.6f, fz - InkFront, Ink);
            for (int i = 0; i < 8; i++)
            {
                float a = (90f - i * 45f) * Mathf.Deg2Rad;
                bool main = i % 2 == 0;
                float len = main ? CompassRadius : CompassRadius * 0.55f, wid = main ? 0.0075f : 0.005f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), perp = new Vector2(-dir.y, dir.x);
                Vector2 tip = c + dir * len;
                Color dark = i == 0 ? Red : Ink, light = i == 0 ? new Color(0.85f, 0.4f, 0.32f) : Light;
                float zi = main ? z : z;   // las puntas cortas quedan detrás de las largas
                Flat(b, c, tip, c + perp * wid, zi, dark);
                Flat(b, c, c - perp * wid, tip, zi, light);
            }
        }

        // ---------------------------------------------------------------- primitivas de dibujo

        /// <summary>
        /// Glifo de tinta: plantilla en [0, 1] (Y arriba) centrada en <paramref name="center"/>, de lado <paramref name="size"/>, con
        /// trazos de <paramref name="line"/> m. Sin espejar: el cuadro se mira desde −Z, con +X a la derecha.
        /// </summary>
        private static void InkGlyph(FlatPainter b, List<List<Vector2>> strokes, Vector2 center, float size, float z, float line, Color color)
        {
            float minSegment = size * 0.07f;
            foreach (List<Vector2> stroke in strokes)
            {
                if (stroke == null || stroke.Count == 0) continue;
                Vector2 prev = center + (stroke[0] - new Vector2(0.5f, 0.5f)) * size;
                if (stroke.Count == 1)
                {
                    b.Rect(prev, Vector2.one * (line * 1.6f), z, color);
                    continue;
                }
                for (int i = 1; i < stroke.Count; i++)
                {
                    Vector2 p = center + (stroke[i] - new Vector2(0.5f, 0.5f)) * size;
                    if ((p - prev).magnitude < minSegment && i < stroke.Count - 1) continue;
                    b.Line(prev, p, line, z, color);
                    prev = p;
                }
            }
        }

        private static void Line(FlatPainter b, Vector2 a, Vector2 c, float width, float z, Color color) => b.Line(a, c, width, z, color);

        private static void Flat(FlatPainter b, Vector2 p0, Vector2 p1, Vector2 p2, float z, Color color) => b.Polygon(z, color, p0, p1, p2);

        /// <summary>Elipse; con clampMargin > 0 se recorta al área del mapa.</summary>
        private static void Ellipse(FlatPainter b, Vector2 center, Vector2 radii, float z, Color color, int sides, float clampMargin)
        {
            var corners = new Vector2[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                corners[i] = center + new Vector2(Mathf.Cos(a) * radii.x, Mathf.Sin(a) * radii.y);
                if (clampMargin > 0f) corners[i] = MapProjection.ClampToTable(corners[i], clampMargin);
            }
            // Por gajos, como la malla: recortada deja de ser convexa cerca de las esquinas.
            for (int i = 0; i < sides; i++) b.Polygon(z, color, center, corners[i], corners[(i + 1) % sides]);
        }

        /// <summary>Contorno de una elipse en tinta; los tramos que salen del recuadro no se dibujan.</summary>
        private static void Ring(FlatPainter b, Vector2 center, Vector2 radii, int sides, float width, float z, Color color)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector2 p0 = center + new Vector2(Mathf.Cos(a0) * radii.x, Mathf.Sin(a0) * radii.y);
                Vector2 p1 = center + new Vector2(Mathf.Cos(a1) * radii.x, Mathf.Sin(a1) * radii.y);
                if (!MapProjection.InsideTable(p0, 0.003f) || !MapProjection.InsideTable(p1, 0.003f)) continue;
                b.Line(p0, p1, width, z, color);
            }
        }

        /// <summary>
        /// Arroyo: tira que entra desde afuera del mapa por <paramref name="worldFrom"/> y termina en <paramref name="worldTo"/>, cortada en
        /// la línea de adentro del recuadro.
        /// </summary>
        private static void Strip(FlatPainter b, Vector2 worldFrom, Vector2 worldTo, float width, float z, Color color)
        {
            Vector2 from = MapProjection.ClampToTable(MapProjection.WorldToTable(worldFrom.x, worldFrom.y), 0.004f);
            Vector2 to = MapProjection.ClampToTable(MapProjection.WorldToTable(worldTo.x, worldTo.y), 0.004f);
            Vector2 along = (to - from).normalized, side = new Vector2(-along.y, along.x) * (width * 0.5f);
            from -= along * (width * 2f);   // cruza la línea con las dos esquinas: el corte queda recto
            to += along * (width * 0.5f);
            Vector2[] cut = ClipToSquare(new[] { from - side, to - side, to + side, from + side }, MapProjection.TableCenter,
                MapProjection.TableSide * 0.5f + FrameLineInner - InkLine * 0.35f);   // hasta el filo de la línea, sin taparla
            if (cut.Length >= 3) b.Polygon(z, color, cut);
        }

        /// <summary>Polígono convexo recortado al cuadrado de centro <paramref name="center"/> y medio lado <paramref name="half"/> (Sutherland-Hodgman).</summary>
        public static Vector2[] ClipToSquare(Vector2[] polygon, Vector2 center, float half)
        {
            var points = new List<Vector2>(polygon);
            foreach (Vector2 n in new[] { Vector2.right, Vector2.left, Vector2.up, Vector2.down })
            {
                var kept = new List<Vector2>();
                for (int i = 0; i < points.Count; i++)
                {
                    Vector2 p = points[i], q = points[(i + 1) % points.Count];
                    float dp = Vector2.Dot(p - center, n) - half, dq = Vector2.Dot(q - center, n) - half;
                    if (dp <= 0f) kept.Add(p);
                    if (dp < 0f && dq > 0f || dp > 0f && dq < 0f) kept.Add(p + (q - p) * (dp / (dp - dq)));
                }
                points = kept;
            }
            return points.ToArray();
        }

        /// <summary>Lugar de la rosa de los vientos: esquina de arriba a la izquierda del mapa, en la montaña.</summary>
        private static Vector2 CompassAt() =>
            MapProjection.TableCenter + new Vector2(-MapProjection.TableSide * 0.5f + 0.06f, MapProjection.TableSide * 0.5f - 0.075f);
    }
}

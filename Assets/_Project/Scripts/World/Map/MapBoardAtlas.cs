using UnityEngine;

namespace SpellSimulator.World.Map
{
    /// <summary>
    /// Reparto de la textura única de los tableros del mapa (mapa31, <c>tex_mapa_valle.png</c>): la cara del pergamino entera, la
    /// columna de la leyenda con todas las filas encendidas (girada 90° para que entre) y un parche «Estás aquí» por tablero. Lógica
    /// pura: la comparten el que pinta la textura (Editor/Map/MapBoardPaint), la malla del tablero y la capa que se mueve
    /// (<see cref="MapBoardOverlay"/>). Las posiciones del cuadro van en metros (marco de <see cref="MapProjection"/>); los píxeles,
    /// con la fila 0 abajo, como las UV.
    /// </summary>
    public static class MapBoardAtlas
    {
        /// <summary>Lado de la textura (px).</summary>
        public const int Size = 4096;

        /// <summary>Densidad del dibujo (px por metro): 2,88 px/mm, lo que resuelve un visor de 25 px/grado a 50 cm.</summary>
        public const float PixelsPerMeter = 2880f;

        /// <summary>Píxeles pintados de más alrededor de cada zona, para que los mipmaps no traigan el color vecino.</summary>
        public const int Bleed = 16;

        /// <summary>Medio ancho y medio alto (m) de la cara visible del pergamino, por dentro del marco.</summary>
        public const float HalfWidth = MapProjection.BoardWidth * 0.5f - MapProjection.FrameBar;
        public const float HalfHeight = MapProjection.BoardHeight * 0.5f - MapProjection.FrameBar;

        /// <summary>Medio ancho y medio alto (m) del parche «Estás aquí» (cruz y rótulo).</summary>
        public const float PatchHalfWidth = 0.062f, PatchHalfHeight = 0.036f;

        /// <summary>Distancia (m) del rótulo «Estás aquí» a la cruz.</summary>
        public const float HereLabelOffset = 0.032f;

        /// <summary>Tableros que entran en la textura.</summary>
        public const int MaxPatches = 4;

        /// <summary>Lado (px) de la muestra lisa de color crema (aro del marcador apuntado).</summary>
        public const int SwatchSize = 48;

        private const int StripY = 3016, PatchX = 2210, SwatchX = 2640;

        /// <summary>Parte de la textura con su relación con el cuadro: pixel = Origin + x · AxisX + y · AxisY (x, y en metros).</summary>
        public readonly struct Region
        {
            public readonly Vector2 Origin, AxisX, AxisY;
            /// <summary>Rectángulo de píxeles pintado, con el sobrante de <see cref="Bleed"/>.</summary>
            public readonly RectInt Pixels;

            public Region(Vector2 origin, Vector2 axisX, Vector2 axisY, RectInt pixels)
            {
                Origin = origin; AxisX = axisX; AxisY = axisY; Pixels = pixels;
            }

            public Vector2 ToPixel(Vector2 board) => Origin + AxisX * board.x + AxisY * board.y;

            /// <summary>UV (0..1) del punto del cuadro.</summary>
            public Vector2 ToUv(Vector2 board) => ToPixel(board) / Size;
        }

        /// <summary>La cara entera del pergamino.</summary>
        public static Region Face()
        {
            var origin = new Vector2(Bleed + HalfWidth * PixelsPerMeter, Bleed + HalfHeight * PixelsPerMeter);
            return new Region(origin, new Vector2(PixelsPerMeter, 0f), new Vector2(0f, PixelsPerMeter),
                new RectInt(0, 0, Mathf.CeilToInt(HalfWidth * 2f * PixelsPerMeter) + 2 * Bleed, Mathf.CeilToInt(HalfHeight * 2f * PixelsPerMeter) + 2 * Bleed));
        }

        /// <summary>Columna de la leyenda con las filas encendidas: el arriba del cuadro queda hacia la izquierda de la textura.</summary>
        public static Region LitLegend()
        {
            float left = MapProjection.ColumnX - MapProjection.ColumnWidth * 0.5f;
            var origin = new Vector2(Bleed + MapProjection.LegendTop * PixelsPerMeter, StripY + Bleed - left * PixelsPerMeter);
            float length = (MapProjection.LegendTop - MapProjection.LegendBottom) * PixelsPerMeter, width = MapProjection.ColumnWidth * PixelsPerMeter;
            return new Region(origin, new Vector2(0f, PixelsPerMeter), new Vector2(-PixelsPerMeter, 0f),
                new RectInt(0, StripY, Mathf.CeilToInt(length) + 2 * Bleed, Mathf.CeilToInt(width) + 2 * Bleed));
        }

        /// <summary>Centro (m) del rótulo «Estás aquí» de quien lee desde <paramref name="here"/>: debajo de la cruz, o arriba si no entra.</summary>
        public static Vector2 HereLabel(Vector2 here)
        {
            float below = here.y - HereLabelOffset;
            bool fits = below >= MapProjection.TableCenter.y - MapProjection.TableSide * 0.5f + 0.02f;
            return new Vector2(here.x, fits ? below : here.y + HereLabelOffset);
        }

        /// <summary>Centro (m) del parche que tapa la cruz y su rótulo.</summary>
        public static Vector2 PatchCenter(Vector2 here) => (here + HereLabel(here)) * 0.5f;

        /// <summary>Parche del tablero <paramref name="index"/>: el mismo pedazo de mapa con la cruz y «Estás aquí».</summary>
        public static Region Patch(int index, Vector2 here)
        {
            Vector2 min = PatchCenter(here) - new Vector2(PatchHalfWidth, PatchHalfHeight);
            int w = Mathf.CeilToInt(PatchHalfWidth * 2f * PixelsPerMeter) + 2 * Bleed, h = Mathf.CeilToInt(PatchHalfHeight * 2f * PixelsPerMeter) + 2 * Bleed;
            int y = StripY + index * (h + 4);
            var origin = new Vector2(PatchX + Bleed, y + Bleed) - min * PixelsPerMeter;
            return new Region(origin, new Vector2(PixelsPerMeter, 0f), new Vector2(0f, PixelsPerMeter), new RectInt(PatchX, y, w, h));
        }

        /// <summary>Muestra lisa de color crema.</summary>
        public static RectInt Swatch => new RectInt(SwatchX, StripY, SwatchSize, SwatchSize);

        /// <summary>UV del centro de la muestra crema.</summary>
        public static Vector2 SwatchUv => new Vector2(SwatchX + SwatchSize * 0.5f, StripY + SwatchSize * 0.5f) / Size;
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Grilla de una zona de terreno por bloques (FISICAS_PLAN F3): columnas de <see cref="BlockSize"/> m alineadas con las celdas de
    /// la malla del suelo, dos capas de <see cref="LayerDepth"/> m (1 = arriba, 0 = abajo) y una losa indestructible debajo.
    /// Indices: <c>(capa * filas + fila) * columnas + columna</c>.
    /// </summary>
    public readonly struct BlockGrid
    {
        public const int Layers = 2;
        public const int Top = 1, Bottom = 0;
        /// <summary>Lado de un bloque (m): media celda del terreno (2,5 m), asi el agujero de la malla coincide con la zona.</summary>
        public const float BlockSize = 1.25f;
        /// <summary>Alto de cada capa (m). Dos capas: el hueco nunca pasa de 1 m (D7).</summary>
        public const float LayerDepth = 0.5f;

        /// <summary>Esquina minima (x, z) de la zona en el mundo.</summary>
        public readonly Vector2 Origin;
        public readonly int Cols, Rows;

        public BlockGrid(Vector2 origin, int cols, int rows)
        {
            Origin = origin;
            Cols = Mathf.Max(1, cols);
            Rows = Mathf.Max(1, rows);
        }

        public int Columns => Cols * Rows;
        public int Count => Columns * Layers;
        public Vector2 Size => new Vector2(Cols * BlockSize, Rows * BlockSize);

        public int Index(int col, int row, int layer) => (layer * Rows + row) * Cols + col;
        public int LayerOf(int index) => index / Columns;
        public int ColumnIndex(int index) => index % Columns;
        public int ColOf(int index) => ColumnIndex(index) % Cols;
        public int RowOf(int index) => ColumnIndex(index) / Cols;

        /// <summary>Centro (x, z) de la columna en el mundo.</summary>
        public Vector2 ColumnCenter(int col, int row) => Origin + new Vector2((col + 0.5f) * BlockSize, (row + 0.5f) * BlockSize);

        /// <summary>Esquina (x, z) de la grilla de vertices (0..Cols, 0..Rows).</summary>
        public Vector2 Corner(int cx, int cz) => Origin + new Vector2(cx * BlockSize, cz * BlockSize);

        public bool Contains(Vector2 xz)
        {
            Vector2 d = xz - Origin;
            return d.x >= 0f && d.y >= 0f && d.x <= Cols * BlockSize && d.y <= Rows * BlockSize;
        }
    }

    /// <summary>
    /// Reglas puras del terreno por bloques (FISICAS_PLAN F3): que bloques saca un golpe de tierra, en que orden vuelven, en que
    /// trozo de malla cae cada bloque y como alinear la zona y su altura con la malla del suelo (<c>MapBuilder.BuildTerrain</c>).
    /// Sin estado ni MonoBehaviour (testeable en EditMode); la usa <see cref="BlockTerrainZone"/>.
    /// </summary>
    public static class BlockGridMath
    {
        /// <summary>Columnas por lado de un trozo de malla: al romper se rearma solo el trozo tocado.</summary>
        public const int ChunkSize = 4;
        /// <summary>Radio (m) del hueco que abre un golpe de tierra.</summary>
        public const float DigRadius = 1.4f;
        /// <summary>Fraccion del radio donde tambien se va la capa de abajo (crater mas hondo en el medio).</summary>
        public const float DeepFraction = 0.55f;
        /// <summary>Celda de la malla del suelo (m) y medio lado del mapa: deben coincidir con MapBuilder.BuildTerrain.</summary>
        public const float TerrainCell = 2.5f;

        public static int ChunksX(BlockGrid g) => (g.Cols + ChunkSize - 1) / ChunkSize;
        public static int ChunksZ(BlockGrid g) => (g.Rows + ChunkSize - 1) / ChunkSize;
        public static int ChunkCount(BlockGrid g) => ChunksX(g) * ChunksZ(g);
        public static int ChunkOf(BlockGrid g, int col, int row) => (row / ChunkSize) * ChunksX(g) + col / ChunkSize;

        /// <summary>
        /// Saca los bloques que alcanza un golpe en <paramref name="xz"/>: la capa de arriba en todo el radio y la de abajo en el
        /// centro (si ya no tiene nada encima). Devuelve cuantos saco y los agrega a <paramref name="removed"/> (sin vaciarla).
        /// </summary>
        public static int Dig(BlockGrid g, bool[] alive, Vector2 xz, float radius, List<int> removed)
        {
            if (radius <= 0f) return 0;
            int count = 0;
            float deep = radius * DeepFraction;
            int c0 = Mathf.Max(0, Mathf.FloorToInt((xz.x - radius - g.Origin.x) / BlockGrid.BlockSize));
            int c1 = Mathf.Min(g.Cols - 1, Mathf.FloorToInt((xz.x + radius - g.Origin.x) / BlockGrid.BlockSize));
            int r0 = Mathf.Max(0, Mathf.FloorToInt((xz.y - radius - g.Origin.y) / BlockGrid.BlockSize));
            int r1 = Mathf.Min(g.Rows - 1, Mathf.FloorToInt((xz.y + radius - g.Origin.y) / BlockGrid.BlockSize));
            for (int r = r0; r <= r1; r++)
            for (int c = c0; c <= c1; c++)
            {
                float d = Vector2.Distance(g.ColumnCenter(c, r), xz);
                if (d > radius) continue;
                int top = g.Index(c, r, BlockGrid.Top);
                if (alive[top]) { alive[top] = false; removed?.Add(top); count++; }
                int bottom = g.Index(c, r, BlockGrid.Bottom);
                if (d <= deep && alive[bottom]) { alive[bottom] = false; removed?.Add(bottom); count++; }
            }
            return count;
        }

        /// <summary>
        /// Proximo bloque a rehacer: de abajo hacia arriba (uno de arriba solo si el de abajo ya esta) y nunca en una columna a menos
        /// de <paramref name="clearance"/> m del jugador. -1 si no hay ninguno.
        /// </summary>
        public static int NextToRegrow(BlockGrid g, bool[] alive, Vector2 playerXZ, float clearance)
        {
            float clear2 = clearance * clearance;
            for (int layer = BlockGrid.Bottom; layer < BlockGrid.Layers; layer++)
            for (int r = 0; r < g.Rows; r++)
            for (int c = 0; c < g.Cols; c++)
            {
                int i = g.Index(c, r, layer);
                if (alive[i]) continue;
                if (layer > BlockGrid.Bottom && !alive[g.Index(c, r, layer - 1)]) continue;
                if ((g.ColumnCenter(c, r) - playerXZ).sqrMagnitude < clear2) continue;
                return i;
            }
            return -1;
        }

        /// <summary>Bytes para mandar por red el estado de una zona (un bit por bloque).</summary>
        public static int PackedBytes(int blocks) => (blocks + 7) / 8;

        /// <summary>Empaqueta los bloques vivos en bits (1 = vivo) para la red (D2: viaja el estado, no los escombros).</summary>
        public static void Pack(bool[] alive, byte[] into)
        {
            for (int b = 0; b < into.Length; b++) into[b] = 0;
            for (int i = 0; i < alive.Length; i++) if (alive[i]) into[i >> 3] |= (byte)(1 << (i & 7));
        }

        /// <summary>Lee un estado empaquetado. Devuelve false si el tamaño no corresponde a la zona.</summary>
        public static bool Unpack(byte[] packed, int count, bool[] into)
        {
            if (packed == null || into == null || into.Length != count || packed.Length < PackedBytes(count)) return false;
            for (int i = 0; i < count; i++) into[i] = (packed[i >> 3] & (1 << (i & 7))) != 0;
            return true;
        }

        public static int DeadCount(bool[] alive)
        {
            int n = 0;
            for (int i = 0; i < alive.Length; i++) if (!alive[i]) n++;
            return n;
        }

        /// <summary>
        /// Alinea una zona pedida (centro y tamano en m) con las celdas del suelo: devuelve la grilla de bloques que cubre celdas
        /// enteras (dos bloques por celda), para que el agujero de la malla calce justo.
        /// </summary>
        public static BlockGrid Snap(Vector2 center, Vector2 size, float halfMap)
        {
            int cellsX = Mathf.Max(1, Mathf.RoundToInt(size.x / TerrainCell));
            int cellsZ = Mathf.Max(1, Mathf.RoundToInt(size.y / TerrainCell));
            int i0 = Mathf.RoundToInt((center.x - cellsX * TerrainCell * 0.5f + halfMap) / TerrainCell);
            int j0 = Mathf.RoundToInt((center.y - cellsZ * TerrainCell * 0.5f + halfMap) / TerrainCell);
            var origin = new Vector2(-halfMap + i0 * TerrainCell, -halfMap + j0 * TerrainCell);
            int perCell = Mathf.RoundToInt(TerrainCell / BlockGrid.BlockSize);
            return new BlockGrid(origin, cellsX * perCell, cellsZ * perCell);
        }

        /// <summary>¿La celda del suelo cuya esquina minima es (x0, z0) cae adentro de la zona? (para recortar la malla).</summary>
        public static bool CellInside(BlockGrid g, float x0, float z0)
        {
            Vector2 c = new Vector2(x0 + TerrainCell * 0.5f, z0 + TerrainCell * 0.5f);
            Vector2 d = c - g.Origin;
            return d.x > 0f && d.y > 0f && d.x < g.Size.x && d.y < g.Size.y;
        }

        /// <summary>
        /// Altura de la malla del suelo en (x, z): interpola dentro del triangulo de la celda con la misma diagonal alternada que
        /// MapBuilder.BuildTerrain. Asi el borde de la zona no deja rendijas con el suelo de alrededor.
        /// </summary>
        public static float MeshHeight(float x, float z, float halfMap, Func<float, float, float> height)
        {
            int i = Mathf.FloorToInt((x + halfMap) / TerrainCell);
            int j = Mathf.FloorToInt((z + halfMap) / TerrainCell);
            float x0 = -halfMap + i * TerrainCell, z0 = -halfMap + j * TerrainCell;
            float u = Mathf.Clamp01((x - x0) / TerrainCell), v = Mathf.Clamp01((z - z0) / TerrainCell);
            float ha = height(x0, z0), hb = height(x0, z0 + TerrainCell);
            float hc = height(x0 + TerrainCell, z0 + TerrainCell), hd = height(x0 + TerrainCell, z0);
            if (((i + j) & 1) == 0)
                return v >= u ? ha + u * (hc - hb) + v * (hb - ha) : ha + u * (hd - ha) + v * (hc - hd);
            return u + v <= 1f ? ha + u * (hd - ha) + v * (hb - ha) : hc + (1f - u) * (hb - hc) + (1f - v) * (hd - hc);
        }
    }
}

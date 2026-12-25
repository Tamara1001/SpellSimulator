using UnityEngine;

namespace SpellSimulator.World.Map
{
    /// <summary>
    /// Vértices de la capa que se mueve sobre el tablero del mapa (mapa31): discos que copian el pedazo de textura que tienen debajo
    /// (un marcador que crece) y la fila encendida de la leyenda. Lógica pura con arreglos fijos: rearmarla no reserva memoria.
    /// UV0 = (u, v, 1, 0): el 1 le dice a StylizedLit que use la textura en vez del color de vértice.
    /// </summary>
    public sealed class MapOverlayShapes
    {
        /// <summary>Lados de cada disco: los del sello de lacre.</summary>
        public const int Sides = 14;

        /// <summary>Radio (m) del pedazo de textura que copia un disco: el sello (o el medallón) con su borde, sin la sombra.</summary>
        public const float DiscRadius = MapProjection.MarkerRadius + 0.0035f;

        /// <summary>Lo que sobresale (m) el aro crema del marcador apuntado.</summary>
        public const float HaloWidth = 0.0035f;

        /// <summary>Separación (m) de cada cosa sobre el pergamino: fila, disco que late, aro crema y disco apuntado.</summary>
        public const float RowLift = 0.003f, DiscLift = 0.004f, HaloLift = 0.0076f, HoverLift = 0.0086f;

        /// <summary>Escalón (m) entre discos vecinos que laten: si se pisan al crecer, no quedan en el mismo plano.</summary>
        public const float DiscStep = 0.0002f;

        private const int DiscVertices = Sides, DiscIndices = (Sides - 2) * 3;

        public readonly Vector3[] Vertices;
        public readonly Vector4[] Uvs;
        public readonly int[] Triangles;

        public int VertexCount { get; private set; }
        public int IndexCount { get; private set; }

        /// <summary>Lugar para <paramref name="discs"/> discos (contando los aros) y una fila.</summary>
        public MapOverlayShapes(int discs)
        {
            Vertices = new Vector3[discs * DiscVertices + 4];
            Uvs = new Vector4[Vertices.Length];
            Triangles = new int[discs * DiscIndices + 6];
        }

        public void Clear()
        {
            VertexCount = 0;
            IndexCount = 0;
        }

        /// <summary>Marcador en <paramref name="center"/> agrandado <paramref name="scale"/> veces: la misma pintura, estirada desde su centro.</summary>
        public bool AddDisc(Vector2 center, float scale, float lift)
        {
            MapBoardAtlas.Region face = MapBoardAtlas.Face();
            int first = VertexCount;
            if (!AddFan(center, DiscRadius * scale, lift)) return false;
            for (int i = 0; i < Sides; i++)
            {
                Vector2 uv = face.ToUv(center + Direction(i) * DiscRadius);
                Uvs[first + i] = new Vector4(uv.x, uv.y, 1f, 0f);
            }
            return true;
        }

        /// <summary>Disco liso color crema, para que asome como un aro detrás del marcador apuntado.</summary>
        public bool AddHalo(Vector2 center, float scale, float lift)
        {
            int first = VertexCount;
            if (!AddFan(center, DiscRadius * scale + HaloWidth, lift)) return false;
            Vector2 uv = MapBoardAtlas.SwatchUv;
            for (int i = 0; i < Sides; i++) Uvs[first + i] = new Vector4(uv.x, uv.y, 1f, 0f);
            return true;
        }

        /// <summary>Fila encendida de la leyenda, sacada de la columna pintada con todas las barras.</summary>
        public bool AddRow(int row, float rowHeight)
        {
            if (VertexCount + 4 > Vertices.Length || IndexCount + 6 > Triangles.Length) return false;
            MapBoardAtlas.Region lit = MapBoardAtlas.LitLegend();
            float y = MapProjection.LegendRowCenterY(row, rowHeight), h = rowHeight * 0.47f, w = MapProjection.ColumnWidth * 0.5f;
            int first = VertexCount;
            for (int i = 0; i < 4; i++)
            {
                // Horario visto desde −Z: abajo izquierda, arriba izquierda, arriba derecha, abajo derecha.
                var p = new Vector2(MapProjection.ColumnX + (i < 2 ? -w : w), y + (i == 1 || i == 2 ? h : -h));
                Vector2 uv = lit.ToUv(p);
                Vertices[first + i] = new Vector3(p.x, p.y, MapProjection.FaceZ - RowLift);
                Uvs[first + i] = new Vector4(uv.x, uv.y, 1f, 0f);
            }
            AddTriangle(first, first + 1, first + 2);
            AddTriangle(first, first + 2, first + 3);
            VertexCount += 4;
            return true;
        }

        private bool AddFan(Vector2 center, float radius, float lift)
        {
            if (VertexCount + DiscVertices > Vertices.Length || IndexCount + DiscIndices > Triangles.Length) return false;
            int first = VertexCount;
            for (int i = 0; i < Sides; i++)
            {
                Vector2 p = center + Direction(i) * radius;
                Vertices[first + i] = new Vector3(p.x, p.y, MapProjection.FaceZ - lift);
            }
            for (int i = 1; i + 1 < Sides; i++) AddTriangle(first, first + i, first + i + 1);
            VertexCount += DiscVertices;
            return true;
        }

        private void AddTriangle(int a, int b, int c)
        {
            Triangles[IndexCount++] = a; Triangles[IndexCount++] = b; Triangles[IndexCount++] = c;
        }

        /// <summary>Dirección del lado <paramref name="i"/>, en sentido horario visto de frente (así el triángulo mira a la habitación).</summary>
        private static Vector2 Direction(int i)
        {
            float a = -i * Mathf.PI * 2f / Sides;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Reactions;

namespace SpellSimulator.Tests
{
    /// <summary>Terreno por bloques (FISICAS_PLAN F3): cuentas puras de la grilla.</summary>
    public class BlockGridMathTests
    {
        private static bool[] AllAlive(BlockGrid g)
        {
            var a = new bool[g.Count];
            for (int i = 0; i < a.Length; i++) a[i] = true;
            return a;
        }

        [Test]
        public void Index_RoundTrips()
        {
            var g = new BlockGrid(Vector2.zero, 8, 6);
            Assert.AreEqual(96, g.Count);
            int i = g.Index(5, 3, BlockGrid.Top);
            Assert.AreEqual(5, g.ColOf(i));
            Assert.AreEqual(3, g.RowOf(i));
            Assert.AreEqual(BlockGrid.Top, g.LayerOf(i));
        }

        [Test]
        public void Snap_AlignsToTerrainCells_TwoBlocksPerCell()
        {
            BlockGrid g = BlockGridMath.Snap(new Vector2(20.3f, -38.1f), new Vector2(10f, 10f), 104f);
            Assert.AreEqual(8, g.Cols);
            Assert.AreEqual(8, g.Rows);
            float fx = (g.Origin.x + 104f) / BlockGridMath.TerrainCell, fz = (g.Origin.y + 104f) / BlockGridMath.TerrainCell;
            Assert.AreEqual(Mathf.Round(fx), fx, 1e-4f, "la esquina cae en una linea de celdas");
            Assert.AreEqual(Mathf.Round(fz), fz, 1e-4f);
            Assert.Less(Vector2.Distance(g.Origin + g.Size * 0.5f, new Vector2(20.3f, -38.1f)), BlockGridMath.TerrainCell, "queda centrada");
        }

        [Test]
        public void Dig_TakesTopRingAndBottomCenter_NeverMoreThanTwoLayers()
        {
            var g = new BlockGrid(Vector2.zero, 8, 8);
            var alive = AllAlive(g);
            var removed = new List<int>();
            Vector2 center = g.ColumnCenter(4, 4);
            int n = BlockGridMath.Dig(g, alive, center, BlockGridMath.DigRadius, removed);
            Assert.AreEqual(n, removed.Count);
            Assert.IsFalse(alive[g.Index(4, 4, BlockGrid.Top)], "arriba en el centro");
            Assert.IsFalse(alive[g.Index(4, 4, BlockGrid.Bottom)], "abajo en el centro (crater hondo)");
            Assert.IsFalse(alive[g.Index(5, 4, BlockGrid.Top)], "arriba al lado (1,25 m)");
            Assert.IsTrue(alive[g.Index(5, 4, BlockGrid.Bottom)], "abajo al lado queda: el borde es poco hondo");
            Assert.IsTrue(alive[g.Index(0, 0, BlockGrid.Top)], "lejos no se toca");
            Assert.AreEqual(0, BlockGridMath.Dig(g, alive, center, BlockGridMath.DigRadius, removed), "cavar de nuevo en el mismo lugar no saca nada mas");
        }

        [Test]
        public void Dig_OutsideTheZone_DoesNothing()
        {
            var g = new BlockGrid(Vector2.zero, 4, 4);
            var alive = AllAlive(g);
            Assert.AreEqual(0, BlockGridMath.Dig(g, alive, new Vector2(30f, 30f), 1.4f, null));
            Assert.AreEqual(0, BlockGridMath.DeadCount(alive));
        }

        [Test]
        public void NextToRegrow_BottomFirst_AndNeverUnderThePlayer()
        {
            var g = new BlockGrid(Vector2.zero, 8, 8);
            var alive = AllAlive(g);
            Vector2 center = g.ColumnCenter(4, 4);
            BlockGridMath.Dig(g, alive, center, BlockGridMath.DigRadius, null);
            Vector2 far = new Vector2(100f, 100f);
            int first = BlockGridMath.NextToRegrow(g, alive, far, 1.5f);
            Assert.AreEqual(BlockGrid.Bottom, g.LayerOf(first), "primero la capa de abajo");
            Assert.AreEqual(-1, BlockGridMath.NextToRegrow(g, alive, center, 10f), "con el jugador encima no vuelve nada");

            int guard = 0;
            while (BlockGridMath.DeadCount(alive) > 0 && guard++ < 100)
            {
                int i = BlockGridMath.NextToRegrow(g, alive, far, 1.5f);
                if (g.LayerOf(i) == BlockGrid.Top) Assert.IsTrue(alive[g.Index(g.ColOf(i), g.RowOf(i), BlockGrid.Bottom)], "uno de arriba solo sobre uno de abajo");
                alive[i] = true;
            }
            Assert.AreEqual(0, BlockGridMath.DeadCount(alive));
        }

        [Test]
        public void PackUnpack_RoundTripsTheZoneState()
        {
            var g = new BlockGrid(Vector2.zero, 6, 6);
            var alive = AllAlive(g);
            BlockGridMath.Dig(g, alive, g.ColumnCenter(2, 3), BlockGridMath.DigRadius, null);
            var packed = new byte[BlockGridMath.PackedBytes(g.Count)];
            Assert.AreEqual(9, packed.Length, "72 bloques en 9 bytes");
            BlockGridMath.Pack(alive, packed);
            var back = new bool[g.Count];
            Assert.IsTrue(BlockGridMath.Unpack(packed, g.Count, back));
            CollectionAssert.AreEqual(alive, back);
            Assert.IsFalse(BlockGridMath.Unpack(new byte[2], g.Count, back), "tamaño equivocado");
        }

        [Test]
        public void ChunkOf_GroupsFourByFourColumns()
        {
            var g = new BlockGrid(Vector2.zero, 8, 6);
            Assert.AreEqual(4, BlockGridMath.ChunkCount(g));
            Assert.AreEqual(0, BlockGridMath.ChunkOf(g, 3, 3));
            Assert.AreEqual(1, BlockGridMath.ChunkOf(g, 4, 0));
            Assert.AreEqual(2, BlockGridMath.ChunkOf(g, 0, 4));
            Assert.AreEqual(3, BlockGridMath.ChunkOf(g, 7, 5));
        }

        [Test]
        public void MeshHeight_MatchesCornersAndIsLinearAlongCellEdges()
        {
            float H(float x, float z) => 0.3f * x - 0.2f * z + 0.05f * x * z;
            const float half = 104f, cell = BlockGridMath.TerrainCell;
            for (int i = 40; i < 42; i++)
            for (int j = 40; j < 42; j++)
            {
                float x0 = -half + i * cell, z0 = -half + j * cell;
                Assert.AreEqual(H(x0, z0), BlockGridMath.MeshHeight(x0, z0, half, H), 1e-3f, "esquina");
                // A mitad de un borde la malla es la recta entre las dos esquinas (no la funcion de altura).
                float mid = (H(x0, z0) + H(x0 + cell, z0)) * 0.5f;
                Assert.AreEqual(mid, BlockGridMath.MeshHeight(x0 + cell * 0.5f, z0, half, H), 1e-3f, "borde sur");
                float midW = (H(x0, z0) + H(x0, z0 + cell)) * 0.5f;
                Assert.AreEqual(midW, BlockGridMath.MeshHeight(x0, z0 + cell * 0.5f, half, H), 1e-3f, "borde oeste");
            }
        }

        [Test]
        public void CellInside_OnlyCellsCoveredByTheZone()
        {
            BlockGrid g = BlockGridMath.Snap(new Vector2(0f, 0f), new Vector2(5f, 5f), 104f);
            Assert.IsTrue(BlockGridMath.CellInside(g, g.Origin.x, g.Origin.y));
            Assert.IsFalse(BlockGridMath.CellInside(g, g.Origin.x - BlockGridMath.TerrainCell, g.Origin.y));
            Assert.IsFalse(BlockGridMath.CellInside(g, g.Origin.x + g.Size.x, g.Origin.y));
        }
    }
}

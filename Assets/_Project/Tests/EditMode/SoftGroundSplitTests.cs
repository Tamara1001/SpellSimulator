using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Reactions;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests
{
    /// <summary>optim27a (C1): el reparto del suelo en trozos (el mismo en el Build y en el juego) y la comprobación de los trozos hechos.</summary>
    public class SoftGroundSplitTests
    {
        /// <summary>Grilla de celdas de 2,5 m sobre una franja del valle (dos triángulos por celda), como la malla del suelo.</summary>
        private static void Grid(int cellsX, int cellsZ, out Vector3[] v, out int[] t)
        {
            float half = ValleyShape.HalfSize, cell = SoftGroundMath.Cell;
            v = new Vector3[(cellsX + 1) * (cellsZ + 1)];
            for (int i = 0; i <= cellsX; i++)
            for (int j = 0; j <= cellsZ; j++)
                v[i * (cellsZ + 1) + j] = new Vector3(-half + i * cell, (i + j) * 0.01f, -half + j * cell);
            var tris = new List<int>();
            for (int i = 0; i < cellsX; i++)
            for (int j = 0; j < cellsZ; j++)
            {
                int a = i * (cellsZ + 1) + j, b = a + 1, c = a + cellsZ + 2, d = a + cellsZ + 1;
                tris.AddRange(new[] { a, b, c, a, c, d });
            }
            t = tris.ToArray();
        }

        [Test]
        public void CadaTrianguloQuedaEnUnSoloTrozo_ElDeSuCentro()
        {
            Grid(9, 6, out var v, out var t);
            SoftGroundSplit.Split(v, t, out int[] ordered, out int[] start, out int[] count);
            Assert.AreEqual(t.Length, ordered.Length);
            int total = 0;
            for (int k = 0; k < count.Length; k++)
            {
                total += count[k];
                for (int i = 0; i < count[k]; i += 3)
                    Assert.AreEqual(k, SoftGroundSplit.ChunkOfTriangle(v, ordered, start[k] + i), "trozo " + k);
            }
            Assert.AreEqual(t.Length, total);
            // 9 x 6 celdas de 2,5 m con trozos de 4 celdas: 3 x 2 trozos con suelo.
            int withGround = 0;
            foreach (int c in count) if (c > 0) withGround++;
            Assert.AreEqual(6, withGround);
        }

        [Test]
        public void MallaDelTrozo_JuntaVerticesYConservaPosiciones()
        {
            Grid(4, 4, out var v, out var t);
            SoftGroundSplit.Split(v, t, out int[] ordered, out int[] start, out int[] count);
            int k = SoftGroundSplit.ChunkOfTriangle(v, t, 0);
            var verts = new List<Vector3>();
            var idx = new List<int>();
            SoftGroundSplit.ChunkMesh(v, ordered, start[k], count[k], verts, idx, new Dictionary<int, int>());
            Assert.AreEqual(count[k], idx.Count);
            Assert.AreEqual(25, verts.Count, "4 x 4 celdas: 5 x 5 vértices compartidos");
            for (int i = 0; i < idx.Count; i++) Assert.AreEqual(v[ordered[start[k] + i]], verts[idx[i]]);
        }

        [Test]
        public void TrozosHechos_SoloSirvenConLaMismaMallaYElMismoReparto()
        {
            Grid(4, 4, out var v, out var t);
            SoftGroundSplit.Split(v, t, out int[] ordered, out int[] start, out int[] count);
            var src = new Mesh { vertices = v, triangles = t };
            var other = new Mesh();
            var go = new GameObject("TerrainTest");
            try
            {
                var cols = new MeshCollider[count.Length];
                for (int k = 0; k < count.Length; k++)
                {
                    if (count[k] == 0) continue;
                    var child = new GameObject(SoftGroundSplit.ColliderName(k));
                    child.transform.SetParent(go.transform, false);
                    cols[k] = child.AddComponent<MeshCollider>();
                    cols[k].sharedMesh = src;   // cualquier malla: solo se mira que esté
                }
                var holder = go.AddComponent<SoftGroundColliders>();
                holder.Set(src, SoftGroundMath.ChunksPerSide, cols, (int[])count.Clone());
                Assert.AreSame(cols, holder.Match(src, count));
                Assert.IsNull(holder.Match(other, count), "otra malla");
                var changed = (int[])count.Clone();
                int firstK = SoftGroundSplit.ChunkOfTriangle(v, t, 0);
                changed[firstK] += 3;
                Assert.IsNull(holder.Match(src, changed), "otro reparto");
                holder.Set(src, SoftGroundMath.ChunksPerSide + 1, cols, (int[])count.Clone());
                Assert.IsNull(holder.Match(src, count), "otro tamaño de trozo");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(src);
                Object.DestroyImmediate(other);
            }
        }

        [Test]
        public void NombreDelCollider_EsXyZDelTrozo()
        {
            int n = SoftGroundMath.ChunksPerSide;
            Assert.AreEqual("TerrainCol_3_2", SoftGroundSplit.ColliderName(2 * n + 3));
        }
    }
}

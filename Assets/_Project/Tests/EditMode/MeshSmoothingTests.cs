using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>suavizado13: normales con ángulo de corte (piedras redondeadas, cajas con arista) y pasto apoyado en el terreno real.</summary>
    public class MeshSmoothingTests
    {
        // Malla de vértices sin compartir, como LowPolyMesh.
        private static void Flat(Vector3[][] tris, out Vector3[] v, out int[] t)
        {
            v = new Vector3[tris.Length * 3];
            t = new int[tris.Length * 3];
            for (int i = 0; i < tris.Length; i++)
                for (int k = 0; k < 3; k++) { v[i * 3 + k] = tris[i][k]; t[i * 3 + k] = i * 3 + k; }
        }

        private static Vector3[][] Prism(int sides)
        {
            var list = new System.Collections.Generic.List<Vector3[]>();
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 b0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), b1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1));
                Vector3 t0 = b0 + Vector3.up, t1 = b1 + Vector3.up;
                list.Add(new[] { b0, t0, t1 });
                list.Add(new[] { b0, t1, b1 });
                list.Add(new[] { Vector3.up, t1, t0 });   // tapa
            }
            return list.ToArray();
        }

        [Test]
        public void PrismaDe7Lados_LosCostadosSeRedondean_YLaTapaConservaLaArista()
        {
            Flat(Prism(7), out var v, out var t);
            var n = MeshSmoothing.Smooth(v, t, 75f);
            // Esquina inferior del primer costado: la normal ya no es la de la cara, sino casi radial (horizontal).
            Vector3 faceN = Vector3.Cross(v[1] - v[0], v[2] - v[0]).normalized;
            Assert.Greater(Vector3.Angle(n[0], faceN), 10f);
            Assert.AreEqual(0f, n[0].y, 1e-3f);
            // La tapa (a ~90° de los costados) sigue plana, para arriba.
            Assert.AreEqual(1f, n[2 * 3 + 0].y, 1e-3f);
        }

        [Test]
        public void Caja_ConCorteDe75_SigueSiendoPlana()
        {
            var lp = new Vector3[][]
            {
                new[] { new Vector3(0, 0, 0), new Vector3(0, 1, 0), new Vector3(1, 1, 0) },
                new[] { new Vector3(0, 0, 0), new Vector3(1, 1, 0), new Vector3(1, 0, 0) },
                new[] { new Vector3(1, 0, 0), new Vector3(1, 1, 0), new Vector3(1, 1, 1) },
            };
            Flat(lp, out var v, out var t);
            var n = MeshSmoothing.Smooth(v, t, 75f);
            for (int i = 0; i < 6; i++) Assert.AreEqual(-1f, n[i].z, 1e-4f);
            for (int i = 6; i < 9; i++) Assert.AreEqual(1f, n[i].x, 1e-4f);
        }

        [Test]
        public void EsIdempotente_YCeroGradosDaNormalesPlanas()
        {
            Flat(Prism(7), out var v, out var t);
            CollectionAssert.AreEqual(MeshSmoothing.Smooth(v, t, 75f), MeshSmoothing.Smooth(v, t, 75f));
            var flat = MeshSmoothing.Smooth(v, t, 0f);
            Vector3 faceN = Vector3.Cross(v[1] - v[0], v[2] - v[0]).normalized;
            Assert.Less(Vector3.Angle(flat[0], faceN), 0.01f);
        }

        [Test]
        public void Reglas_PorPrefijoONombreExacto()
        {
            Assert.AreEqual(65f, MeshSmoothing.AngleFor("Rock_2"));
            Assert.AreEqual(75f, MeshSmoothing.AngleFor("Struct_Crag_1"));
            Assert.AreEqual(75f, MeshSmoothing.AngleFor("Struct_StoneCircle"));
            Assert.AreEqual(0f, MeshSmoothing.AngleFor("Struct_StoneCircle_Runas"));   // runas: trazos finos, sin tocar
            Assert.AreEqual(0f, MeshSmoothing.AngleFor("Struct_Watchtower"));
            Assert.AreEqual(0f, MeshSmoothing.AngleFor(null));
        }

        [Test]
        public void Pasto_SeApoyaEnElTrianguloDelTerreno_NoEnLaCurva()
        {
            // Loma convexa h = -(x² + z²) / 10: en el medio de una celda la curva queda por encima del triángulo que se dibuja.
            float H(float x, float z) => -(x * x + z * z) / 10f;
            const float half = 100f;
            // En los nodos coincide.
            Assert.AreEqual(H(0f, 0f), TerrainSurface.Height(0f, 0f, half, H), 1e-4f);
            Assert.AreEqual(H(2.5f, 5f), TerrainSurface.Height(2.5f, 5f, half, H), 1e-4f);
            // En el medio de la celda, la superficie real queda por debajo de la curva (ahí el pasto flotaba).
            float x = 1.1f, z = 0.6f;
            Assert.Less(TerrainSurface.Height(x, z, half, H), H(x, z));
            // Plano inclinado: ambas diagonales dan el plano exacto.
            float P(float a, float b) => 0.3f * a - 0.2f * b + 4f;
            Assert.AreEqual(P(1.3f, 2.1f), TerrainSurface.Height(1.3f, 2.1f, half, P), 1e-4f);
            Assert.AreEqual(P(3.9f, 0.4f), TerrainSurface.Height(3.9f, 0.4f, half, P), 1e-4f);
        }
    }
}

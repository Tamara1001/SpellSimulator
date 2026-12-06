using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>
    /// Normales suavizadas del contorno de tinta (LowPolyMesh, canal tangent) y veta de detalle (UV2).
    /// </summary>
    public class LowPolyMeshOutlineTests
    {
        private static Mesh BuildBox()
        {
            var b = new LowPolyMesh();
            b.Box(Matrix4x4.identity, new Vector3(2f, 1f, 1f), Color.gray);
            return b.Build("TestBox");
        }

        [Test]
        public void Box_TraeNormalSuavizadaMarcadaEnCadaVertice()
        {
            var mesh = BuildBox();
            var t = mesh.tangents;
            Assert.AreEqual(mesh.vertexCount, t.Length);
            foreach (var v in t)
            {
                Assert.AreEqual(LowPolyMesh.InkNormalMarker, v.w);
                Assert.AreEqual(1f, new Vector3(v.x, v.y, v.z).magnitude, 1e-3f);
            }
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Box_EnUnaEsquinaLasNormalesCoincidenYApuntanAfuera()
        {
            var mesh = BuildBox();
            var verts = mesh.vertices;
            var t = mesh.tangents;
            var corner = new Vector3(1f, 0.5f, 0.5f);
            var found = new List<Vector3>();
            for (int i = 0; i < verts.Length; i++)
                if ((verts[i] - corner).sqrMagnitude < 1e-8f) found.Add(new Vector3(t[i].x, t[i].y, t[i].z));
            Assert.That(found.Count, Is.GreaterThanOrEqualTo(3));
            foreach (var n in found)
            {
                Assert.That((n - found[0]).magnitude, Is.LessThan(1e-4f));
                Assert.That(n.x, Is.GreaterThan(0f)); Assert.That(n.y, Is.GreaterThan(0f)); Assert.That(n.z, Is.GreaterThan(0f));
            }
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Box_VetaPorElLadoLargo()
        {
            var mesh = BuildBox();
            var uv = new List<Vector4>();
            mesh.GetUVs(2, uv);
            Assert.AreEqual(mesh.vertexCount, uv.Count);
            // Tapa (primeros 6 vertices): la veta (y) recorre los 2 m del eje x.
            float min = float.MaxValue, max = float.MinValue;
            for (int i = 0; i < 6; i++) { min = Mathf.Min(min, uv[i].y); max = Mathf.Max(max, uv[i].y); }
            Assert.AreEqual(2f, max - min, 1e-3f);
            Object.DestroyImmediate(mesh);
        }
    }
}

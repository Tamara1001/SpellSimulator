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

        [Test]
        public void UpNormals_AllNormalsPointUp()
        {
            var b = new LowPolyMesh { UpNormals = true };
            b.Tri(Vector3.zero, Vector3.up, Vector3.right, Color.green);
            b.Tri(Vector3.right, Vector3.up, Vector3.zero, Color.green);
            var mesh = b.Build("UpNormals");
            foreach (var n in mesh.normals) Assert.AreEqual(Vector3.up, n);
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Tri_PerVertexColors_KeepsEachColor()
        {
            var b = new LowPolyMesh();
            b.SetDetail(0);
            Color root = new Color(0.2f, 0.4f, 0.1f), tip = new Color(0.6f, 0.8f, 0.3f);
            b.Tri(Vector3.zero, Vector3.up, Vector3.right, root, tip, root);
            var mesh = b.Build("PerVertex");
            var c = mesh.colors;
            Assert.AreEqual(3, c.Length);
            Assert.AreEqual(root.g, c[0].g, 1e-3f);
            Assert.AreEqual(tip.g, c[1].g, 1e-3f);
            Assert.AreEqual(root.g, c[2].g, 1e-3f);
            Object.DestroyImmediate(mesh);
        }
    }
}

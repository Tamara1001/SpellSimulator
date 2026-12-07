using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.Rendering;

namespace SpellSimulator.Tests
{
    /// <summary>Color de vertice de las mallas generadas en 8 bits (MapBuilder.PackColors, KI-166).</summary>
    public class MeshColorPackTests
    {
        private static Mesh Box(Color color, int detail)
        {
            var b = new LowPolyMesh();
            b.SetDetail(detail);
            b.Box(Matrix4x4.identity, Vector3.one, color);
            var mesh = b.Build("TestPack");
            MapBuilder.PackColors(mesh);
            return mesh;
        }

        [Test]
        public void ColoresNormales_QuedanEn8BitsYConservanElDetalle()
        {
            for (int id = 0; id < 16; id++)
            {
                var mesh = Box(new Color(0.4f, 0.2f, 0.1f), id);
                Assert.AreEqual(VertexAttributeFormat.UNorm8, mesh.GetVertexAttributeFormat(VertexAttribute.Color));
                var c = mesh.colors[0];
                Assert.AreEqual(id, DetailClassifier.Decode(c.a));
                Assert.AreEqual(0.4f, c.r, 1f / 255f);
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void ColoresConBrillo_NoSeRecortan()
        {
            var mesh = Box(new Color(2f, 1.5f, 0.5f), 0);
            Assert.AreEqual(VertexAttributeFormat.Float32, mesh.GetVertexAttributeFormat(VertexAttribute.Color));
            Assert.AreEqual(2f, mesh.colors[0].r, 1e-4f);
            Object.DestroyImmediate(mesh);
        }
    }
}

using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Output;

namespace SpellSimulator.Tests
{
    /// <summary>Pruebas de la malla procedural del tubo de agua (<see cref="WaterJetTube"/>).</summary>
    public class WaterJetTubeTests
    {
        private const float Eps = 1e-4f;

        [Test]
        public void BuildTubeMesh_HasExpectedTopologyBoundsUvsAndTipTaper()
        {
            Mesh mesh = WaterJetTube.BuildTubeMesh();
            try
            {
                int cols = WaterJetTube.Sides + 1;
                int expectedVertices = cols * (WaterJetTube.Rings + 1);
                int expectedIndices = WaterJetTube.Sides * WaterJetTube.Rings * 6;

                Vector3[] vertices = mesh.vertices;
                int[] triangles = mesh.triangles;
                Vector2[] uvs = mesh.uv;

                Assert.AreEqual(expectedVertices, vertices.Length);
                Assert.AreEqual(expectedIndices, triangles.Length);
                Assert.AreEqual(0f, mesh.bounds.min.z, Eps);
                Assert.AreEqual(1f, mesh.bounds.max.z, Eps);

                for (int i = 0; i < uvs.Length; i++)
                {
                    Assert.That(uvs[i].x, Is.InRange(0f, 1f));
                    Assert.That(uvs[i].y, Is.InRange(0f, 1f));
                }

                // El anillo de la punta (z = 1) se afina a radio 0.75.
                int tipStart = WaterJetTube.Rings * cols;
                for (int s = 0; s <= WaterJetTube.Sides; s++)
                {
                    Vector3 v = vertices[tipStart + s];
                    float radius = Mathf.Sqrt(v.x * v.x + v.y * v.y);
                    Assert.AreEqual(0.75f, radius, Eps);
                }
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }
    }
}

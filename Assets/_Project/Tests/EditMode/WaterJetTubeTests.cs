using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Output;

namespace SpellSimulator.Tests
{
    /// <summary>Pruebas de la malla procedural del tubo de agua (<see cref="WaterJetTube"/>) y de su final por angulo (agua29).</summary>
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

                Assert.AreEqual(16, WaterJetTube.Rings, "unos 16 anillos siguen el arco");
                Assert.AreEqual(expectedVertices, vertices.Length);
                Assert.AreEqual(expectedIndices, triangles.Length);
                Assert.AreEqual(0f, mesh.bounds.min.z, Eps);
                Assert.AreEqual(1f, mesh.bounds.max.z, Eps);

                for (int i = 0; i < uvs.Length; i++)
                {
                    Assert.That(uvs[i].x, Is.InRange(0f, 1f));
                    Assert.That(uvs[i].y, Is.InRange(0f, 1f));
                }

                // El anillo de la punta (z = 1) se afina hasta el radio de punta abierta.
                int tipStart = WaterJetTube.Rings * cols;
                for (int s = 0; s <= WaterJetTube.Sides; s++)
                {
                    Vector3 v = vertices[tipStart + s];
                    float radius = Mathf.Sqrt(v.x * v.x + v.y * v.y);
                    Assert.AreEqual(WaterJetTube.TipTaperOpen, radius, Eps);
                }
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void RadiusProfile_SeAbreUnPocoYAfinaLaPunta()
        {
            Assert.AreEqual(1f, WaterJetTube.RadiusProfile(0f, 0.3f), Eps);
            Assert.Greater(WaterJetTube.RadiusProfile(0.6f, 0.3f), 1f);
            Assert.AreEqual(0.3f, WaterJetTube.RadiusProfile(1f, 0.3f), Eps);
            Assert.AreEqual(WaterJetTube.TipTaperHit, WaterJetTube.RadiusProfile(1f, WaterJetTube.TipTaperHit), Eps);
            // Continuo en el comienzo de la punta.
            Assert.AreEqual(WaterJetTube.RadiusProfile(0.7f, 0.3f), WaterJetTube.RadiusProfile(0.7001f, 0.3f), 1e-3f);
        }

        [Test]
        public void EndingFor_CoronaArribaSalpicaduraDeCostadoYAbajoGotasSiNoPega()
        {
            Assert.AreEqual(JetEnding.Crown, WaterJetTube.EndingFor(false, JetAim.Up, true));
            Assert.AreEqual(JetEnding.SideSplash, WaterJetTube.EndingFor(true, JetAim.Side, false));
            Assert.AreEqual(JetEnding.SideSplash, WaterJetTube.EndingFor(true, JetAim.Up, false)); // geiser contra el techo
            Assert.AreEqual(JetEnding.DownSplash, WaterJetTube.EndingFor(true, JetAim.Down, false));
            Assert.AreEqual(JetEnding.Drip, WaterJetTube.EndingFor(false, JetAim.Side, false));
        }
    }
}

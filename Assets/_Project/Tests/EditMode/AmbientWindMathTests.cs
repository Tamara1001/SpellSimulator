using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Rendering;
using SpellSimulator.World.Ambient;

namespace SpellSimulator.Tests
{
    /// <summary>Ambiente vivo: topes por calidad y VR, reparto entre capas, rafagas, zonas y mallas de papel y libro.</summary>
    public class AmbientWindMathTests
    {
        [Test]
        public void ParticleCap_VrIsTheLowest_AndQualityOrdersTheRest()
        {
            int vr = AmbientWindMath.ParticleCap(GraphicsQualityLevel.High, true);
            Assert.AreEqual(AmbientWindMath.CapVr, vr);
            Assert.Less(vr, AmbientWindMath.ParticleCap(GraphicsQualityLevel.Low, false));
            Assert.Less(AmbientWindMath.ParticleCap(GraphicsQualityLevel.Low, false), AmbientWindMath.ParticleCap(GraphicsQualityLevel.Medium, false));
            Assert.Less(AmbientWindMath.ParticleCap(GraphicsQualityLevel.Medium, false), AmbientWindMath.ParticleCap(GraphicsQualityLevel.High, false));
            // El ambiente usa a lo sumo la mitad del presupuesto global de particulas de VR.
            Assert.LessOrEqual(vr * 2, ParticleBudget.VrMaxAlive);
        }

        [Test]
        public void Split_NeverExceedsCap_AndKeepsOneEach()
        {
            var weights = new[] { 0.62f, 0.3f, 0.08f };
            var result = new int[3];
            foreach (int cap in new[] { 3, 10, 90, 150, 300 })
            {
                AmbientWindMath.Split(cap, weights, result);
                int sum = result[0] + result[1] + result[2];
                Assert.LessOrEqual(sum, cap, "tope " + cap);
                foreach (int n in result) Assert.GreaterOrEqual(n, 1);
                Assert.GreaterOrEqual(result[0], result[2]);
            }
        }

        [Test]
        public void Direction_IsHorizontal_AndWandersWithinRange()
        {
            Vector3 baseDir = new Vector3(1f, 0f, 0f);
            for (float t = 0f; t < 300f; t += 7.3f)
            {
                Vector3 d = AmbientWindMath.Direction(t, baseDir, 25f, 90f);
                Assert.AreEqual(0f, d.y, 1e-5f);
                Assert.AreEqual(1f, d.magnitude, 1e-4f);
                Assert.LessOrEqual(Vector3.Angle(baseDir, d), 25.5f);
            }
            Assert.AreEqual(Vector3.right, AmbientWindMath.Direction(0f, Vector3.up, 0f, 90f));
        }

        [Test]
        public void GustEnvelope_StartsAndEndsCalm_PeaksInTheMiddle()
        {
            Assert.AreEqual(0f, AmbientWindMath.GustEnvelope(0f));
            Assert.AreEqual(0f, AmbientWindMath.GustEnvelope(1f));
            Assert.AreEqual(0f, AmbientWindMath.GustEnvelope(-0.5f));
            Assert.Greater(AmbientWindMath.GustEnvelope(0.35f), 0.85f);
            Assert.Less(AmbientWindMath.GustEnvelope(0.05f), AmbientWindMath.GustEnvelope(0.2f));
            Assert.Greater(AmbientWindMath.GustEnvelope(0.6f), AmbientWindMath.GustEnvelope(0.9f));
            for (float t = 0f; t <= 1f; t += 0.01f) Assert.LessOrEqual(AmbientWindMath.GustEnvelope(t), 1f);
        }

        [Test]
        public void NextGustDelay_StaysInRange()
        {
            Assert.AreEqual(8f, AmbientWindMath.NextGustDelay(0f, 8f, 20f), 1e-5f);
            Assert.AreEqual(20f, AmbientWindMath.NextGustDelay(1f, 8f, 20f), 1e-5f);
            Assert.AreEqual(20f, AmbientWindMath.NextGustDelay(3f, 8f, 20f), 1e-5f);
        }

        [Test]
        public void Split_FourLayers_FitsTheVrCap()
        {
            var result = new int[4];
            AmbientWindMath.Split(AmbientWindMath.CapVr, new[] { 0.52f, 0.25f, 0.07f, 0.16f }, result);
            Assert.LessOrEqual(result[0] + result[1] + result[2] + result[3], AmbientWindMath.CapVr);
            Assert.Greater(result[3], result[2], "el polvo pesa mas que las plumas");
        }

        [Test]
        public void Sheet_IsThinTwoSided_WithInkNormalsAndLines()
        {
            Mesh m = AmbientMeshes.Sheet(0.24f, 0.32f, 0.025f, 4);
            Assert.AreEqual(0.24f, m.bounds.size.x, 0.01f);
            Assert.AreEqual(0.32f, m.bounds.size.z, 0.01f);
            Assert.Less(m.bounds.size.y, 0.05f);
            // 4 columnas x 2 caras x 2 triangulos + 4 renglones x 2 triangulos.
            Assert.AreEqual(4 * 2 * 2 + 4 * 2, m.triangles.Length / 3);
            foreach (Vector4 t in m.tangents) Assert.AreEqual(AmbientMeshes.InkNormalMarker, t.w);
            Object.DestroyImmediate(m);
        }

        [Test]
        public void Book_HasItsSize_CoverColorAndOutwardNormals()
        {
            var size = new Vector3(0.34f, 0.08f, 0.46f);
            var cover = new Color(0.62f, 0.2f, 0.18f);
            Mesh m = AmbientMeshes.Book(size, cover);
            Assert.AreEqual(size.x, m.bounds.size.x, 1e-3f);
            Assert.AreEqual(size.y, m.bounds.size.y, 1e-3f);
            Assert.AreEqual(size.z, m.bounds.size.z, 1e-3f);
            Assert.Contains(cover, m.colors);
            // Las caras de arriba del libro miran hacia arriba (winding correcto: no se ven desde adentro).
            Vector3[] v = m.vertices, n = m.normals;
            bool topUp = false;
            for (int i = 0; i < v.Length; i++) if (v[i].y > size.y / 2f - 1e-4f && n[i].y > 0.9f) topUp = true;
            Assert.IsTrue(topUp);
            foreach (Vector4 t in m.tangents) Assert.AreEqual(AmbientMeshes.InkNormalMarker, t.w);
            Object.DestroyImmediate(m);
        }

        [Test]
        public void LakeShorePoint_LiesOnTheEllipse_TowardThePlayer()
        {
            Vector2 c = new Vector2(-34f, -16f), r = new Vector2(16f, 11f);
            foreach (Vector2 from in new[] { new Vector2(0f, -16f), new Vector2(-34f, 10f), new Vector2(-10f, 5f), new Vector2(-60f, -40f) })
            {
                Vector2 p = AmbientWindMath.LakeShorePoint(c, r, from, 1f);
                Vector2 q = p - c;
                Assert.AreEqual(1f, q.x * q.x / (r.x * r.x) + q.y * q.y / (r.y * r.y), 1e-3f, "sobre la orilla");
                Assert.Greater(Vector2.Dot(q, from - c), 0f, "del lado del jugador");
            }
            Vector2 out1 = AmbientWindMath.LakeShorePoint(c, r, new Vector2(0f, -16f), 1.1f);
            Assert.AreEqual(c.x + r.x * 1.1f, out1.x, 1e-3f);
            Assert.AreEqual(c + Vector2.right * r.x, AmbientWindMath.LakeShorePoint(c, r, c, 1f));
        }

        [Test]
        public void Split_FiveLayers_FitsEveryCap()
        {
            var w = new[] { 0.47f, 0.22f, 0.06f, 0.14f, 0.11f };
            var result = new int[5];
            foreach (int cap in new[] { AmbientWindMath.CapVr, AmbientWindMath.CapLow, AmbientWindMath.CapMedium, AmbientWindMath.CapHigh })
            {
                AmbientWindMath.Split(cap, w, result);
                int sum = 0;
                foreach (int n in result) { sum += n; Assert.GreaterOrEqual(n, 1); }
                Assert.LessOrEqual(sum, cap);
            }
        }

        [Test]
        public void ZoneWeight_FullInside_OffFarAway()
        {
            Assert.AreEqual(1f, AmbientWindMath.ZoneWeight(10f, 40f, 55f));
            Assert.AreEqual(0f, AmbientWindMath.ZoneWeight(60f, 40f, 55f));
            float mid = AmbientWindMath.ZoneWeight(47.5f, 40f, 55f);
            Assert.Greater(mid, 0.3f);
            Assert.Less(mid, 0.7f);
            Assert.AreEqual(1f, AmbientWindMath.ZoneWeight(5f, 5f, 5f));
            Assert.AreEqual(0f, AmbientWindMath.ZoneWeight(6f, 5f, 5f));
        }
    }
}

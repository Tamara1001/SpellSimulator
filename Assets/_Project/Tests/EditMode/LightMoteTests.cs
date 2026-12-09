using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.Rendering;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>luz24: motas de luz (tamaño y color sobre la vida, topes de Quest), vidrio de los faroles y llenado del farol.</summary>
    public class LightMoteTests
    {
        [Test]
        public void Mota_NaceChicaSeAbreYSeApaga()
        {
            Assert.AreEqual(0.35f, LightMoteRules.SizeOverLife(0f), 1e-4f);
            Assert.AreEqual(1.1f, LightMoteRules.SizeOverLife(0.15f), 1e-4f);
            Assert.AreEqual(0f, LightMoteRules.SizeOverLife(1f), 1e-4f);
            Assert.Less(LightMoteRules.SizeOverLife(0.45f), LightMoteRules.SizeOverLife(0.7f), "respira antes de apagarse");
        }

        [Test]
        public void Mota_CalidaYTransparenteEnLasPuntas()
        {
            Assert.AreEqual(0f, LightMoteRules.ColorOverLife(0f).a, 1e-4f);
            Assert.AreEqual(0f, LightMoteRules.ColorOverLife(1f).a, 1e-4f);
            Assert.AreEqual(1f, LightMoteRules.ColorOverLife(0.12f).a, 1e-4f);
            for (float t = 0f; t <= 1f; t += 0.1f)
            {
                Color c = LightMoteRules.ColorOverLife(t);
                Assert.That(c.r >= c.g && c.g >= c.b, $"cálido en t={t}");
            }
            Assert.Less(LightMoteRules.ColorOverLife(1f).b, LightMoteRules.ColorOverLife(0f).b, "amarillea al apagarse");
        }

        [Test]
        public void Mota_TopesDeQuest()
        {
            Assert.LessOrEqual(LightMoteRules.MotesPerTrack + LightMoteRules.SparksPerTrack, 300);
            Assert.LessOrEqual(LightMoteRules.TrailMotes + LightMoteRules.TrailSparks, 150);
        }

        [Test]
        public void Vidrio_EnLaUltimaSubmallaConMarca()
        {
            var b = new LowPolyMesh();
            b.Box(Matrix4x4.identity, Vector3.one, Color.gray);
            b.BeginGlass();
            b.Tri(Vector3.zero, Vector3.up, Vector3.right, Color.white);
            b.EndGlass();
            b.Tri(Vector3.zero, Vector3.forward, Vector3.up, Color.gray);
            var mesh = b.Build("TestGlass");
            Assert.AreEqual(2, mesh.subMeshCount);
            Assert.AreEqual(39, mesh.GetTriangles(0).Length, "la caja y el triángulo de después quedan en la submalla normal");
            Assert.AreEqual(3, mesh.GetTriangles(1).Length);
            Assert.IsTrue(LanternGlassSetup.HasGlass(mesh));
            Object.DestroyImmediate(mesh);

            var plain = new LowPolyMesh();
            plain.Box(Matrix4x4.identity, Vector3.one, Color.gray);
            plain.NextSubmesh();
            plain.Box(Matrix4x4.identity, Vector3.one * 0.5f, Color.gray);
            var two = plain.Build("TestTwo");
            Assert.IsFalse(LanternGlassSetup.HasGlass(two), "dos submallas sin vidrio (tronco y copa) no cuentan");
            Object.DestroyImmediate(two);
        }

        [Test]
        public void Farol_SeLlenaDeLuz()
        {
            Assert.AreEqual(TutorialLampGlow.FillStart, TutorialLampGlow.FillScale(0f), 1e-4f);
            Assert.AreEqual(TutorialLampGlow.FillPeak, TutorialLampGlow.FillScale(TutorialLampGlow.FillPeakAt), 1e-4f);
            Assert.AreEqual(1f, TutorialLampGlow.FillScale(1f), 1e-4f);
            Assert.Less(TutorialLampGlow.FillScale(0.2f), TutorialLampGlow.FillScale(0.5f), "crece");
        }
    }
}

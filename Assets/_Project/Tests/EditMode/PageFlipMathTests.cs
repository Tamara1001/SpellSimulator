using NUnit.Framework;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    public class PageFlipMathTests
    {
        private const float W = 0.24f, H = 0.16f; // borde libre en x = 0,24 (cuaderno M: medio alto 0,16)

        [Test]
        public void ZonaDeAgarre_EsElBordeLibreYUnPocoAfuera()
        {
            Assert.IsTrue(PageFlipMath.InGrabZone(W - 0.02f, 0f, 0f, W, H), "sobre la hoja, cerca del borde");
            Assert.IsTrue(PageFlipMath.InGrabZone(W + 0.02f, 0f, 0f, W, H), "justo afuera del canto");
            Assert.IsTrue(PageFlipMath.InGrabZone(W, -H - 0.01f, 0f, W, H), "esquina de abajo");
            Assert.IsTrue(PageFlipMath.InGrabZone(W, H, 0.04f, W, H), "esquina de arriba, mano un poco delante");
        }

        [Test]
        public void ZonaDeAgarre_NoEsElMedioNiLejos()
        {
            Assert.IsFalse(PageFlipMath.InGrabZone(W * 0.5f, 0f, 0f, W, H), "medio de la hoja: ahí se dibuja");
            Assert.IsFalse(PageFlipMath.InGrabZone(W + 0.06f, 0f, 0f, W, H), "lejos del canto");
            Assert.IsFalse(PageFlipMath.InGrabZone(W, 0f, 0.08f, W, H), "lejos del plano");
            Assert.IsFalse(PageFlipMath.InGrabZone(W, H + 0.06f, 0f, W, H), "por encima de la hoja");
        }

        [Test]
        public void AlturaAgarrada_VaDeMenosUnoAUno()
        {
            Assert.AreEqual(0f, PageFlipMath.GrabHeight(0f, H), 1e-4f);
            Assert.AreEqual(-1f, PageFlipMath.GrabHeight(-H - 0.03f, H), 1e-4f);
            Assert.AreEqual(0.5f, PageFlipMath.GrabHeight(H * 0.5f, H), 1e-4f);
            Assert.AreEqual(0f, PageFlipMath.GrabHeight(0.1f, 0f), 1e-4f);
        }

        [Test]
        public void Hoja_ApoyadaOPasadaEsPlana()
        {
            for (float u = 0f; u <= 1f; u += 0.25f)
            {
                Assert.AreEqual(0f, PageFlipMath.SegmentAngle(0f, u, 1f, -1f, true), 1e-3f);
                Assert.AreEqual(180f, PageFlipMath.SegmentAngle(180f, u, 1f, -1f, true), 1e-3f);
                Assert.AreEqual(0f, PageFlipMath.SegmentAngle(0f, u, -1f, 1f, false), 1e-3f);
            }
        }

        [Test]
        public void Hoja_ElBordeVaAdelanteDelLomo()
        {
            float spine = PageFlipMath.SegmentAngle(90f, 0f, 0f, 0f, true);
            float edge = PageFlipMath.SegmentAngle(90f, 1f, 0f, 0f, true);
            Assert.Greater(edge, spine, "hacia adelante el borde adelanta hacia 180");
            float spineBack = PageFlipMath.SegmentAngle(90f, 0f, 0f, 0f, false);
            float edgeBack = PageFlipMath.SegmentAngle(90f, 1f, 0f, 0f, false);
            Assert.Less(edgeBack, spineBack, "hacia atras el borde adelanta hacia 0");
        }

        [Test]
        public void Hoja_AgarradaDeLaEsquinaSeDoblaEnDiagonal()
        {
            float grabbed = PageFlipMath.SegmentAngle(80f, 1f, -1f, -1f, true);
            float other = PageFlipMath.SegmentAngle(80f, 1f, 1f, -1f, true);
            Assert.Greater(grabbed, other, "la esquina agarrada va adelante de la de arriba");
            Assert.AreEqual(PageFlipMath.SegmentAngle(80f, 0f, -1f, -1f, true), PageFlipMath.SegmentAngle(80f, 0f, 1f, -1f, true), 1e-3f,
                "en el lomo no hay diagonal");
        }

        [Test]
        public void Hoja_NuncaSaleDeCeroA180()
        {
            for (float tip = 0f; tip <= 180f; tip += 15f)
                for (float u = 0f; u <= 1f; u += 0.5f)
                    for (float v = -1f; v <= 1f; v += 1f)
                    {
                        float a = PageFlipMath.SegmentAngle(tip, u, v, -v, tip > 90f);
                        Assert.That(a, Is.InRange(0f, 180f));
                    }
        }

        [Test]
        public void AnguloEnElModelo_SigueLaInclinacionDeLasPaginas()
        {
            Assert.AreEqual(10f, PageFlipMath.DisplayAngle(0f, 10f), 1e-4f);
            Assert.AreEqual(170f, PageFlipMath.DisplayAngle(180f, 10f), 1e-4f);
            Assert.AreEqual(90f, PageFlipMath.DisplayAngle(90f, 10f), 1e-4f);
            Assert.AreEqual(45f, PageFlipMath.DisplayAngle(45f, 0f), 1e-4f);
        }
    }
}

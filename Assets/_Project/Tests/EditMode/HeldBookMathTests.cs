using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    public class HeldBookMathTests
    {
        private const float W = 0.17f, H = 0.23f;

        [Test]
        public void Paso_NoSeSaleDeLasPaginas()
        {
            Assert.AreEqual(1, HeldBookMath.Step(0, 1, 5));
            Assert.AreEqual(0, HeldBookMath.Step(0, -1, 5));
            Assert.AreEqual(4, HeldBookMath.Step(4, 1, 5));
            Assert.AreEqual(3, HeldBookMath.Step(4, -3, 5));
            Assert.AreEqual(0, HeldBookMath.Step(0, 1, 0));
        }

        [Test]
        public void AnguloDeLaHoja_SigueALaYema()
        {
            Assert.AreEqual(0f, HeldBookMath.LeafAngle(new Vector3(0.15f, 0f, 0f)), 0.01f);
            Assert.AreEqual(90f, HeldBookMath.LeafAngle(new Vector3(0f, 0f, -0.1f)), 0.01f);
            Assert.AreEqual(180f, HeldBookMath.LeafAngle(new Vector3(-0.15f, 0f, 0f)), 0.01f);
            Assert.AreEqual(45f, HeldBookMath.LeafAngle(new Vector3(0.1f, 0.05f, -0.1f)), 0.01f);
        }

        [Test]
        public void AnguloDeLaHoja_DetrasDelLibroQuedaApoyada()
        {
            Assert.AreEqual(0f, HeldBookMath.LeafAngle(new Vector3(0.1f, 0f, 0.05f)), 0.01f);
            Assert.AreEqual(180f, HeldBookMath.LeafAngle(new Vector3(-0.1f, 0f, 0.05f)), 0.01f);
        }

        [Test]
        public void SoltarLaHoja_PasaSoloSiCruzoElCanto()
        {
            Assert.IsTrue(HeldBookMath.Completes(120f, true));
            Assert.IsFalse(HeldBookMath.Completes(60f, true));
            Assert.IsTrue(HeldBookMath.Completes(60f, false));
            Assert.IsFalse(HeldBookMath.Completes(120f, false));
        }

        [Test]
        public void PaginaVisible_CambiaAlCruzarElCanto()
        {
            Assert.AreEqual(2, HeldBookMath.VisibleSpread(2, 3, 80f, true));
            Assert.AreEqual(3, HeldBookMath.VisibleSpread(2, 3, 100f, true));
            Assert.AreEqual(2, HeldBookMath.VisibleSpread(2, 1, 100f, false));
            Assert.AreEqual(1, HeldBookMath.VisibleSpread(2, 1, 80f, false));
            Assert.AreEqual(4, HeldBookMath.VisibleSpread(4, 4, 170f, true));
        }

        [Test]
        public void Animacion_ArrancaYLlega()
        {
            Assert.AreEqual(0f, HeldBookMath.AnimatedAngle(0f, 180f, 0f), 0.001f);
            Assert.AreEqual(90f, HeldBookMath.AnimatedAngle(0f, 180f, 0.5f), 0.001f);
            Assert.AreEqual(180f, HeldBookMath.AnimatedAngle(0f, 180f, 2f), 0.001f);
        }

        [Test]
        public void Esquina_SoloAbajoAfueraYApoyado()
        {
            Assert.IsTrue(HeldBookMath.InCorner(new Vector3(0.15f, -0.1f, -0.01f), true, W, H));
            Assert.IsTrue(HeldBookMath.InCorner(new Vector3(-0.15f, -0.1f, 0.01f), false, W, H));
            Assert.IsFalse(HeldBookMath.InCorner(new Vector3(-0.15f, -0.1f, 0f), true, W, H), "izquierda no es la esquina derecha");
            Assert.IsFalse(HeldBookMath.InCorner(new Vector3(0.15f, 0.08f, 0f), true, W, H), "arriba no");
            Assert.IsFalse(HeldBookMath.InCorner(new Vector3(0.05f, -0.1f, 0f), true, W, H), "cerca del lomo no");
            Assert.IsFalse(HeldBookMath.InCorner(new Vector3(0.15f, -0.1f, -0.06f), true, W, H), "dedo en el aire no");
        }

        [Test]
        public void Boton_SeTocaApoyando()
        {
            var center = new Vector2(0.085f, -0.08f);
            var size = new Vector2(0.12f, 0.025f);
            Assert.IsTrue(HeldBookMath.Touches(new Vector3(0.09f, -0.085f, -0.01f), center, size));
            Assert.IsFalse(HeldBookMath.Touches(new Vector3(0.09f, -0.12f, 0f), center, size));
            Assert.IsFalse(HeldBookMath.Touches(new Vector3(0.09f, -0.085f, -0.05f), center, size));
        }

        [Test]
        public void Rayo_CortaElPlanoDeLasHojas()
        {
            Assert.IsTrue(HeldBookMath.RayOnPage(new Vector3(0.05f, 0.02f, -0.5f), Vector3.forward, 2f, out Vector3 hit));
            Assert.AreEqual(0.05f, hit.x, 0.0001f);
            Assert.AreEqual(0.02f, hit.y, 0.0001f);
            Assert.IsFalse(HeldBookMath.RayOnPage(new Vector3(0f, 0f, -0.5f), Vector3.back, 2f, out _), "hacia atras");
            Assert.IsFalse(HeldBookMath.RayOnPage(new Vector3(0f, 0f, -0.5f), Vector3.right, 2f, out _), "paralelo");
            Assert.IsFalse(HeldBookMath.RayOnPage(new Vector3(0f, 0f, -3f), Vector3.forward, 2f, out _), "muy lejos");
        }

        [Test]
        public void Legibilidad_GradosVisuales()
        {
            // 4 mm a 40 cm ~ 0,57 grados: legible en el Quest 3 (~25 px por grado).
            Assert.AreEqual(0.573f, HeldBookMath.VisualDegrees(0.004f, 0.4f), 0.01f);
            Assert.Greater(HeldBookMath.VisualDegrees(0.004f, 0.4f), HeldBookMath.MinCapDegrees);
        }

        [Test]
        public void Grip_ToqueCortoDejaElLibroEnLaMano()
        {
            Assert.IsFalse(HeldBookMath.ClosesOnRelease(0.1f, false));
            Assert.IsTrue(HeldBookMath.ClosesOnRelease(1f, false));
            Assert.IsFalse(HeldBookMath.ClosesOnRelease(1f, true));
        }
    }
}

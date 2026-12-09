using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>Paneles flotantes delante de una pared (tanda paneles24).</summary>
    public class PanelPlacementMathTests
    {
        private const float M = PanelPlacementMath.WallMargin, Min = PanelPlacementMath.MinDistance;

        [Test]
        public void SinPared_QuedaDondeSePenso()
        {
            float d = PanelPlacementMath.Fit(1.3f, float.PositiveInfinity, Min, M, out float scale, out bool fits);
            Assert.AreEqual(1.3f, d, 1e-5f);
            Assert.AreEqual(1f, scale, 1e-5f);
            Assert.IsTrue(fits);
        }

        [Test]
        public void ParedCerca_SeAcercaDelanteYSeAchicaEnProporcion()
        {
            float d = PanelPlacementMath.Fit(1.3f, 0.9f, Min, M, out float scale, out bool fits);
            Assert.AreEqual(0.9f - M, d, 1e-5f);
            Assert.Less(d, 0.9f, "queda delante de la pared");
            Assert.AreEqual(d / 1.3f, scale, 1e-5f, "mismo tamaño angular");
            Assert.IsTrue(fits);
        }

        [Test]
        public void ParedPegada_NoBajaDelMinimoYAvisaQueNoEntra()
        {
            float d = PanelPlacementMath.Fit(1.3f, 0.2f, Min, M, out float scale, out bool fits);
            Assert.AreEqual(Min, d, 1e-5f);
            Assert.IsFalse(fits);
            Assert.GreaterOrEqual(scale, PanelPlacementMath.MinScale);
        }

        [Test]
        public void Direccion_AlFrenteSiEntraAcercandolo()
        {
            float[] c = { 0.6f, 5f, 5f, 5f, 5f, 5f, 5f, 5f, 5f, 5f };
            Assert.AreEqual(0, PanelPlacementMath.BestDirection(c, c.Length, 1.3f, Min, M));
        }

        [Test]
        public void Direccion_SiAlFrenteNoEntra_ElGiroMasChicoQueEntraEntero()
        {
            //              0     30    -30   60    -60   90 ...
            float[] c = { 0.2f, 0.3f, 0.9f, 2f,   2f,   2f, 2f, 2f, 2f, 2f };
            // -30 entra acercado pero 60 entra entero: gana el que entra entero.
            Assert.AreEqual(3, PanelPlacementMath.BestDirection(c, c.Length, 1.3f, Min, M));
        }

        [Test]
        public void Direccion_SinNingunoEntero_ElPrimeroQueEntraAcercado()
        {
            float[] c = { 0.2f, 0.3f, 0.7f, 0.9f, 0.3f, 0.3f, 0.3f, 0.3f, 0.3f, 0.3f };
            Assert.AreEqual(2, PanelPlacementMath.BestDirection(c, c.Length, 1.3f, Min, M));
        }

        [Test]
        public void Direccion_TodoTapado_ElMasLibre()
        {
            float[] c = { 0.1f, 0.2f, 0.15f, 0.3f, 0.25f, 0.1f, 0.1f, 0.1f, 0.1f, 0.1f };
            Assert.AreEqual(3, PanelPlacementMath.BestDirection(c, c.Length, 1.3f, Min, M));
        }

        [Test]
        public void Yaw_IdaYVuelta()
        {
            Assert.AreEqual(0f, PanelPlacementMath.YawOf(Vector3.forward), 1e-4f);
            Assert.AreEqual(90f, PanelPlacementMath.YawOf(Vector3.right), 1e-4f);
            Assert.AreEqual(0f, PanelPlacementMath.YawOf(Vector3.up), 1e-4f, "mirando arriba no hay yaw");
            Vector3 d = PanelPlacementMath.Direction(-60f);
            Assert.AreEqual(-60f, PanelPlacementMath.YawOf(d), 1e-3f);
            Assert.AreEqual(1f, d.magnitude, 1e-4f);
            Assert.AreEqual(0f, d.y);
        }

        [Test]
        public void Escala_NoPasaDeUnoNiBajaDelMinimo()
        {
            Assert.AreEqual(1f, PanelPlacementMath.ScaleFor(2f, 1.3f));
            Assert.AreEqual(PanelPlacementMath.MinScale, PanelPlacementMath.ScaleFor(0.01f, 1.3f));
        }
    }
}

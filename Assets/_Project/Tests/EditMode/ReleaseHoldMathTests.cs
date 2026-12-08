using NUnit.Framework;
using SpellSimulator.Core;

namespace SpellSimulator.Tests
{
    public class ReleaseHoldMathTests
    {
        [Test]
        public void Toque_Suelta()
        {
            Assert.AreEqual(ReleaseHoldMath.Outcome.Drop, ReleaseHoldMath.Evaluate(0.12f, false));
        }

        [Test]
        public void ApretadoAntesDelUmbral_NoDecide()
        {
            Assert.AreEqual(ReleaseHoldMath.Outcome.Pending, ReleaseHoldMath.Evaluate(0.2f, true));
        }

        [Test]
        public void LlegarAlUmbral_Flota_AunqueSeSuelteEseCuadro()
        {
            float t = ReleaseHoldMath.HoldToFloatSeconds;
            Assert.AreEqual(ReleaseHoldMath.Outcome.Float, ReleaseHoldMath.Evaluate(t, true));
            Assert.AreEqual(ReleaseHoldMath.Outcome.Float, ReleaseHoldMath.Evaluate(t + 0.01f, false));
        }

        [Test]
        public void ManoRapida_NuncaFlota_YAlSoltarArroja()
        {
            float t = ReleaseHoldMath.HoldToFloatSeconds;
            Assert.AreEqual(ReleaseHoldMath.Outcome.Pending, ReleaseHoldMath.Evaluate(t + 0.5f, true, true), "envion largo con el boton apretado");
            Assert.AreEqual(ReleaseHoldMath.Outcome.Drop, ReleaseHoldMath.Evaluate(t + 0.5f, false, true), "al soltar: se arroja con la mano");
            Assert.AreEqual(ReleaseHoldMath.Outcome.Float, ReleaseHoldMath.Evaluate(t, true, false), "con la mano quieta sigue flotando");
        }

        [Test]
        public void Tiro_DesdeLaVelocidadMinima()
        {
            Assert.IsTrue(ReleaseHoldMath.IsThrowMotion(1.2f, 1f));
            Assert.IsTrue(ReleaseHoldMath.IsThrowMotion(1f, 1f));
            Assert.IsFalse(ReleaseHoldMath.IsThrowMotion(0.4f, 1f));
        }

        [Test]
        public void Carga_VaDeCeroAUno()
        {
            Assert.AreEqual(0f, ReleaseHoldMath.Charge(0f), 1e-5f);
            Assert.AreEqual(0.5f, ReleaseHoldMath.Charge(ReleaseHoldMath.HoldToFloatSeconds * 0.5f), 1e-5f);
            Assert.AreEqual(1f, ReleaseHoldMath.Charge(5f), 1e-5f);
            Assert.AreEqual(0.4f, ReleaseHoldMath.HoldToFloatSeconds, 1e-6f, "umbral elegido por Tamara");
        }
    }
}

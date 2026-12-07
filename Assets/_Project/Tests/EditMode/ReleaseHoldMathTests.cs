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
        public void Carga_VaDeCeroAUno()
        {
            Assert.AreEqual(0f, ReleaseHoldMath.Charge(0f), 1e-5f);
            Assert.AreEqual(0.5f, ReleaseHoldMath.Charge(ReleaseHoldMath.HoldToFloatSeconds * 0.5f), 1e-5f);
            Assert.AreEqual(1f, ReleaseHoldMath.Charge(5f), 1e-5f);
            Assert.AreEqual(0.4f, ReleaseHoldMath.HoldToFloatSeconds, 1e-6f, "umbral elegido por Tamara");
        }
    }
}

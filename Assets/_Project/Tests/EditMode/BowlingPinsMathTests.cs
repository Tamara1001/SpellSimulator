using NUnit.Framework;
using SpellSimulator.World;

namespace SpellSimulator.Tests.EditMode
{
    public class BowlingPinsMathTests
    {
        [Test]
        public void UnBoloCaeSiSeInclinaOSeCorre()
        {
            Assert.IsFalse(BowlingPinsMath.IsDown(10f, 0.05f), "tambalear no es caer");
            Assert.IsTrue(BowlingPinsMath.IsDown(85f, 0.1f), "acostado");
            Assert.IsTrue(BowlingPinsMath.IsDown(5f, 0.6f), "empujado lejos aunque siga parado");
        }

        [Test]
        public void HechoConLaMitadYSeParanALosSeisSegundos()
        {
            Assert.IsFalse(BowlingPinsMath.IsDone(2, 6));
            Assert.IsTrue(BowlingPinsMath.IsDone(3, 6));
            Assert.IsFalse(BowlingPinsMath.IsDone(0, 0));
            Assert.IsFalse(BowlingPinsMath.ShouldReset(100f, -1f), "sin caídos no se paran");
            Assert.IsFalse(BowlingPinsMath.ShouldReset(105.9f, 100f));
            Assert.IsTrue(BowlingPinsMath.ShouldReset(106f, 100f));
        }
    }
}

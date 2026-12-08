using NUnit.Framework;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>Campana colgada de la torre (KI-205): cuentas puras.</summary>
    public class BellMathTests
    {
        [Test]
        public void Rings_OnlyWithAHitAndAfterTheCooldown()
        {
            Assert.IsFalse(BellMath.ShouldRing(0.3f, 0.6f, 5f, 0f, 0.18f), "un roce no suena");
            Assert.IsTrue(BellMath.ShouldRing(1f, 0.6f, 5f, 0f, 0.18f));
            Assert.IsFalse(BellMath.ShouldRing(1f, 0.6f, 5.1f, 5f, 0.18f), "rebote inmediato");
        }

        [Test]
        public void Volume_GrowsWithTheHit()
        {
            Assert.Less(BellMath.Volume(0.6f, 0.6f, 3f), BellMath.Volume(2f, 0.6f, 3f));
            Assert.AreEqual(1f, BellMath.Volume(5f, 0.6f, 3f), 1e-5f);
        }
    }
}

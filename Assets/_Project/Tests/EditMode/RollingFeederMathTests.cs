using NUnit.Framework;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>Rampa de troncos del taller de piedra (KI-203): reglas puras.</summary>
    public class RollingFeederMathTests
    {
        [Test]
        public void Release_WaitsTheIntervalAndNeedsThePlayerNear()
        {
            Assert.IsFalse(RollingFeederMath.ShouldRelease(10f, 5f, 7f, 4f, 30f));
            Assert.IsTrue(RollingFeederMath.ShouldRelease(12f, 5f, 7f, 4f, 30f));
            Assert.IsFalse(RollingFeederMath.ShouldRelease(12f, 5f, 7f, 31f * 31f, 30f));
        }

        [Test]
        public void Recycle_ByAgeFallOrStillness()
        {
            Assert.IsFalse(RollingFeederMath.ShouldRecycle(3f, 16f, 0f, -20f, 1f, 4f));
            Assert.IsTrue(RollingFeederMath.ShouldRecycle(16f, 16f, 0f, -20f, 0f, 4f));
            Assert.IsTrue(RollingFeederMath.ShouldRecycle(3f, 16f, -21f, -20f, 0f, 4f));
            Assert.IsTrue(RollingFeederMath.ShouldRecycle(3f, 16f, 0f, -20f, 4f, 4f));
        }
    }
}

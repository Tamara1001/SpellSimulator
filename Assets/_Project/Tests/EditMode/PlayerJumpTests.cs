using NUnit.Framework;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>KI-192: el salto sube ~1 m (+20 % sobre los ~0,83 m del impulso viejo de 5 con gravedad -15).</summary>
    public class PlayerJumpTests
    {
        [Test]
        public void Jump_ReachesOneMeter_TwentyPercentHigherThanBefore()
        {
            const float g = -15f;
            float v = PlayerMovement.JumpSpeed(PlayerMovement.JumpHeight, g);
            float apex = v * v / (2f * 15f);
            Assert.AreEqual(1.0f, apex, 1e-3f);
            float before = 5f * 5f / (2f * 15f);
            Assert.AreEqual(1.2f, apex / before, 0.01f);
            Assert.AreEqual(0f, PlayerMovement.JumpSpeed(-1f, g), 1e-6f);
        }
    }
}

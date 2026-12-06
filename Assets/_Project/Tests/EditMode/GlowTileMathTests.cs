using NUnit.Framework;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    public class GlowTileMathTests
    {
        [Test]
        public void AntesDePisarYAlFinal_Apagada()
        {
            Assert.AreEqual(0f, GlowTileMath.Glow(-1f));
            Assert.AreEqual(0f, GlowTileMath.Glow(GlowTileMath.TotalSeconds));
            Assert.IsTrue(GlowTileMath.Done(GlowTileMath.TotalSeconds));
            Assert.IsFalse(GlowTileMath.Done(0f));
        }

        [Test]
        public void SubeRapidoYSeSostiene()
        {
            Assert.AreEqual(0.5f, GlowTileMath.Glow(GlowTileMath.RiseSeconds * 0.5f), 1e-4f);
            Assert.AreEqual(1f, GlowTileMath.Glow(GlowTileMath.RiseSeconds));
            Assert.AreEqual(1f, GlowTileMath.Glow(GlowTileMath.RiseSeconds + GlowTileMath.HoldSeconds));
        }

        [Test]
        public void SeApagaDeFormaMonotona()
        {
            float prev = 1f;
            for (float t = GlowTileMath.RiseSeconds + GlowTileMath.HoldSeconds; t < GlowTileMath.TotalSeconds; t += 0.1f)
            {
                float g = GlowTileMath.Glow(t);
                Assert.LessOrEqual(g, prev + 1e-5f);
                Assert.GreaterOrEqual(g, 0f);
                prev = g;
            }
        }
    }
}

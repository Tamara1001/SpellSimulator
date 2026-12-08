using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Reactions;

namespace SpellSimulator.Tests
{
    /// <summary>Follaje que arde: se oscurece apenas agarra fuego y termina casi en el color de carbon, sin tocar el alfa.</summary>
    public class FoliageBurnTests
    {
        private static readonly Color Leaf = new Color(0.6f, 0.9f, 0.4f, 0.8f);
        private static readonly Color Char = new Color(0.08f, 0.06f, 0.05f);

        [Test]
        public void CharTint_FreshIsTheBaseColor()
        {
            Assert.AreEqual(Leaf, FoliageBurn.CharTint(Leaf, Char, 0f));
        }

        [Test]
        public void CharTint_DarkensFastAndMonotonically()
        {
            float previous = float.MaxValue;
            for (int i = 0; i <= 10; i++)
            {
                Color c = FoliageBurn.CharTint(Leaf, Char, i / 10f);
                float luma = c.r + c.g + c.b;
                Assert.LessOrEqual(luma, previous + 1e-5f);
                previous = luma;
                Assert.AreEqual(Leaf.a, c.a, 1e-5f);
            }
            // A mitad del quemado ya recorrio mas de la mitad del camino al carbon (se nota enseguida).
            Color half = FoliageBurn.CharTint(Leaf, Char, 0.5f);
            Assert.Less(half.g, Mathf.Lerp(Leaf.g, Char.g, 0.5f));
            Color done = FoliageBurn.CharTint(Leaf, Char, 1f);
            Assert.Less(done.g, 0.15f);
        }
    }
}

using NUnit.Framework;
using SpellSimulator.Reactions;
using UnityEngine;

namespace SpellSimulator.Tests
{
    /// <summary>Pruebas de <see cref="UnderwaterMath"/> (efecto bajo el agua).</summary>
    public class UnderwaterMathTests
    {
        [Test]
        public void Step_FadesInAndOutInFadeSeconds()
        {
            float b = 0f;
            for (int i = 0; i < 3; i++) b = UnderwaterMath.Step(b, 1f, 0.1f);
            Assert.AreEqual(1f, b, 1e-4f);
            b = UnderwaterMath.Step(b, 0f, 0.15f);
            Assert.AreEqual(0.5f, b, 1e-4f);
        }

        [Test]
        public void Depth_CountsOnlyBelowTheSurfaceMargin()
        {
            Assert.LessOrEqual(UnderwaterMath.Depth(-1.3f, -1.3f), 0f);
            Assert.Greater(UnderwaterMath.Depth(-2.3f, -1.3f), 0.9f);
        }

        [Test]
        public void FogAndColor_GetDenserAndDarkerWithDepth()
        {
            Assert.Less(UnderwaterMath.FogEnd(4f, false), UnderwaterMath.FogEnd(0.1f, false));
            Assert.Less(UnderwaterMath.FogEnd(1f, true), UnderwaterMath.FogEnd(1f, false));
            Color shallow = UnderwaterMath.FogColor(0f), deep = UnderwaterMath.FogColor(10f);
            Assert.Greater(shallow.grayscale, deep.grayscale);
            Assert.Greater(deep.b, deep.r);
        }

        [Test]
        public void Cutoff_GoesFromDryToMuffled()
        {
            Assert.AreEqual(UnderwaterMath.CutoffDry, UnderwaterMath.Cutoff(0f), 1f);
            Assert.AreEqual(UnderwaterMath.CutoffWet, UnderwaterMath.Cutoff(1f), 1f);
            float mid = UnderwaterMath.Cutoff(0.5f);
            Assert.Less(mid, 6000f);
            Assert.Greater(mid, 2000f);
        }

        [Test]
        public void Bubbles_AreFewerInVr()
        {
            Assert.Less(UnderwaterMath.MaxBubbles(true), UnderwaterMath.MaxBubbles(false));
            Assert.Less(UnderwaterMath.BubbleRate(true), UnderwaterMath.BubbleRate(false));
        }
    }
}

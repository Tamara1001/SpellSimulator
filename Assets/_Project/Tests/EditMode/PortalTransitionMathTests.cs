using NUnit.Framework;
using SpellSimulator.Rendering;

namespace SpellSimulator.Tests
{
    /// <summary>Curva del efecto de pantalla al cruzar un portal: apagado fuera de rango, pico al principio y se disuelve.</summary>
    public class PortalTransitionMathTests
    {
        [Test]
        public void Strength_IsZero_OutsideTheEffect()
        {
            Assert.AreEqual(0f, PortalTransitionMath.Strength(-0.1f));
            Assert.AreEqual(0f, PortalTransitionMath.Strength(PortalTransitionMath.Duration));
            Assert.AreEqual(0f, PortalTransitionMath.Strength(float.PositiveInfinity));
            Assert.AreEqual(0f, PortalTransitionMath.Strength(0f), 1e-5f);
        }

        [Test]
        public void Strength_PeaksEarly_ThenFadesMonotonically()
        {
            Assert.AreEqual(1f, PortalTransitionMath.Strength(0.2f), 1e-5f);
            float prev = 1f;
            for (float t = 0.3f; t < PortalTransitionMath.Duration; t += 0.05f)
            {
                float s = PortalTransitionMath.Strength(t);
                Assert.LessOrEqual(s, prev + 1e-5f);
                prev = s;
            }
            Assert.Less(PortalTransitionMath.Strength(PortalTransitionMath.Duration - 0.02f), 0.01f);
        }

        [Test]
        public void Phase_IsClamped()
        {
            Assert.AreEqual(0f, PortalTransitionMath.Phase(-1f));
            Assert.AreEqual(0.5f, PortalTransitionMath.Phase(PortalTransitionMath.Duration * 0.5f), 1e-5f);
            Assert.AreEqual(1f, PortalTransitionMath.Phase(10f));
        }
    }
}

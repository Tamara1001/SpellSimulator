using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Output;

namespace SpellSimulator.Tests
{
    /// <summary>Masa de agua que flota sobre el sello (Plan W c).</summary>
    public class WaterOrbMathTests
    {
        [Test]
        public void Radius_GrowsWithInk_AndStaysInRange()
        {
            float normal = WaterOrbMath.Radius(1f, 1f);
            Assert.Greater(WaterOrbMath.Radius(1f, 3f), normal, "la tinta poderosa la agranda");
            Assert.AreEqual(WaterOrbMath.MinRadius, WaterOrbMath.Radius(0.01f, 1f), 1e-5f);
            Assert.AreEqual(WaterOrbMath.MaxRadius, WaterOrbMath.Radius(50f, 5f), 1e-5f);
        }

        [Test]
        public void Wobble_KeepsVolume_AndIsStillWhenCalm()
        {
            for (float t = 0f; t < 3f; t += 0.37f)
            {
                Vector3 s = WaterOrbMath.Wobble(t, 1f);
                Assert.AreEqual(1f, s.x * s.y * s.z, 1e-4f, "aplasta y estira sin perder volumen");
            }
            Vector3 still = WaterOrbMath.Wobble(1.7f, 0f);
            Assert.AreEqual(1f, still.x, 1e-5f);
            Assert.AreEqual(1f, still.y, 1e-5f);
        }

        [Test]
        public void Fall_Accelerates_AndPuddleIsCapped()
        {
            Vector3 v = Vector3.zero;
            Vector3 p = WaterOrbMath.Fall(Vector3.up * 2f, ref v, Physics.gravity, 0.5f);
            Assert.Less(p.y, 2f);
            Assert.Less(v.y, 0f);
            Assert.Greater(WaterOrbMath.PuddleLiters(0.4f), WaterOrbMath.PuddleLiters(0.2f));
            Assert.AreEqual(WaterOrbMath.MaxPuddleLiters, WaterOrbMath.PuddleLiters(10f), 1e-4f);
        }
    }
}

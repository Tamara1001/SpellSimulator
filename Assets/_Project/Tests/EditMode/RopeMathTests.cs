using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>Puentes colgantes y sogas (KI-205): cuentas puras.</summary>
    public class RopeMathTests
    {
        private static readonly Vector3 A = new Vector3(0f, 1f, 0f), B = new Vector3(6f, 1f, 0f);

        [Test]
        public void PointAt_HangsLowestInTheMiddleAndTouchesTheAnchors()
        {
            Assert.AreEqual(A, RopeMath.PointAt(A, B, 0.5f, 0f));
            Assert.AreEqual(B, RopeMath.PointAt(A, B, 0.5f, 1f));
            Assert.AreEqual(0.5f, RopeMath.PointAt(A, B, 0.5f, 0.5f).y, 1e-5f);
            Assert.Greater(RopeMath.PointAt(A, B, 0.5f, 0.25f).y, RopeMath.PointAt(A, B, 0.5f, 0.5f).y);
        }

        [Test]
        public void Planks_SitBetweenTheirJoints()
        {
            const int n = 8;
            for (int i = 0; i < n; i++)
            {
                Vector3 c = RopeMath.PlankCenter(A, B, 0.4f, i, n);
                Assert.Greater(c.x, RopeMath.JointPoint(A, B, 0.4f, i, n).x);
                Assert.Less(c.x, RopeMath.JointPoint(A, B, 0.4f, i + 1, n).x);
            }
            Assert.AreEqual(A, RopeMath.JointPoint(A, B, 0.4f, 0, n));
            Assert.AreEqual(B, RopeMath.JointPoint(A, B, 0.4f, n, n));
            Assert.AreEqual(6f / n - 0.05f, RopeMath.PlankLength(A, B, n, 0.05f), 1e-5f);
        }

        [Test]
        public void PlankCount_AndBudget()
        {
            Assert.AreEqual(12, RopeMath.PlankCount(6f, 0.5f));
            Assert.AreEqual(3, RopeMath.PlankCount(0.4f, 0.5f));
            Assert.IsTrue(RopeMath.FitsBudget(100, 20, false));
            Assert.IsFalse(RopeMath.FitsBudget(101, 20, false));
            Assert.IsTrue(RopeMath.FitsBudget(40, 20, true));
            Assert.IsFalse(RopeMath.FitsBudget(41, 20, true));
        }
    }
}

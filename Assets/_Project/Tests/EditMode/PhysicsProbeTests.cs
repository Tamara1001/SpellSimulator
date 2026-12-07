using NUnit.Framework;
using SpellSimulator.Reactions;

namespace SpellSimulator.Tests
{
    /// <summary>Pruebas unitarias de <see cref="PeakTracker"/> y <see cref="PhysicsProbe"/>.</summary>
    public class PhysicsProbeTests
    {
        [SetUp]
        public void SetUp()
        {
            PhysicsProbe.ResetAll();
        }

        [Test]
        public void PeakTracker_Record_ReturnsTrueOnFirstAndNewMax_FalseWhenSmaller()
        {
            var tracker = default(PeakTracker);
            Assert.AreEqual(0f, tracker.AverageMs, 1e-5f);

            Assert.IsTrue(tracker.Record(1.5f));
            Assert.IsFalse(tracker.Record(1.0f));
            Assert.IsFalse(tracker.Record(1.5f));
            Assert.IsTrue(tracker.Record(3.0f));
            Assert.IsFalse(tracker.Record(2.0f));

            Assert.AreEqual(5, tracker.Count);
            Assert.AreEqual(3.0f, tracker.MaxMs, 1e-5f);
            Assert.AreEqual(9.0f, tracker.TotalMs, 1e-5f);
            Assert.AreEqual(1.8f, tracker.AverageMs, 1e-5f);
        }

        [Test]
        public void PhysicsProbe_End_ReturnsNonNegativeAndIncrementsKindCount()
        {
            Assert.AreEqual(0, PhysicsProbe.Get(PhysicsProbe.Kind.BreakableCut).Count);

            long start = PhysicsProbe.Begin();
            float ms = PhysicsProbe.End(PhysicsProbe.Kind.BreakableCut, start, 4);

            Assert.GreaterOrEqual(ms, 0f);
            Assert.AreEqual(1, PhysicsProbe.Get(PhysicsProbe.Kind.BreakableCut).Count);
            Assert.AreEqual(0, PhysicsProbe.Get(PhysicsProbe.Kind.FracturedBreak).Count);
            Assert.AreEqual(0, PhysicsProbe.Get(PhysicsProbe.Kind.Shatter).Count);
        }

        [Test]
        public void PhysicsProbe_LogSummary_WritesOneLinePerKindWithSamples()
        {
            Assert.AreEqual(0, PhysicsProbe.LogSummary());
            PhysicsProbe.End(PhysicsProbe.Kind.BreakableCut, PhysicsProbe.Begin(), 0);
            PhysicsProbe.End(PhysicsProbe.Kind.ColliderAssign, PhysicsProbe.Begin(), 0);
            PhysicsProbe.End(PhysicsProbe.Kind.ColliderAssign, PhysicsProbe.Begin(), 0);
            Assert.AreEqual(2, PhysicsProbe.LogSummary());
            Assert.AreEqual(2, PhysicsProbe.Get(PhysicsProbe.Kind.ColliderAssign).Count);
        }
    }
}

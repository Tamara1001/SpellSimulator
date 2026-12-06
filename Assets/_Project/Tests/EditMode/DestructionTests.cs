using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Reactions;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>Presupuesto de escombros y regeneracion del mundo (FISICAS_PLAN F0).</summary>
    public class DestructionTests
    {
        [Test]
        public void Capacity_IsLowerInVR()
        {
            Assert.Less(DebrisBudget.Capacity(true), DebrisBudget.Capacity(false));
            Assert.Greater(DebrisBudget.Capacity(true), 0);
        }

        [Test]
        public void Phase_FliesThenFreezesWhenResting()
        {
            Assert.AreEqual(DebrisBudget.Phase.Flying, DebrisBudget.PhaseOf(0.5f, 0f));
            Assert.AreEqual(DebrisBudget.Phase.Flying, DebrisBudget.PhaseOf(3f, DebrisBudget.RestSeconds * 0.5f));
            Assert.AreEqual(DebrisBudget.Phase.Frozen, DebrisBudget.PhaseOf(3f, DebrisBudget.RestSeconds));
        }

        [Test]
        public void Phase_FadesAndFreesAtEndOfLife()
        {
            Assert.AreEqual(DebrisBudget.Phase.Fading, DebrisBudget.PhaseOf(DebrisBudget.Lifetime + 0.01f, 0f));
            Assert.AreEqual(DebrisBudget.Phase.Free, DebrisBudget.PhaseOf(DebrisBudget.Lifetime + DebrisBudget.FadeSeconds, 0f));
        }

        [Test]
        public void FadeScale_GoesFromOneToZero()
        {
            Assert.AreEqual(1f, DebrisBudget.FadeScale(0f), 1e-5f);
            Assert.AreEqual(1f, DebrisBudget.FadeScale(DebrisBudget.Lifetime), 1e-5f);
            float mid = DebrisBudget.FadeScale(DebrisBudget.Lifetime + DebrisBudget.FadeSeconds * 0.5f);
            Assert.That(mid, Is.GreaterThan(0f).And.LessThan(1f));
            Assert.AreEqual(0f, DebrisBudget.FadeScale(DebrisBudget.Lifetime + DebrisBudget.FadeSeconds), 1e-5f);
        }

        [Test]
        public void PickSlot_PrefersFreeThenOldest()
        {
            var ages = new[] { 3f, -1f, 9f };
            Assert.AreEqual(1, DebrisBudget.PickSlot(ages, 3));
            ages[1] = 1f;
            Assert.AreEqual(2, DebrisBudget.PickSlot(ages, 3));
            Assert.AreEqual(-1, DebrisBudget.PickSlot(ages, 0));
        }

        private static readonly Bounds Zone = new Bounds(Vector3.zero, Vector3.one * 2f);

        [Test]
        public void Regrow_WaitsForDelay()
        {
            Vector3 far = Vector3.right * 20f;
            Assert.IsFalse(Regrowth.ShouldRegrow(true, 50f, 0f, 120f, Zone, far));
            Assert.IsTrue(Regrowth.ShouldRegrow(true, 121f, 0f, 120f, Zone, far));
        }

        [Test]
        public void Regrow_NeverWhenDisabled()
        {
            Assert.IsFalse(Regrowth.ShouldRegrow(false, 1000f, 0f, 120f, Zone, Vector3.right * 20f));
        }

        [Test]
        public void Regrow_WaitsWhilePlayerIsInTheHole()
        {
            Assert.IsFalse(Regrowth.ShouldRegrow(true, 1000f, 0f, 120f, Zone, Vector3.zero));
            Assert.IsFalse(Regrowth.ShouldRegrow(true, 1000f, 0f, 120f, Zone, Vector3.right * (1f + Regrowth.PlayerClearance * 0.5f)));
            Assert.IsTrue(Regrowth.ShouldRegrow(true, 1000f, 0f, 120f, Zone, Vector3.right * (1f + Regrowth.PlayerClearance + 0.1f)));
        }
    }
}

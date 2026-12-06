using System.Collections.Generic;
using NUnit.Framework;
using SpellSimulator.Casting;

namespace SpellSimulator.Tests
{
    public class PortalDialMathTests
    {
        private static List<PortalIdentity> Ids() => new List<PortalIdentity>
        {
            new PortalIdentity("crystal", new[] { "collection", "region" }),
            new PortalIdentity("aeroform", new[] { "column", "pull" }),
            new PortalIdentity("fire", new[] { "dispersion", "column" }),
        };

        [Test]
        public void Layout_CollectsUniqueSymbols_InOrder()
        {
            var layout = PortalDialMath.Layout(Ids());
            Assert.AreEqual(3, layout.RingCount);
            CollectionAssert.AreEqual(new[] { "crystal", "aeroform", "fire" }, layout.Sigils);
            Assert.AreEqual(5, layout.Signs.Length, "column no se repite");
            Assert.AreSame(layout.Signs, layout.Slots(2));
        }

        [Test]
        public void Layout_Empty_HasNoRings()
        {
            Assert.AreEqual(0, PortalDialMath.Layout(new List<PortalIdentity>()).RingCount);
            Assert.AreEqual(0, PortalDialMath.Layout(null).RingCount);
        }

        [Test]
        public void SelectedSlot_FollowsRotation_AndWraps()
        {
            Assert.AreEqual(0, PortalDialMath.SelectedSlot(0f, 5));
            Assert.AreEqual(1, PortalDialMath.SelectedSlot(72f, 5));
            Assert.AreEqual(1, PortalDialMath.SelectedSlot(80f, 5), "redondea a la ranura más cercana");
            Assert.AreEqual(4, PortalDialMath.SelectedSlot(-72f, 5));
            Assert.AreEqual(2, PortalDialMath.SelectedSlot(72f * 2 + 360f * 3, 5));
        }

        [Test]
        public void AngleFor_IsInverseOfSelectedSlot()
        {
            for (int n = 1; n <= 9; n++)
                for (int k = 0; k < n; k++)
                    Assert.AreEqual(k, PortalDialMath.SelectedSlot(PortalDialMath.AngleFor(k, n), n));
        }

        [Test]
        public void SlotAngle_PutsSlotUnderMark_WhenRingTurnedToIt()
        {
            int n = 9, k = 4;
            float world = PortalDialMath.SlotAngle(k, n) + PortalDialMath.AngleFor(k, n);
            Assert.AreEqual(0f, UnityEngine.Mathf.DeltaAngle(world, PortalDialMath.TopDeg), 1e-3f);
        }

        [Test]
        public void SnapAndNearest()
        {
            Assert.AreEqual(40f, PortalDialMath.Snap(31f, 9), 1e-4f);
            Assert.AreEqual(-40f, PortalDialMath.Snap(-25f, 9), 1e-4f);
            Assert.AreEqual(370f, PortalDialMath.Nearest(350f, 10f), 1e-4f, "camino corto");
        }

        [Test]
        public void DefaultSlots_AreOwnIdentity_AndMatchItself()
        {
            var ids = Ids();
            var layout = PortalDialMath.Layout(ids);
            var slots = new int[layout.RingCount];
            Assert.IsTrue(PortalDialMath.DefaultSlots(layout, ids[1], slots));
            Assert.AreEqual("aeroform", layout.Sigils[slots[0]]);
            Assert.AreEqual(1, PortalDialMath.Match(layout, slots, ids));
        }

        [Test]
        public void Match_IgnoresSignOrder()
        {
            var ids = Ids();
            var layout = PortalDialMath.Layout(ids);
            int fire = System.Array.IndexOf(layout.Sigils, "fire");
            int col = System.Array.IndexOf(layout.Signs, "column");
            int dis = System.Array.IndexOf(layout.Signs, "dispersion");
            Assert.AreEqual(2, PortalDialMath.Match(layout, new[] { fire, col, dis }, ids));
            Assert.AreEqual(2, PortalDialMath.Match(layout, new[] { fire, dis, col }, ids));
        }

        [Test]
        public void Match_RejectsWrongSigil_RepeatedSign_AndBadInput()
        {
            var ids = Ids();
            var layout = PortalDialMath.Layout(ids);
            int crystal = System.Array.IndexOf(layout.Sigils, "crystal");
            int col = System.Array.IndexOf(layout.Signs, "column");
            int dis = System.Array.IndexOf(layout.Signs, "dispersion");
            Assert.AreEqual(-1, PortalDialMath.Match(layout, new[] { crystal, col, dis }, ids), "signos de otro sigilo");
            int fire = System.Array.IndexOf(layout.Sigils, "fire");
            Assert.AreEqual(-1, PortalDialMath.Match(layout, new[] { fire, col, col }, ids), "signo repetido");
            Assert.AreEqual(-1, PortalDialMath.Match(layout, new[] { fire }, ids));
            Assert.AreEqual(-1, PortalDialMath.Match(layout, new[] { -1, col, dis }, ids));
        }
    }
}

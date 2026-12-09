using NUnit.Framework;
using SpellSimulator.Output;
using SpellSimulator.Reactions;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>Topes de la fase B de optimización de física (opt-faseB-fisica, auditoría `fisica.md`).</summary>
    public class OptFisicaTests
    {
        [Test]
        public void GlobalCapacity_IsLowerInVR_AndBelowTheSumOfThePools()
        {
            Assert.Less(DebrisBudget.GlobalCapacity(true), DebrisBudget.GlobalCapacity(false));
            // El tope global corta cuando el pool y los props estan llenos a la vez (128 + 64 en PC, 64 + 32 en VR).
            Assert.Less(DebrisBudget.GlobalCapacity(false), DebrisBudget.CapacityPC + DebrisBudget.CapacityPC / 2);
            Assert.Less(DebrisBudget.GlobalCapacity(true), DebrisBudget.CapacityVR + DebrisBudget.CapacityVR / 2);
            Assert.GreaterOrEqual(DebrisBudget.GlobalCapacity(false), DebrisBudget.CapacityPC);
        }

        [Test]
        public void MustRecycle_OnlyWhenFullAndHasSomethingOwn()
        {
            Assert.IsFalse(DebrisBudget.MustRecycle(10, 100, 160));
            Assert.IsTrue(DebrisBudget.MustRecycle(10, 160, 160));
            Assert.IsTrue(DebrisBudget.MustRecycle(1, 200, 160));
            Assert.IsFalse(DebrisBudget.MustRecycle(0, 200, 160), "sin piezas propias suma igual: nadie queda sin romperse");
        }

        [Test]
        public void PickSlot_WithRecycle_TakesOldestAliveEvenIfThereIsRoom()
        {
            float[] ages = { 2f, -1f, 9f, 4f };
            Assert.AreEqual(1, DebrisBudget.PickSlot(ages, ages.Length, false));
            Assert.AreEqual(2, DebrisBudget.PickSlot(ages, ages.Length, true));
            float[] empty = { -1f, -1f };
            Assert.AreEqual(0, DebrisBudget.PickSlot(empty, empty.Length, true), "sin vivas: el primer libre");
        }

        [Test]
        public void FrozenPiece_StaysTwentySeconds_ThenShrinksAndGoes()
        {
            Assert.AreEqual(1f, DebrisBudget.FrozenPieceScale(0f));
            Assert.AreEqual(1f, DebrisBudget.FrozenPieceScale(DebrisBudget.FrozenPieceSeconds - 0.01f));
            float mid = DebrisBudget.FrozenPieceScale(DebrisBudget.FrozenPieceSeconds + DebrisBudget.FadeSeconds * 0.5f);
            Assert.Greater(mid, 0f);
            Assert.Less(mid, 1f);
            Assert.IsFalse(DebrisBudget.FrozenPieceGone(DebrisBudget.FrozenPieceSeconds));
            Assert.IsTrue(DebrisBudget.FrozenPieceGone(DebrisBudget.FrozenPieceSeconds + DebrisBudget.FadeSeconds));
        }

        [Test]
        public void CrystalPlates_CapIsLowerInVR()
        {
            Assert.AreEqual(12, CrystalMath.MaxPlates(false));
            Assert.AreEqual(6, CrystalMath.MaxPlates(true));
        }

        [Test]
        public void WindToys_WakeWithinFifteenMeters()
        {
            Assert.AreEqual(15f, WindCatcher.MaxWakeDistance);
        }
    }
}

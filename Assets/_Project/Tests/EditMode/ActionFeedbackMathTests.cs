using NUnit.Framework;
using SpellSimulator.Interfaces;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    public class ActionFeedbackMathTests
    {
        [Test]
        public void HechoMuestraIconoDelBotonYNombre()
        {
            Assert.AreEqual("<sprite name=\"vr_x\"> Deshacer", ActionFeedbackMath.Format(PlayerAction.Undo, true, null, true));
            Assert.AreEqual("<sprite name=\"vr_b\"> Pluma", ActionFeedbackMath.Format(PlayerAction.NextSlot, true, "Pluma", true));
        }

        [Test]
        public void NoSePuedeSaleEnGrisConIconoTachado()
        {
            string s = ActionFeedbackMath.Format(PlayerAction.Undo, false, "Nada que deshacer", true);
            StringAssert.StartsWith("<color=", s);
            StringAssert.Contains("<s><sprite name=\"vr_x\" tint=1></s>", s);
            StringAssert.Contains("Nada que deshacer", s);
            StringAssert.EndsWith("</color>", s);
        }

        [Test]
        public void SinIconoConManosRastreadas()
        {
            Assert.AreEqual("Deshacer", ActionFeedbackMath.Format(PlayerAction.Undo, true, null, false));
            StringAssert.DoesNotContain("sprite", ActionFeedbackMath.Format(PlayerAction.Undo, false, "Nada que deshacer", false));
        }

        [Test]
        public void TodaAccionTieneNombreYManoDeSuBoton()
        {
            foreach (PlayerAction a in System.Enum.GetValues(typeof(PlayerAction)))
                Assert.IsNotEmpty(ActionFeedbackMath.DefaultLabel(a), a.ToString());
            Assert.AreEqual(HandType.Left, ActionFeedbackMath.ButtonHand(PlayerAction.Undo, HandType.Right));
            Assert.AreEqual(HandType.Right, ActionFeedbackMath.ButtonHand(PlayerAction.NextSlot, HandType.Left));
            Assert.AreEqual(HandType.Right, ActionFeedbackMath.ButtonHand(PlayerAction.Reload, HandType.Left)); // A (manos3)
            Assert.AreEqual(HandType.Right, ActionFeedbackMath.ButtonHand(PlayerAction.Jump, HandType.Left));
        }

        [Test]
        public void FrenoDeRepeticion()
        {
            Assert.IsFalse(ActionFeedbackMath.ShouldShow(PlayerAction.Undo, true, 1.1f, PlayerAction.Undo, true, 1f));
            Assert.IsTrue(ActionFeedbackMath.ShouldShow(PlayerAction.Undo, true, 1.4f, PlayerAction.Undo, true, 1f));
            Assert.IsTrue(ActionFeedbackMath.ShouldShow(PlayerAction.Undo, false, 1.1f, PlayerAction.Undo, true, 1f));
            Assert.IsTrue(ActionFeedbackMath.ShouldShow(PlayerAction.Width, true, 1.1f, PlayerAction.Undo, true, 1f));
        }

        [Test]
        public void OpacidadEntraQuedaYSeVa()
        {
            Assert.AreEqual(0f, ActionFeedbackMath.Alpha(-0.1f));
            Assert.AreEqual(1f, ActionFeedbackMath.Alpha(0.5f), 1e-4f);
            Assert.Less(ActionFeedbackMath.Alpha(ActionFeedbackMath.ShowSeconds - 0.05f), 0.2f);
            Assert.AreEqual(0f, ActionFeedbackMath.Alpha(ActionFeedbackMath.ShowSeconds));
        }
    }
}

using NUnit.Framework;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>[VR] Altura de cabeza fijada una vez (KI-171): sentado o parado arranca a la altura del personaje y despues agacharse de verdad baja la vista.</summary>
    public class VrHeadHeightTests
    {
        private static float Eye(float head, float baseline, float t)
            => VrHeadHeight.RigOffset(head, baseline, VrHeadHeight.EyeTarget(t)) + head;

        [Test]
        public void AtCalibration_SeatedOrStanding_GiveCharacterEyeHeight()
        {
            Assert.AreEqual(VrHeadHeight.StandEye, Eye(1.15f, 1.15f, 0f), 1e-4f); // sentado
            Assert.AreEqual(VrHeadHeight.StandEye, Eye(1.75f, 1.75f, 0f), 1e-4f); // parado alto
        }

        [Test]
        public void AfterCalibration_RealCrouch_PassesFully()
        {
            // KI-171: se agacho 60 cm de verdad para dibujar en un atril bajo: los ojos bajan 60 cm.
            Assert.AreEqual(VrHeadHeight.StandEye - 0.6f, Eye(1.0f, 1.6f, 0f), 1e-4f);
            Assert.AreEqual(VrHeadHeight.StandEye + 0.02f, Eye(1.62f, 1.6f, 0f), 1e-4f);
        }

        [Test]
        public void Baseline_IsTakenOnce_AndNeverFollows()
        {
            float b = VrHeadHeight.Fix(float.NaN, 1.6f, 0f);
            Assert.AreEqual(1.6f, b, 1e-5f);
            Assert.AreEqual(1.6f, VrHeadHeight.Fix(b, 1.0f, 5f), 1e-5f);      // se agacha: la referencia no se mueve
            Assert.AreEqual(1.6f, VrHeadHeight.Fix(b, 0.4f, 5f), 1e-5f);
        }

        [Test]
        public void WithoutTracking_WaitsAndKeepsEyesAtCharacterHeight()
        {
            Assert.IsTrue(float.IsNaN(VrHeadHeight.Fix(float.NaN, 0f, 0.1f)));   // el visor todavia no da altura
            Assert.AreEqual(0.01f, VrHeadHeight.Fix(float.NaN, 0.01f, VrHeadHeight.FixTimeout), 1e-5f); // origen Dispositivo: se fija igual
            Assert.AreEqual(VrHeadHeight.StandEye, Eye(0f, float.NaN, 0f), 1e-4f);
            Assert.AreEqual(VrHeadHeight.StandEye, Eye(1.3f, float.NaN, 0f), 1e-4f);
        }

        [Test]
        public void Crouch_IsACharacterState()
        {
            Assert.AreEqual(VrHeadHeight.CrouchEye, Eye(1.6f, 1.6f, 1f), 1e-4f);
            Assert.Less(VrHeadHeight.EyeTarget(0.5f), VrHeadHeight.StandEye);
            Assert.AreEqual(VrHeadHeight.ProneEye, VrHeadHeight.EyeTarget(2f), 1e-4f);
        }
    }
}

using NUnit.Framework;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>[VR] Altura de cabeza fija: sentado o parado, los ojos quedan a la altura del personaje.</summary>
    public class VrHeadHeightTests
    {
        private static float Eye(float head, float baseline, float t)
            => VrHeadHeight.RigOffset(head, baseline, VrHeadHeight.EyeTarget(t)) + head;

        [Test]
        public void Seated_And_Standing_GiveSameEyeHeight()
        {
            Assert.AreEqual(VrHeadHeight.StandEye, Eye(1.15f, 1.15f, 0f), 1e-4f); // sentado, referencia ya asentada
            Assert.AreEqual(VrHeadHeight.StandEye, Eye(1.75f, 1.75f, 0f), 1e-4f); // parado alto
            Assert.AreEqual(VrHeadHeight.StandEye, Eye(0f, 0f, 0f), 1e-4f);       // origen Dispositivo (cabeza en 0)
        }

        [Test]
        public void RealHeadDrop_MovesOnlyAFewCentimeters()
        {
            float eye = Eye(1.0f, 1.6f, 0f); // se agacho 60 cm de verdad
            Assert.AreEqual(VrHeadHeight.StandEye - VrHeadHeight.MaxBob, eye, 1e-4f);
            float small = Eye(1.62f, 1.6f, 0f); // 2 cm: pasa atenuado
            Assert.AreEqual(VrHeadHeight.StandEye + 0.02f * VrHeadHeight.Attenuation, small, 1e-4f);
        }

        [Test]
        public void Crouch_IsACharacterState()
        {
            Assert.AreEqual(VrHeadHeight.CrouchEye, Eye(1.6f, 1.6f, 1f), 1e-4f);
            Assert.Less(VrHeadHeight.EyeTarget(0.5f), VrHeadHeight.StandEye);
            Assert.AreEqual(VrHeadHeight.ProneEye, VrHeadHeight.EyeTarget(2f), 1e-4f);
        }

        [Test]
        public void Baseline_StartsAtHead_AndFollowsSlowly()
        {
            Assert.AreEqual(1.3f, VrHeadHeight.FollowBaseline(float.NaN, 1.3f, 0.016f), 1e-5f);
            float b = VrHeadHeight.FollowBaseline(1.6f, 1.0f, 1f);
            Assert.AreEqual(1.6f - VrHeadHeight.BaselineFollow, b, 1e-4f);
            Assert.AreEqual(1.0f, VrHeadHeight.FollowBaseline(b, 1.0f, 100f), 1e-5f);
        }
    }
}

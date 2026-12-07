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
        public void SmoothBodyY_SoftensSteps_ButNeverLagsFarOrOnTeleports()
        {
            // KI-188: un escalon de 0,4 m no se ve de golpe; a los ~0,3 s ya alcanzo al cuerpo.
            float s = 10f;
            s = VrHeadHeight.SmoothBodyY(s, 10.4f, 1f / 72f);
            Assert.Greater(s, 10f);
            Assert.Less(s, 10.2f);
            for (int i = 0; i < 22; i++) s = VrHeadHeight.SmoothBodyY(s, 10.4f, 1f / 72f);
            Assert.AreEqual(10.4f, s, 0.02f);
            // Nunca queda a mas de MaxLag (caida rapida) y un teletransporte se copia.
            Assert.AreEqual(9f + VrHeadHeight.MaxLag, VrHeadHeight.SmoothBodyY(10f, 9f, 0f), 1e-4f);
            Assert.AreEqual(30f, VrHeadHeight.SmoothBodyY(10f, 30f, 0.01f), 1e-5f);
            Assert.AreEqual(5f, VrHeadHeight.SmoothBodyY(float.NaN, 5f, 0.01f), 1e-5f);
        }

        [Test]
        public void StepClimb_ArrivesWithoutOvershoot()
        {
            // KI-188: subir 0,4 m a 50 Hz: nunca se pasa de la cima y al llegar no queda empuje hacia arriba.
            float feet = 0f, vy = 0f, dt = 0.02f, target = 0.4f, top = 0f;
            for (int i = 0; i < 40; i++)
            {
                vy = VrHeadHeight.StepClimbSpeed(feet, target, vy, 2.2f, dt);
                feet += vy * dt;
                top = UnityEngine.Mathf.Max(top, feet);
            }
            Assert.LessOrEqual(top, target + 1e-4f);
            Assert.AreEqual(target, feet, 0.025f);
            Assert.LessOrEqual(VrHeadHeight.StepClimbSpeed(target, target, 2.2f, 2.2f, dt), 0f);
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

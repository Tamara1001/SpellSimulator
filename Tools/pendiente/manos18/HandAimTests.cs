using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>manos18: rayo estabilizado (One Euro, zona muerta, clic), caminar con margen, pulgar arriba y el cartel del gesto.</summary>
    public class HandAimTests
    {
        private const float Dt = 1f / 72f;

        [Test]
        public void Rayo_TemblorQuietoNoMueve_YMovimientoSigue()
        {
            var f = HandAimMath.AimFilter.Initial;
            Vector3 forward = Vector3.forward;
            HandAimMath.Step(ref f, forward, 0.1f, false, 0f, Dt);
            float worst = 0f;
            for (int i = 1; i < 200; i++)
            {
                // temblor de ±0,3° (ruido típico del rastreo con la mano quieta)
                Vector3 noisy = Quaternion.Euler((i % 2 == 0 ? 0.3f : -0.3f), (i % 3 - 1) * 0.3f, 0f) * forward;
                Vector3 output = HandAimMath.Step(ref f, noisy, 0.1f, false, i * Dt, Dt);
                worst = Mathf.Max(worst, Vector3.Angle(output, forward));
            }
            Assert.Less(worst, 0.15f, "quieto, el temblor no llega al rayo");

            Vector3 target = Quaternion.Euler(0f, 30f, 0f) * forward;
            Vector3 last = forward;
            for (int i = 0; i < 36; i++) last = HandAimMath.Step(ref f, target, 0.1f, false, 3f + i * Dt, Dt); // medio segundo
            Assert.Less(Vector3.Angle(last, target), 2f, "un giro de verdad llega en medio segundo");
        }

        [Test]
        public void Rayo_SeCongelaDuranteElClic()
        {
            var f = HandAimMath.AimFilter.Initial;
            Vector3 forward = Vector3.forward;
            HandAimMath.Step(ref f, forward, 0.08f, false, 0f, Dt);
            Vector3 dipped = Quaternion.Euler(8f, 0f, 0f) * forward; // la mano baja al pellizcar
            float t = Dt;
            // los dedos se acercan (6 cuadros) y pellizcan (5 cuadros = 0,07 s): el rayo no se mueve
            for (int i = 0; i < 6; i++, t += Dt)
                Assert.Less(Vector3.Angle(HandAimMath.Step(ref f, i < 2 ? forward : dipped, 0.045f - i * 0.004f, false, t, Dt), forward), 0.01f);
            for (int i = 0; i < 5; i++, t += Dt)
                Assert.Less(Vector3.Angle(HandAimMath.Step(ref f, dipped, 0.015f, true, t, Dt), forward), 0.01f, "congelado al empezar el pellizco");
            Vector3 after = forward;
            for (int i = 0; i < 40; i++, t += Dt) after = HandAimMath.Step(ref f, dipped, 0.015f, true, t, Dt);
            Assert.Less(Vector3.Angle(after, dipped), 1f, "pellizco sostenido (dibujando): el rayo vuelve a seguir la mano");
        }

        [Test]
        public void Hombro_SigueAlTorso_NoALaCabeza()
        {
            float torso = 0f;
            for (int i = 0; i < 10; i++) torso = HandAimMath.StepTorsoYaw(torso, 20f, Dt);
            Assert.Less(torso, 3f, "girar la cabeza 20° casi no mueve los hombros");
            torso = HandAimMath.StepTorsoYaw(0f, 70f, Dt);
            Assert.GreaterOrEqual(torso, 45f, "más allá de la zona muerta el torso acompaña");
            Vector3 right = HandAimMath.Shoulder(Vector3.zero, 0f, true), left = HandAimMath.Shoulder(Vector3.zero, 0f, false);
            Assert.Greater(right.x, 0.1f);
            Assert.Less(left.x, -0.1f);
            Assert.Less(right.y, -0.1f);
        }

        [Test]
        public void Caminar_TieneMasMargen()
        {
            Assert.AreEqual(Vector2.zero, HandGestureMath.WalkStick(Vector3.zero, new Vector3(0f, 0f, 0.025f), Vector3.forward),
                "2,5 cm de temblor no camina");
            Assert.AreEqual(1f, HandGestureMath.WalkStick(Vector3.zero, new Vector3(0f, 0f, 0.12f), Vector3.forward).y, 1e-4f);
            Assert.IsFalse(HandGestureMath.WalkRun(Vector3.zero, new Vector3(0f, 0f, 0.13f)), "a fondo todavía camina");
            Assert.IsTrue(HandGestureMath.WalkRun(Vector3.zero, new Vector3(0f, 0f, 0.18f)), "más allá corre");
        }

        [Test]
        public void PulgarArriba_Y_CartelDelGesto()
        {
            var s = new HandSample
            {
                Wrist = Vector3.zero, IndexKnuckle = new Vector3(0f, 0.02f, 0.08f), LittleKnuckle = new Vector3(0f, -0.04f, 0.07f),
                ThumbTip = new Vector3(0.01f, 0.1f, 0.07f),
            };
            Assert.IsTrue(HandGestureMath.IsThumbUp(s, true, false), "puño con el pulgar estirado hacia arriba");
            Assert.IsFalse(HandGestureMath.IsThumbUp(s, false, false), "sin puño no");
            s.ThumbTip = new Vector3(0.01f, 0.03f, 0.1f); // pulgar cerrado sobre el índice
            Assert.IsFalse(HandGestureMath.IsThumbUp(s, true, false));

            Assert.AreEqual("Pulgar arriba: girar", VrHandFeedback.GestureLabel(true, true, false, VrHandInput.PinchUse.None, true));
            Assert.AreEqual("Puño: agarrar", VrHandFeedback.GestureLabel(true, false, false, VrHandInput.PinchUse.None, true));
            Assert.AreEqual("Pellizco: caminar", VrHandFeedback.GestureLabel(false, false, false, VrHandInput.PinchUse.Walk, false));
            Assert.AreEqual("Señalar: teletransporte", VrHandFeedback.GestureLabel(false, false, true, VrHandInput.PinchUse.None, false));
            Assert.IsNull(VrHandFeedback.GestureLabel(false, false, false, VrHandInput.PinchUse.None, true));
        }
    }
}

using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>IK de cuerpo completo liviano (multiplayer22): torso que sigue a la cabeza con retardo y peso de los brazos hacia las manos.</summary>
    public class FullBodyIkMathTests
    {
        [Test]
        public void Torso_FollowsHeadWithDelay()
        {
            var t = new FullBodyIkMath.Torso();
            FullBodyIkMath.StepTorso(ref t, 0f, 0f, 0.016f); // arranca derecho
            FullBodyIkMath.StepTorso(ref t, 40f, 0f, 0.016f);
            Assert.Greater(t.Twist, 0f, "empieza a girar hacia la cabeza");
            Assert.Less(t.Twist, 40f * FullBodyIkMath.TwistShare * 0.2f, "pero con retardo: no llega en un cuadro");
            for (int i = 0; i < 120; i++) FullBodyIkMath.StepTorso(ref t, 40f, 0f, 1f / 60f);
            Assert.AreEqual(40f * FullBodyIkMath.TwistShare, t.Twist, 0.2f, "en dos segundos hace su parte del giro");
        }

        [Test]
        public void Torso_ClampedAndSharesPitch()
        {
            FullBodyIkMath.TorsoTarget(170f, 0f, out float twist, out _);
            Assert.AreEqual(FullBodyIkMath.MaxTwist, twist, 1e-4f, "con la cabeza muy girada, el torso topa (el resto lo hace la cadera)");
            FullBodyIkMath.TorsoTarget(-170f, 0f, out twist, out _);
            Assert.AreEqual(-FullBodyIkMath.MaxTwist, twist, 1e-4f);
            FullBodyIkMath.TorsoTarget(0f, 30f, out _, out float bow);
            Assert.AreEqual(30f * FullBodyIkMath.BowShare, bow, 1e-4f, "mirar abajo encorva un poco");
            FullBodyIkMath.TorsoTarget(0f, 89f, out _, out bow);
            Assert.AreEqual(FullBodyIkMath.MaxBow, bow, 1e-4f);
        }

        [Test]
        public void Reach_BlendsWithoutJumps()
        {
            float w = 0f;
            w = FullBodyIkMath.StepReach(w, true, 0.05f);
            Assert.AreEqual(FullBodyIkMath.ReachRate * 0.05f, w, 1e-4f, "sube de a poco");
            for (int i = 0; i < 30; i++) w = FullBodyIkMath.StepReach(w, true, 0.05f);
            Assert.AreEqual(1f, w, 1e-6f);
            w = FullBodyIkMath.StepReach(w, false, 0.05f);
            Assert.Less(w, 1f);
            Assert.AreEqual(0f, FullBodyIkMath.Ease(0f), 1e-6f);
            Assert.AreEqual(1f, FullBodyIkMath.Ease(1f), 1e-6f);
            Assert.AreEqual(0.5f, FullBodyIkMath.Ease(0.5f), 1e-6f);
        }

        [Test]
        public void RestWrist_HangsBelowShoulderOnItsSide()
        {
            Vector3 left = FullBodyIkMath.RestWrist(-1f, 0.6f, 0f);
            Vector3 right = FullBodyIkMath.RestWrist(1f, 0.6f, 0f);
            Assert.Less(left.x, 0f);
            Assert.Greater(right.x, 0f);
            Assert.Less(left.y, -0.5f, "cuelga casi estirado");
            Assert.Less(left.magnitude, 0.6f + 1e-4f, "no pide más largo que el brazo");
        }

        [Test]
        public void KeepClear_HandBesideBodyStaysOutsideTheShoulder()
        {
            // avatar23: la mano suelta pegada al torso (Tamara) se aparta hasta un poco por fuera del hombro, de su lado.
            const float half = 0.27f;
            Vector3 left = FullBodyIkMath.KeepClear(new Vector3(-0.1f, -0.6f, 0f), -1f, half);
            Assert.AreEqual(-half * FullBodyIkMath.HandClearance, left.x, 1e-4f);
            Assert.AreEqual(-0.6f, left.y, 1e-6f, "solo se corre al costado");
            Vector3 right = FullBodyIkMath.KeepClear(new Vector3(0.05f, -0.6f, -0.1f), 1f, half);
            Assert.AreEqual(half * FullBodyIkMath.HandClearance, right.x, 1e-4f);
            Vector3 wide = new Vector3(0.5f, -0.5f, 0f);
            Assert.AreEqual(wide, FullBodyIkMath.KeepClear(wide, 1f, half), "si ya está afuera, no se toca");
            Vector3 ahead = new Vector3(0f, -0.2f, half * 2f);
            Assert.AreEqual(ahead, FullBodyIkMath.KeepClear(ahead, 1f, half), "delante del cuerpo queda libre");
            Vector3 mid = FullBodyIkMath.KeepClear(new Vector3(0f, -0.4f, half * 0.75f), 1f, half);
            Assert.Greater(mid.x, 0f);
            Assert.Less(mid.x, half * FullBodyIkMath.HandClearance, "entre el costado y adelante, una transición suave");
        }
    }
}

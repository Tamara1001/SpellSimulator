using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Net;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    public class BodyTurnMathTests
    {
        private static float Run(ref BodyTurnMath.State s, float headYaw, float seconds, float gait = 0f)
        {
            float yaw = s.BodyYaw;
            for (float t = 0f; t < seconds; t += 0.02f) yaw = BodyTurnMath.Step(ref s, headYaw, gait, 0.02f);
            return yaw;
        }

        [Test]
        public void SmallHeadTurn_BodyStaysUntilDwell()
        {
            var s = new BodyTurnMath.State();
            BodyTurnMath.Step(ref s, 0f, 0f, 0.02f);
            Assert.AreEqual(0f, Run(ref s, 30f, 1.5f), 0.01f, "antes de 2 s el cuerpo no se mueve");
            // Mirando 2 s o más al mismo lado, el cuerpo se gira hacia ahí y frena a DeadZone (8°) de la cabeza: termina cerca de 22°.
            float yaw = Run(ref s, 30f, 2f);
            Assert.Greater(yaw, 15f, "el cuerpo se giró hacia donde mira");
            Assert.LessOrEqual(Mathf.DeltaAngle(yaw, 30f), BodyTurnMath.DeadZone + 0.5f, "queda a la zona muerta de la cabeza");
        }

        [Test]
        public void BeyondMaxTwist_BodyFollowsAtOnce()
        {
            var s = new BodyTurnMath.State();
            BodyTurnMath.Step(ref s, 0f, 0f, 0.02f);
            float yaw = BodyTurnMath.Step(ref s, 90f, 0f, 0.02f);
            Assert.AreEqual(90f - BodyTurnMath.MaxTwist, yaw, 0.01f);
            yaw = BodyTurnMath.Step(ref s, -100f, 0f, 0.02f);
            Assert.AreEqual(-100f + BodyTurnMath.MaxTwist, yaw, 0.01f);
        }

        [Test]
        public void LookingAround_ResetsDwell()
        {
            var s = new BodyTurnMath.State();
            BodyTurnMath.Step(ref s, 0f, 0f, 0.02f);
            // Mira de un lado a otro (más que la banda) cada segundo: nunca junta 2 s quieto y el cuerpo no se mueve.
            for (int i = 0; i < 6; i++) Run(ref s, i % 2 == 0 ? 35f : -35f, 1f);
            Assert.AreEqual(0f, s.BodyYaw, 0.01f);
        }

        [Test]
        public void Walking_AlignsQuickly()
        {
            var s = new BodyTurnMath.State();
            BodyTurnMath.Step(ref s, 0f, 0f, 0.02f);
            Assert.Greater(Run(ref s, 40f, 0.6f, 1f), 35f);
        }

        [Test]
        public void WrapsAcross180()
        {
            var s = new BodyTurnMath.State();
            BodyTurnMath.Step(ref s, 170f, 0f, 0.02f);
            float yaw = Run(ref s, -170f, 3f); // 20° del otro lado de ±180
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(yaw, -170f)), 8.01f);
        }

        [Test]
        public void BodyYaw_TravelsInHundredthsOfDegree()
        {
            var pose = new BodyPose { PelvisLocalRot = Quaternion.identity, SpineLocalRot = Quaternion.identity, ChestLocalRot = Quaternion.identity, BodyYaw = -37.25f, Valid = true };
            Assert.AreEqual(-37.25f, NetBodyPose.Encode(pose).Decode().BodyYaw, 0.01f);
            Assert.AreEqual(-17000, NetBodyPose.PackYaw(190f)); // se envuelve a (-180, 180]
        }
    }
}

using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Reactions;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>fisica30: viento con masa efectiva, viento sobre el puente y corriente de la cascada.</summary>
    public class PhysicsWorld30Tests
    {
        private static readonly Vector2[] Path = { new Vector2(0f, 0f), new Vector2(10f, 0f), new Vector2(10f, 14f) };

        [Test]
        public void EffectiveMass_LightStaysAndHeavyIsReduced()
        {
            Assert.AreEqual(0.4f, Output.WindMath.EffectiveMass(0.4f), 1e-5f);
            Assert.AreEqual(1f, Output.WindMath.EffectiveMass(1f), 1e-5f);
            Assert.Less(Output.WindMath.EffectiveMass(25f), 25f);
            Assert.Greater(Output.WindMath.EffectiveMass(25f), Output.WindMath.EffectiveMass(5f));
        }

        [Test]
        public void WindSwayTarget_FollowsSignAndStaysBelowMax()
        {
            float right = BridgeSwayMath.WindSwayTarget(8f, 0.3f), left = BridgeSwayMath.WindSwayTarget(-8f, 0.3f);
            Assert.Greater(right, BridgeSwayMath.MaxSway);
            Assert.Less(left, -BridgeSwayMath.MaxSway);
            Assert.LessOrEqual(Mathf.Abs(BridgeSwayMath.WindSwayTarget(99f, 1f)), BridgeSwayMath.MaxWindSway + 1e-5f);
            Assert.AreEqual(0f, BridgeSwayMath.WindSwayTarget(0f, 2f), 1e-6f);
        }

        [Test]
        public void Roll_IsCapped()
        {
            Assert.LessOrEqual(Mathf.Abs(BridgeSwayMath.Roll(0.5f, BridgeSwayMath.MaxWindSway)), BridgeSwayMath.MaxRoll + 1e-4f);
        }

        [Test]
        public void Flow_PointsAlongPathAndFadesOut()
        {
            Vector3 near = WaterCurrentMath.Flow(new Vector3(1f, 0f, 0f), Path);
            Assert.Greater(near.x, WaterCurrentMath.PeakSpeed * 0.9f);
            Assert.AreEqual(0f, near.z, 1e-4f);
            Vector3 late = WaterCurrentMath.Flow(new Vector3(10f, 0f, 12f), Path);
            Assert.Greater(late.z, 0f);
            Assert.Less(late.magnitude, near.magnitude);
            Assert.AreEqual(Vector3.zero, WaterCurrentMath.Flow(new Vector3(5f, 0f, 30f), Path));
        }

        [Test]
        public void Acceleration_PullsTowardsFlowWithoutOvershoot()
        {
            Vector3 flow = new Vector3(3f, 0f, 0f);
            Assert.Greater(WaterCurrentMath.Acceleration(flow, Vector3.zero, 1f).x, 0f);
            Assert.AreEqual(0f, WaterCurrentMath.Acceleration(flow, flow, 1f).x, 1e-5f);
            Assert.Less(WaterCurrentMath.Acceleration(flow, new Vector3(5f, 0f, 0f), 1f).x, 0f);
            Assert.AreEqual(0f, WaterCurrentMath.Acceleration(flow, Vector3.zero, 0f).x, 1e-6f);
        }
    }
}

using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Net;

namespace SpellSimulator.Tests
{
    public class NetBodySettleTests
    {
        [Test]
        public void Arrived_OnlyWhenPositionAndRotationAreClose()
        {
            Quaternion r = Quaternion.Euler(10f, 20f, 30f);
            Assert.IsTrue(NetBodyMath.Arrived(Vector3.one, r, Vector3.one, r));
            Assert.IsTrue(NetBodyMath.Arrived(Vector3.one, r, Vector3.one + new Vector3(0.0003f, 0f, 0f), r));
            Assert.IsFalse(NetBodyMath.Arrived(Vector3.one, r, Vector3.one + new Vector3(0.002f, 0f, 0f), r));
            Assert.IsFalse(NetBodyMath.Arrived(Vector3.one, r, Vector3.one, r * Quaternion.Euler(0f, 0.5f, 0f)));
        }

        [Test]
        public void Settle_IsFinerThanWhatTheServerSends()
        {
            // El seguidor queda quieto a menos distancia que lo que el servidor cuenta como movimiento: la diferencia no se ve.
            Assert.Less(NetBodyMath.SettleDistance, NetBodyMath.PositionEpsilon);
            Assert.Less(NetBodyMath.SettleAngle, NetBodyMath.AngleEpsilon);
        }

        [Test]
        public void Follow_ReachesSettleInAFewSteps()
        {
            // Desde lo mínimo que manda el servidor (3 mm), a 18/s y 50 Hz llega en pocos pasos y después no se mueve más.
            float alpha = NetBodyMath.FollowAlpha(18f, 0.02f);
            float d = NetBodyMath.PositionEpsilon;
            int steps = 0;
            while (d > NetBodyMath.SettleDistance && steps < 100) { d *= 1f - alpha; steps++; }
            Assert.Less(steps, 10);
        }
    }
}

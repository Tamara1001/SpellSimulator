using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>Pose de escritura de la pluma (KI-163): punta adelante y abajo, tomada en pinza cerca de la punta.</summary>
    public class PenGripMathTests
    {
        [Test]
        public void Vr_BajaLaPuntaRespectoDelRayo()
        {
            Vector3 ray = Vector3.forward;
            Vector3 tip = PenGripMath.TiltToward(ray, Vector3.down, PenGripMath.VrDownDegrees);
            Assert.AreEqual(PenGripMath.VrDownDegrees, Vector3.Angle(ray, tip), 0.1f);
            Assert.Less(tip.y, 0f, "hacia el piso");
            Assert.AreEqual(1f, tip.magnitude, 1e-4f);
        }

        [Test]
        public void Vr_RayoYaParaAbajo_SeQuedaIgual()
        {
            Vector3 tip = PenGripMath.TiltToward(Vector3.down, Vector3.down, PenGripMath.VrDownDegrees);
            Assert.Greater(Vector3.Dot(tip, Vector3.down), 0.999f);
        }

        [Test]
        public void Pinza_CercaDeLaPunta()
        {
            Vector3 tipPoint = new Vector3(0f, 1f, 0.5f), dir = new Vector3(0f, -1f, 1f);
            Vector3 grip = PenGripMath.GripPoint(tipPoint, dir);
            Assert.AreEqual(PenGripMath.GripFromTip, Vector3.Distance(grip, tipPoint), 1e-5f);
            Assert.Greater(Vector3.Dot(tipPoint - grip, dir.normalized), 0.99f * PenGripMath.GripFromTip, "la pinza queda detras de la punta");
        }
    }
}

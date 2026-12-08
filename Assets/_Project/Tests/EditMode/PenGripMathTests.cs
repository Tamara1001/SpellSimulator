using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>Pose de escritura de la pluma (KI-163): punta adelante y abajo, tomada en pinza cerca de la punta.</summary>
    public class PenGripMathTests
    {
        [Test]
        public void Pc_PuntaAdelanteYAbajo_NoHorizontal()
        {
            Vector3 tip = PenGripMath.PcTipDirection(1f);
            float below = Vector3.Angle(Vector3.ProjectOnPlane(tip, Vector3.up), tip);
            Assert.AreEqual(PenGripMath.PcDownDegrees, below, 0.5f, "baja como para escribir");
            Assert.Greater(below, 30f, "ya no va casi horizontal (antes 18°)");
            Assert.Greater(tip.z, 0f, "hacia adelante");
            Assert.Less(tip.y, 0f, "hacia abajo");
        }

        [Test]
        public void Pc_ManoDerechaApuntaAlCentro_IzquierdaAlReves()
        {
            Assert.Less(PenGripMath.PcTipDirection(1f).x, 0f, "derecha: punta un poco a la izquierda");
            Assert.Greater(PenGripMath.PcTipDirection(-1f).x, 0f, "izquierda: punta un poco a la derecha");
            Assert.AreEqual(0f, PenGripMath.PcTipDirection(0f).x, 1e-5f);
        }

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

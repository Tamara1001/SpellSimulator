using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>Movilidad con manos (MANOS2, bug 3): joystick de aire más corto, correr arrastrando más y señalar más tolerante.</summary>
    public class HandMobilityTests
    {
        [Test]
        public void JoystickDeAire_LlegaAFondoCon7cm()
        {
            Vector2 full = HandGestureMath.VirtualStick(Vector3.zero, new Vector3(0f, 0f, 0.07f), Vector3.forward, false);
            Assert.AreEqual(1f, full.magnitude, 1e-3f, "7 cm adelante = a fondo");
            Vector2 half = HandGestureMath.VirtualStick(Vector3.zero, new Vector3(0f, 0f, 0.0425f), Vector3.forward, false);
            Assert.AreEqual(0.5f, half.magnitude, 0.02f);
            Assert.AreEqual(Vector2.zero, HandGestureMath.VirtualStick(Vector3.zero, new Vector3(0.012f, 0f, 0f), Vector3.forward, false));
        }

        [Test]
        public void Correr_SoloArrastrandoLejosEnHorizontal()
        {
            Assert.IsFalse(HandGestureMath.StickRun(Vector3.zero, new Vector3(0f, 0f, 0.08f)), "a fondo todavía camina");
            Assert.IsTrue(HandGestureMath.StickRun(Vector3.zero, new Vector3(0.05f, 0f, 0.11f)), "más lejos corre");
            Assert.IsFalse(HandGestureMath.StickRun(Vector3.zero, new Vector3(0f, 0.2f, 0f)), "subir la mano no corre");
        }

        /// <summary>Mano señalando con los otros tres dedos a medio doblar (extensión 1,4: antes no contaba como doblados).</summary>
        private static HandSample LoosePoint()
        {
            var s = new HandSample
            {
                Wrist = Vector3.zero,
                IndexKnuckle = new Vector3(-0.025f, 0f, 0.09f), MiddleKnuckle = new Vector3(0f, 0f, 0.09f),
                RingKnuckle = new Vector3(0.02f, 0f, 0.085f), LittleKnuckle = new Vector3(0.04f, 0f, 0.075f),
                IndexTip = new Vector3(-0.03f, 0f, 0.155f),
                ThumbTip = new Vector3(-0.07f, 0.03f, 0.05f),
                MiddleMid = new Vector3(0f, -0.02f, 0.1f),
            };
            s.MiddleTip = s.MiddleKnuckle.normalized * (s.MiddleKnuckle.magnitude * 1.4f);
            s.RingTip = s.RingKnuckle.normalized * (s.RingKnuckle.magnitude * 1.4f);
            s.LittleTip = s.LittleKnuckle.normalized * (s.LittleKnuckle.magnitude * 1.4f);
            return s;
        }

        [Test]
        public void Senalar_ConLosDedosAMedioDoblar()
        {
            HandSample s = LoosePoint();
            HandGestureState g = HandGestureMath.Evaluate(s, default);
            Assert.IsTrue(g.Point, "índice estirado y los otros a medio doblar = señalar");
            Assert.IsFalse(g.Fist);
            s.ThumbTip = s.MiddleMid + new Vector3(-0.03f, 0f, 0f);
            Assert.IsTrue(HandGestureMath.Evaluate(s, g).ThumbTap, "el toque del pulgar a 3 cm ya confirma");
        }
    }
}

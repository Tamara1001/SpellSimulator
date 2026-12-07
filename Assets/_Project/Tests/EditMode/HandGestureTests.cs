using NUnit.Framework;
using SpellSimulator.Player;
using UnityEngine;

namespace SpellSimulator.Tests
{
    /// <summary>Gestos de manos: pellizco, puño, joystick virtual y orientacion (Docs/MANOS_QUEST_PLAN.md).</summary>
    public class HandGestureTests
    {
        // Mano derecha abierta, palma hacia abajo, dedos hacia +Z, pulgar hacia -X.
        private static HandSample Open()
        {
            return new HandSample
            {
                Wrist = Vector3.zero,
                IndexKnuckle = new Vector3(-0.025f, 0f, 0.09f), MiddleKnuckle = new Vector3(0f, 0f, 0.09f),
                RingKnuckle = new Vector3(0.02f, 0f, 0.085f), LittleKnuckle = new Vector3(0.04f, 0f, 0.075f),
                ThumbTip = new Vector3(-0.09f, 0f, 0.07f), IndexTip = new Vector3(-0.03f, 0f, 0.18f),
                MiddleTip = new Vector3(0f, 0f, 0.19f), RingTip = new Vector3(0.025f, 0f, 0.175f),
                LittleTip = new Vector3(0.055f, 0f, 0.145f),
            };
        }

        private static HandSample Fist()
        {
            HandSample s = Open();
            s.IndexTip = new Vector3(-0.025f, -0.02f, 0.07f);
            s.MiddleTip = new Vector3(0f, -0.02f, 0.065f);
            s.RingTip = new Vector3(0.02f, -0.02f, 0.06f);
            s.LittleTip = new Vector3(0.035f, -0.02f, 0.055f);
            s.ThumbTip = new Vector3(-0.025f, -0.02f, 0.075f);
            return s;
        }

        /// <summary>Señalar: indice estirado, el resto doblado; el pulgar lejos del mayor.</summary>
        private static HandSample Point()
        {
            HandSample s = Fist();
            s.IndexTip = Open().IndexTip;
            s.MiddleMid = new Vector3(-0.002f, -0.03f, 0.075f);
            s.ThumbTip = new Vector3(-0.05f, 0.02f, 0.06f);
            return s;
        }

        [Test]
        public void Senalar_SeReconoceYElToqueDelPulgarConfirma()
        {
            HandGestureState g = HandGestureMath.Evaluate(Point(), default);
            Assert.IsTrue(g.Point);
            Assert.IsFalse(g.ThumbTap || g.Fist || g.IndexPinch || g.MiddlePinch);
            HandSample tap = Point();
            tap.ThumbTip = tap.MiddleMid + new Vector3(0.012f, 0f, 0f);
            g = HandGestureMath.Evaluate(tap, g);
            Assert.IsTrue(g.Point && g.ThumbTap, "el toque del pulgar al costado del mayor confirma");
            // Histeresis: un poco mas lejos sigue tocando; bien lejos se suelta.
            tap.ThumbTip = tap.MiddleMid + new Vector3(0.035f, 0f, 0f);
            g = HandGestureMath.Evaluate(tap, g);
            Assert.IsTrue(g.ThumbTap);
            g = HandGestureMath.Evaluate(Point(), g);
            Assert.IsFalse(g.ThumbTap);
            Assert.IsFalse(HandGestureMath.Evaluate(Open(), g).Point, "con la mano abierta no se señala");
            Assert.IsFalse(HandGestureMath.Evaluate(Fist(), default).Point, "el puño no es señalar");
        }

        [Test]
        public void SoltarUnAve_PalmaArribaYSubidaSuave()
        {
            Assert.IsTrue(HandGestureMath.IsFloatRelease(Vector3.up, new Vector3(0f, 0.3f, 0.05f)));
            Assert.IsFalse(HandGestureMath.IsFloatRelease(Vector3.down, new Vector3(0f, 0.3f, 0f)), "palma abajo = cae");
            Assert.IsFalse(HandGestureMath.IsFloatRelease(Vector3.up, new Vector3(0f, 0.01f, 0f)), "sin subir = cae");
            Assert.IsFalse(HandGestureMath.IsFloatRelease(Vector3.up, new Vector3(0f, 0.8f, 1.5f)), "rapido = se arroja");
        }

        [Test]
        public void ManoAbierta_NoHaceNada()
        {
            HandGestureState g = HandGestureMath.Evaluate(Open(), default);
            Assert.IsFalse(g.Fist || g.IndexPinch || g.MiddlePinch);
        }

        [Test]
        public void Puño_GanaAlPellizco()
        {
            HandGestureState g = HandGestureMath.Evaluate(Fist(), default);
            Assert.IsTrue(g.Fist);
            Assert.IsFalse(g.IndexPinch);
        }

        [Test]
        public void PellizcoIndice_ConHisteresis()
        {
            HandSample s = Open();
            s.ThumbTip = s.IndexTip + new Vector3(-0.01f, 0f, 0f);
            HandGestureState g = HandGestureMath.Evaluate(s, default);
            Assert.IsTrue(g.IndexPinch);
            s.ThumbTip = s.IndexTip + new Vector3(-0.028f, 0f, 0f);
            Assert.IsTrue(HandGestureMath.Evaluate(s, g).IndexPinch, "se mantiene entre los dos umbrales");
            Assert.IsFalse(HandGestureMath.Evaluate(s, default).IndexPinch, "no empieza entre los dos umbrales");
            s.ThumbTip = s.IndexTip + new Vector3(-0.05f, 0f, 0f);
            Assert.IsFalse(HandGestureMath.Evaluate(s, g).IndexPinch);
        }

        [Test]
        public void PellizcoMayor_NoSeConfundeConElIndice()
        {
            HandSample s = Open();
            s.ThumbTip = s.MiddleTip + new Vector3(-0.008f, 0f, 0f);
            HandGestureState g = HandGestureMath.Evaluate(s, default);
            Assert.IsTrue(g.MiddlePinch);
            Assert.IsFalse(g.IndexPinch);
        }

        [Test]
        public void Palma_DerechaMiraAbajo_IzquierdaEspejada()
        {
            Assert.Greater(Vector3.Dot(HandGestureMath.PalmNormal(Open(), true), Vector3.down), 0.95f);
            HandSample s = Open();
            s.IndexKnuckle.x = -s.IndexKnuckle.x;
            s.LittleKnuckle.x = -s.LittleKnuckle.x;
            Assert.Greater(Vector3.Dot(HandGestureMath.PalmNormal(s, false), Vector3.down), 0.95f);
        }

        [Test]
        public void Stick_ZonaMuertaYTope()
        {
            Assert.AreEqual(Vector2.zero, HandGestureMath.VirtualStick(Vector3.zero, new Vector3(0.01f, 0f, 0f), Vector3.forward, false));
            Vector2 full = HandGestureMath.VirtualStick(Vector3.zero, new Vector3(0f, 0f, 0.3f), Vector3.forward, false);
            Assert.AreEqual(1f, full.y, 1e-4f);
            Assert.AreEqual(0f, full.x, 1e-4f);
        }

        [Test]
        public void Stick_SigueElRumboDeLaCabeza()
        {
            Vector2 v = HandGestureMath.VirtualStick(Vector3.zero, new Vector3(0.2f, 0f, 0f), Vector3.right, false);
            Assert.AreEqual(1f, v.y, 1e-4f, "mirando a +X, mover la mano a +X es avanzar");
            Vector2 up = HandGestureMath.VirtualStick(Vector3.zero, new Vector3(0f, 0.2f, 0f), Vector3.forward, true);
            Assert.AreEqual(1f, up.y, 1e-4f);
        }

        [Test]
        public void Apuntado_SaleDelHombro()
        {
            Vector3 head = new Vector3(0f, 1.6f, 0f);
            Vector3 d = HandGestureMath.AimDirection(head, Vector3.forward, true, new Vector3(0.16f, 1.42f, 0.4f));
            Assert.Greater(Vector3.Dot(d, Vector3.forward), 0.999f);
        }
    }
}

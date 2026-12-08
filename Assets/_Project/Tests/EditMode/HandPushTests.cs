using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>manos7, G7: empujón / tirón con la palma abierta (dispara una vez, se rearma al frenar).</summary>
    public class HandPushTests
    {
        private static readonly Vector3 Palm = Vector3.forward; // la palma mira hacia adelante

        [Test]
        public void Empujon_HaciaDondeMiraLaPalma()
        {
            bool armed = true;
            Assert.AreEqual(1, HandGestureMath.PalmPush(Palm, new Vector3(0f, 0.2f, 1.6f), true, ref armed));
            Assert.IsFalse(armed);
        }

        [Test]
        public void Tiron_HaciaAtras()
        {
            bool armed = true;
            Assert.AreEqual(-1, HandGestureMath.PalmPush(Palm, new Vector3(0f, 0f, -1.5f), true, ref armed));
        }

        [Test]
        public void UnaSolaVez_HastaFrenar()
        {
            bool armed = true;
            HandGestureMath.PalmPush(Palm, new Vector3(0f, 0f, 1.6f), true, ref armed);
            Assert.AreEqual(0, HandGestureMath.PalmPush(Palm, new Vector3(0f, 0f, 1.6f), true, ref armed), "sin frenar no repite");
            Assert.AreEqual(0, HandGestureMath.PalmPush(Palm, new Vector3(0f, 0f, 0.8f), true, ref armed), "a media velocidad tampoco");
            HandGestureMath.PalmPush(Palm, new Vector3(0f, 0f, 0.1f), true, ref armed);
            Assert.AreEqual(1, HandGestureMath.PalmPush(Palm, new Vector3(0f, 0f, 1.6f), true, ref armed), "frenó: se rearmó");
        }

        [Test]
        public void Lento_DeCostado_OConLaManoCerrada_NoDispara()
        {
            bool armed = true;
            Assert.AreEqual(0, HandGestureMath.PalmPush(Palm, new Vector3(0f, 0f, 1f), true, ref armed), "lento");
            Assert.AreEqual(0, HandGestureMath.PalmPush(Palm, new Vector3(1.6f, 0f, 0.3f), true, ref armed), "de costado (saludar)");
            Assert.AreEqual(0, HandGestureMath.PalmPush(Palm, new Vector3(0f, 0f, 2f), false, ref armed), "mano no abierta");
            Assert.IsTrue(armed, "nada de eso gasta el disparo");
        }

        [Test]
        public void ManoAbierta_LosCuatroDedos()
        {
            var open = new HandSample
            {
                Wrist = Vector3.zero, IndexKnuckle = new Vector3(-0.02f, 0f, 0.085f), MiddleKnuckle = new Vector3(0f, 0f, 0.09f),
                RingKnuckle = new Vector3(0.018f, 0f, 0.085f), LittleKnuckle = new Vector3(0.035f, 0f, 0.075f),
                IndexTip = new Vector3(-0.02f, 0f, 0.16f), MiddleTip = new Vector3(0f, 0f, 0.17f),
                RingTip = new Vector3(0.018f, 0f, 0.16f), LittleTip = new Vector3(0.035f, 0f, 0.135f),
            };
            Assert.IsTrue(HandGestureMath.IsOpenHand(open));
            open.LittleTip = open.LittleKnuckle + new Vector3(0f, -0.02f, -0.01f);
            Assert.IsFalse(HandGestureMath.IsOpenHand(open), "meñique doblado");
        }
    }
}

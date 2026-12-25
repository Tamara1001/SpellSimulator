using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>
    /// Gestos de dos manos (manos4, opción B de Tamara): tocar el dorso con el índice de la otra mano (como los botones del mando),
    /// juntar y separar las palmas (grimorio) y el marco (vista de frente).
    /// </summary>
    public class HandTwoGestureTests
    {
        /// <summary>
        /// Mano abierta con la palma hacia abajo y los dedos hacia +Z, girada <paramref name="rotation"/> alrededor de la muñeca.
        /// Palma abajo: el dorso mira a +Y; el pulgar queda a la izquierda (-X) en la derecha y a la derecha (+X) en la izquierda.
        /// </summary>
        private static HandSample Hand(bool right, Vector3 wrist, Quaternion rotation)
        {
            float t = right ? -1f : 1f; // lado del pulgar
            Vector3 P(float x, float y, float z) => wrist + rotation * new Vector3(x, y, z);
            return new HandSample
            {
                Wrist = wrist,
                IndexKnuckle = P(0.02f * t, 0f, 0.085f), MiddleKnuckle = P(0f, 0f, 0.09f),
                RingKnuckle = P(-0.018f * t, 0f, 0.085f), LittleKnuckle = P(-0.035f * t, 0f, 0.075f),
                IndexTip = P(0.02f * t, 0f, 0.155f), MiddleTip = P(0f, 0f, 0.165f), RingTip = P(-0.018f * t, 0f, 0.155f),
                LittleTip = P(-0.035f * t, 0f, 0.135f), ThumbTip = P(0.06f * t, 0f, 0.06f), MiddleMid = P(0f, 0f, 0.125f),
            };
        }

        private static HandSample Hand(bool right, Vector3 wrist) => Hand(right, wrist, Quaternion.identity);

        /// <summary>La mano entera corrida para que la yema del índice quede en <paramref name="tip"/>.</summary>
        private static HandSample WithIndexAt(HandSample s, Vector3 tip)
        {
            Vector3 d = tip - s.IndexTip;
            s.Wrist += d; s.ThumbTip += d; s.IndexTip += d; s.MiddleTip += d; s.RingTip += d; s.LittleTip += d;
            s.IndexKnuckle += d; s.MiddleKnuckle += d; s.RingKnuckle += d; s.LittleKnuckle += d; s.MiddleMid += d;
            return s;
        }

        private static readonly Vector3 RightWristBack = new Vector3(0f, 0.02f, 0f);
        private static readonly Vector3 RightHandBack = new Vector3(0f, 0.015f, 0.065f);

        /// <summary>El índice izquierdo toca (o no) el punto dado de la mano derecha (muñeca derecha en el origen).</summary>
        private static HandEvent Touch(ref TwoHandState state, float now, Vector3? tip)
        {
            HandSample right = Hand(true, Vector3.zero);
            HandSample left = WithIndexAt(Hand(false, Vector3.zero), tip ?? new Vector3(-0.3f, 0f, 0f));
            return HandGestureMath.StepTwoHands(left, true, right, true, ref state, now);
        }

        [Test]
        public void Dorso_ZonasMunecaYMano_YElLadoDeLaPalmaNoCuenta()
        {
            HandSample right = Hand(true, Vector3.zero);
            Assert.AreEqual(BackZone.Wrist, HandGestureMath.BackTouch(right, true, RightWristBack, BackZone.None));
            Assert.AreEqual(BackZone.Hand, HandGestureMath.BackTouch(right, true, RightHandBack, BackZone.None));
            Assert.AreEqual(BackZone.None, HandGestureMath.BackTouch(right, true, new Vector3(0f, -0.02f, 0.03f), BackZone.None), "palma");
            Assert.AreEqual(BackZone.None, HandGestureMath.BackTouch(right, true, new Vector3(0f, 0.08f, 0.03f), BackZone.None), "lejos");
            Assert.AreEqual(BackZone.None, HandGestureMath.BackTouch(right, true, new Vector3(0f, 0.02f, 0.03f), BackZone.None), "hueco entre zonas");
            Assert.AreEqual(BackZone.Wrist, HandGestureMath.BackTouch(right, true, new Vector3(0f, 0.02f, 0.025f), BackZone.Wrist), "histeresis");
        }

        [Test]
        public void DorsoDeLaMunecaDerecha_ToqueRecarga_MantenerCambiaTinta()
        {
            var s = TwoHandState.Initial;
            Assert.AreEqual(HandEvent.None, Touch(ref s, 0f, RightWristBack));
            Assert.AreEqual(HandEvent.None, Touch(ref s, 0.2f, RightWristBack));
            Assert.AreEqual(HandEvent.Reload, Touch(ref s, 0.3f, null), "al soltar antes de 0,6 s");

            s = TwoHandState.Initial;
            Touch(ref s, 1f, RightWristBack);
            Assert.AreEqual(HandEvent.InkCycle, Touch(ref s, 1.65f, RightWristBack));
            Assert.AreEqual(HandEvent.None, Touch(ref s, 1.9f, RightWristBack));
            Assert.AreEqual(HandEvent.None, Touch(ref s, 2f, null), "soltar despues de mantener no recarga");
        }

        [Test]
        public void DorsoDeLaManoDerecha_ToqueSiguiente_MantenerArroja_IntermedioNada()
        {
            var s = TwoHandState.Initial;
            Touch(ref s, 0f, RightHandBack);
            Assert.AreEqual(HandEvent.NextOrPin, Touch(ref s, 0.2f, null));

            s = TwoHandState.Initial;
            Touch(ref s, 1f, RightHandBack);
            Assert.AreEqual(HandEvent.Throw, Touch(ref s, 1.7f, RightHandBack));
            Assert.AreEqual(HandEvent.None, Touch(ref s, 1.8f, null));

            s = TwoHandState.Initial;
            Touch(ref s, 3f, RightHandBack);
            Assert.AreEqual(HandEvent.None, Touch(ref s, 3.5f, null), "entre 0,4 y 0,6 s no hace nada (como la B)");
        }

        [Test]
        public void DorsoDeLaMunecaIzquierda_DeshaceUnaVez()
        {
            var s = TwoHandState.Initial;
            HandSample left = Hand(false, Vector3.zero);
            HandSample away = WithIndexAt(Hand(true, Vector3.zero), new Vector3(0.3f, 0f, 0f));
            HandSample touching = WithIndexAt(Hand(true, Vector3.zero), new Vector3(0f, 0.02f, 0f));
            Assert.AreEqual(HandEvent.Undo, HandGestureMath.StepTwoHands(left, true, touching, true, ref s, 0f));
            Assert.AreEqual(HandEvent.None, HandGestureMath.StepTwoHands(left, true, touching, true, ref s, 0.5f));
            Assert.AreEqual(HandEvent.None, HandGestureMath.StepTwoHands(left, true, away, true, ref s, 0.6f));
            Assert.AreEqual(HandEvent.Undo, HandGestureMath.StepTwoHands(left, true, touching, true, ref s, 0.7f));
        }

        [Test]
        public void ConLaManoCerrada_NoToca()
        {
            var s = TwoHandState.Initial;
            HandSample right = Hand(true, Vector3.zero);
            HandSample fist = WithIndexAt(Hand(false, Vector3.zero), RightWristBack);
            fist.IndexTip = fist.IndexKnuckle + new Vector3(0f, -0.02f, -0.02f); // doblado
            HandGestureMath.StepTwoHands(fist, true, right, true, ref s, 0f);
            Assert.AreEqual(BackZone.None, s.LeftOnRight);
        }

        [Test]
        public void PerderElRastreo_CancelaSinDisparar()
        {
            var s = TwoHandState.Initial;
            Touch(ref s, 0f, RightWristBack);
            HandSample any = Hand(true, Vector3.zero);
            Assert.AreEqual(HandEvent.None, HandGestureMath.StepTwoHands(any, false, any, true, ref s, 0.2f));
            Assert.AreEqual(HandEvent.None, Touch(ref s, 0.3f, null));
        }

        private static readonly Quaternion PalmLeft = Quaternion.Euler(0f, 0f, -90f);  // derecha: palma hacia -X
        private static readonly Quaternion PalmRight = Quaternion.Euler(0f, 0f, 90f);  // izquierda: palma hacia +X

        [Test]
        public void Palmas_JuntarYSeparar_AbreElGrimorio()
        {
            var s = TwoHandState.Initial;
            HandSample lJoined = Hand(false, new Vector3(-0.02f, 0f, 0f), PalmRight), rJoined = Hand(true, new Vector3(0.02f, 0f, 0f), PalmLeft);
            HandSample lApart = Hand(false, new Vector3(-0.15f, 0f, 0f), PalmRight), rApart = Hand(true, new Vector3(0.15f, 0f, 0f), PalmLeft);
            Assert.IsTrue(HandGestureMath.PalmsJoined(lJoined, rJoined, false));
            Assert.AreEqual(HandEvent.None, HandGestureMath.StepTwoHands(lJoined, true, rJoined, true, ref s, 0f));
            Assert.AreEqual(HandEvent.None, HandGestureMath.StepTwoHands(lJoined, true, rJoined, true, ref s, 0.2f));
            Assert.AreEqual(HandEvent.Grimoire, HandGestureMath.StepTwoHands(lApart, true, rApart, true, ref s, 0.3f));
            Assert.AreEqual(HandEvent.None, HandGestureMath.StepTwoHands(lApart, true, rApart, true, ref s, 0.4f));
        }

        [Test]
        public void Palmas_RozarUnInstante_NoAbre()
        {
            var s = TwoHandState.Initial;
            HandSample lJoined = Hand(false, new Vector3(-0.02f, 0f, 0f), PalmRight), rJoined = Hand(true, new Vector3(0.02f, 0f, 0f), PalmLeft);
            HandSample lApart = Hand(false, new Vector3(-0.15f, 0f, 0f), PalmRight), rApart = Hand(true, new Vector3(0.15f, 0f, 0f), PalmLeft);
            HandGestureMath.StepTwoHands(lJoined, true, rJoined, true, ref s, 0f);
            Assert.AreEqual(HandEvent.None, HandGestureMath.StepTwoHands(lApart, true, rApart, true, ref s, 0.05f));
        }

        [Test]
        public void Palmas_JuntasYQuietas_NoAbre()
        {
            var s = TwoHandState.Initial;
            HandSample l = Hand(false, new Vector3(-0.02f, 0f, 0f), PalmRight), r = Hand(true, new Vector3(0.02f, 0f, 0f), PalmLeft);
            for (int i = 0; i < 20; i++) Assert.AreEqual(HandEvent.None, HandGestureMath.StepTwoHands(l, true, r, true, ref s, i * 0.1f));
        }

        private static void Frame(out HandSample left, out HandSample right, bool closed)
        {
            left = Hand(false, new Vector3(-0.12f, 0f, 0f));
            right = Hand(true, new Vector3(0.12f, 0f, 0f));
            if (!closed) return;
            left.IndexTip = right.ThumbTip = new Vector3(0f, 0.05f, 0.16f);
            right.IndexTip = left.ThumbTip = new Vector3(0f, -0.05f, 0.16f);
        }

        [Test]
        public void Marco_DisparaUnaVez_YConEsperaOtraVez()
        {
            var s = TwoHandState.Initial;
            Frame(out HandSample l, out HandSample r, true);
            Frame(out HandSample lo, out HandSample ro, false);
            Assert.IsTrue(HandGestureMath.IsFrame(l, r, false));
            Assert.AreEqual(HandEvent.Frame, HandGestureMath.StepTwoHands(l, true, r, true, ref s, 0f));
            Assert.AreEqual(HandEvent.None, HandGestureMath.StepTwoHands(l, true, r, true, ref s, 0.1f));
            HandGestureMath.StepTwoHands(lo, true, ro, true, ref s, 0.2f);
            Assert.AreEqual(HandEvent.None, HandGestureMath.StepTwoHands(l, true, r, true, ref s, 0.3f), "espera 0,5 s");
            HandGestureMath.StepTwoHands(lo, true, ro, true, ref s, 0.5f);
            Assert.AreEqual(HandEvent.Frame, HandGestureMath.StepTwoHands(l, true, r, true, ref s, 0.8f));
        }

        [Test]
        public void ManosAbiertasSueltas_NoDisparanNada()
        {
            var s = TwoHandState.Initial;
            HandSample l = Hand(false, new Vector3(-0.25f, 0f, 0f)), r = Hand(true, new Vector3(0.25f, 0f, 0f));
            for (int i = 0; i < 10; i++) Assert.AreEqual(HandEvent.None, HandGestureMath.StepTwoHands(l, true, r, true, ref s, i * 0.1f));
        }
    }
}

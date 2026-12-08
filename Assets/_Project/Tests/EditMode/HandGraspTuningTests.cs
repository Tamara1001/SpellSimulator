using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>manos6: ajuste de G1–G6 con los reportes de Tamara (agarrar de la mesa, lápiz con pellizco).</summary>
    public class HandGraspTuningTests
    {
        /// <summary>Mano con los cuatro dedos a la misma extensión (yema-muñeca / nudillo-muñeca) y el pulgar lejos.</summary>
        private static HandSample Curled(float extension)
        {
            const float knuckle = 0.09f;
            Vector3 K(float x) => new Vector3(x, 0f, knuckle);
            // Yema a |nudillo| × extensión de la muñeca (cada dedo con su propio largo de nudillo), 3 cm hacia la palma.
            Vector3 T(float x)
            {
                float reach = K(x).magnitude * extension;
                return new Vector3(x, -0.03f, Mathf.Sqrt(Mathf.Max(0f, reach * reach - x * x - 0.0009f)));
            }
            return new HandSample
            {
                Wrist = Vector3.zero,
                IndexKnuckle = K(-0.02f), MiddleKnuckle = K(0f), RingKnuckle = K(0.018f), LittleKnuckle = K(0.035f),
                IndexTip = T(-0.02f), MiddleTip = T(0f), RingTip = T(0.018f), LittleTip = T(0.035f),
                ThumbTip = new Vector3(-0.08f, 0f, 0.04f), MiddleMid = new Vector3(0f, -0.02f, 0.1f),
            };
        }

        [Test]
        public void ManoAMedioCerrar_SoloEsPunoAlLadoDeAlgoAgarrable()
        {
            HandSample half = Curled(1.38f);
            Assert.AreEqual(1.38f, HandGestureMath.Extension(half.Wrist, half.IndexKnuckle, half.IndexTip), 0.01f);
            Assert.IsFalse(HandGestureMath.Evaluate(half, default, false).Fist, "en el aire: no agarra");
            Assert.IsTrue(HandGestureMath.Evaluate(half, default, true).Fist, "al lado de una caja o algo en la mesa: agarra");
        }

        [Test]
        public void PunoCercano_SeSueltaIgualQueElDeSiempre()
        {
            var holding = new HandGestureState { Fist = true };
            Assert.IsTrue(HandGestureMath.Evaluate(Curled(1.45f), holding, true).Fist, "histeresis: sigue agarrando");
            Assert.IsFalse(HandGestureMath.Evaluate(Curled(1.6f), holding, true).Fist, "abrir la mano suelta");
        }

        [Test]
        public void ManoAbierta_NoEsPunoNiAlLado()
        {
            Assert.IsFalse(HandGestureMath.Evaluate(Curled(1.75f), default, true).Fist);
        }

        [Test]
        public void Constantes_Coherentes()
        {
            Assert.Less(HandGestureMath.CurlOn, HandGestureMath.CurlOnNear);
            Assert.Less(HandGestureMath.CurlOnNear, HandGestureMath.CurlOff, "la histeresis se mantiene");
            Assert.Less(HandGestureMath.CurlOnNear, HandGestureMath.PointOn, "señalar no se confunde con el puño");
            Assert.Greater(HandGestureMath.NearRadius, HandGestureMath.NearReach);
        }
    }
}

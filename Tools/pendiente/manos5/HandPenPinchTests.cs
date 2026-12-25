using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>manos5: con manos rastreadas, la pluma va en la pinza de los dedos reales (no en la palma).</summary>
    public class HandPenPinchTests
    {
        private static HandSample Sample(float gap)
        {
            return new HandSample
            {
                Wrist = Vector3.zero, MiddleKnuckle = new Vector3(0f, 0f, 0.09f), IndexKnuckle = new Vector3(-0.02f, 0f, 0.085f),
                IndexTip = new Vector3(-0.02f, -0.03f, 0.13f), ThumbTip = new Vector3(-0.02f, -0.03f + gap, 0.13f),
            };
        }

        [Test]
        public void PinzaCerrada_EntreLasYemas()
        {
            HandSample s = Sample(0.01f);
            Vector3 tips = (s.ThumbTip + s.IndexTip) * 0.5f;
            Assert.Less(Vector3.Distance(HandGestureMath.PenPinch(s), tips), 1e-4f);
        }

        [Test]
        public void PinzaAbierta_SeAcercaAlNudilloDelIndice()
        {
            HandSample s = Sample(0.1f);
            Vector3 tips = (s.ThumbTip + s.IndexTip) * 0.5f;
            Vector3 half = (tips + s.IndexKnuckle) * 0.5f;
            Assert.Less(Vector3.Distance(HandGestureMath.PenPinch(s), half), 1e-4f);
        }

        [Test]
        public void NoEstaEnLaPalma()
        {
            HandSample s = Sample(0.02f);
            Assert.Greater(Vector3.Distance(HandGestureMath.PenPinch(s), HandGestureMath.Palm(s)), 0.05f);
        }
    }
}

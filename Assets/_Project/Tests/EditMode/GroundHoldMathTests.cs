using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>escalera17: el jugador sin input se queda quieto en la rampa de la torre (no baja solo).</summary>
    public class GroundHoldMathTests
    {
        private static readonly Vector3 Ramp = Quaternion.Euler(-21f, 0f, 0f) * Vector3.up;   // rampa que sube hacia +Z, como la de la torre

        [Test]
        public void SinInput_LoLentoSeFrenaEntero_YLoRapidoNo()
        {
            Vector3 downhill = Vector3.ProjectOnPlane(Vector3.back, Ramp).normalized;
            Vector3 slow = downhill * 0.3f + (-Ramp) * 0.5f;          // bajando despacio y apretado contra la rampa
            Vector3 kept = GroundHoldMath.StopIfSlow(slow, Ramp);
            Assert.AreEqual(0f, GroundHoldMath.Slide(kept, Ramp).magnitude, 1e-5f, "no se arrastra rampa abajo");
            Assert.AreEqual(-0.5f, Vector3.Dot(kept, Ramp), 1e-5f, "lo que va contra la rampa queda");
            Vector3 fast = downhill * 2f;
            Assert.AreEqual(fast, GroundHoldMath.StopIfSlow(fast, Ramp), "un empujón fuerte no se borra de golpe");
        }

        [Test]
        public void FrenadaSinInput_TambienFrenaLoQueBaja()
        {
            Vector3 downhill = Vector3.ProjectOnPlane(Vector3.back, Ramp).normalized * 1.5f;
            Vector3 brake = GroundHoldMath.IdleBrake(downhill, Ramp, 2f);
            Assert.AreEqual(-3f, Vector3.Dot(brake, downhill.normalized), 1e-4f, "frena a lo largo de la rampa");
            Assert.Greater(brake.y, 0.5f, "frena también la bajada (la frenada vieja era solo horizontal)");
        }

        [Test]
        public void SeSostiene_SoloSinInput_ConSueloReciente_YSinSalto()
        {
            Assert.IsTrue(GroundHoldMath.ShouldHold(false, 10f, 10f, 0f, Ramp));
            Assert.IsTrue(GroundHoldMath.ShouldHold(false, 10.1f, 10f, 0f, Ramp), "un instante sin suelo (borde, empujón) sigue sostenido");
            Assert.IsFalse(GroundHoldMath.ShouldHold(false, 10.3f, 10f, 0f, Ramp), "cayendo de verdad, no");
            Assert.IsFalse(GroundHoldMath.ShouldHold(true, 10f, 10f, 0f, Ramp), "con input camina");
            Assert.IsFalse(GroundHoldMath.ShouldHold(false, 10f, 10f, 9.9f, Ramp), "recién saltó");
            Assert.IsFalse(GroundHoldMath.ShouldHold(false, 10f, 10f, 0f, Vector3.right), "una pared no sostiene");
        }
    }
}

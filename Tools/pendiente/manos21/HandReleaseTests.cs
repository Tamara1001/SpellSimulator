using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>manos21: soltar con manos sin que salga volando, y velocidad VR proporcional al empuje.</summary>
    public class HandReleaseTests
    {
        [Test]
        public void SoltarSinGesto_CaeCasiQuieto()
        {
            Vector3 v = new Vector3(0f, 0f, 2.5f), w = new Vector3(0f, 8f, 0f); // salto de la pose al abrir los dedos
            HandReleaseMath.Filter(ref v, ref w, 0.6f);
            Assert.LessOrEqual(v.magnitude, HandReleaseMath.DropMaxSpeed + 1e-4f);
            Assert.AreEqual(Vector3.zero, w, "sin palanca de muñeca");
        }

        [Test]
        public void TirarConGestoClaro_Arroja()
        {
            Vector3 v = new Vector3(0f, 1f, 3f), w = new Vector3(0f, 10f, 0f);
            HandReleaseMath.Filter(ref v, ref w, 2.2f);
            Assert.AreEqual(new Vector3(0f, 1f, 3f), v);
            Assert.AreEqual(3f, w.y, 1e-4f, "la palanca se usa poco");
        }

        [Test]
        public void PicoDeVelocidad_DuraUnInstante()
        {
            float peak = HandReleaseMath.StepPeak(0f, 2f, 1f / 72f);
            Assert.AreEqual(2f, peak, 1e-4f);
            for (int i = 0; i < 5; i++) peak = HandReleaseMath.StepPeak(peak, 0.2f, 1f / 72f); // la mano frena al abrir (0,07 s)
            Assert.IsTrue(HandReleaseMath.IsThrow(peak), "el tiro de recién todavía cuenta");
            for (int i = 0; i < 40; i++) peak = HandReleaseMath.StepPeak(peak, 0.2f, 1f / 72f);
            Assert.IsFalse(HandReleaseMath.IsThrow(peak), "medio segundo después ya no");
        }

        [Test]
        public void VelocidadVr_SigueAlEmpuje()
        {
            Assert.AreEqual(0f, MovementMath.VrSpeedFraction(0.05f));
            float poco = MovementMath.VrSpeedFraction(0.3f), medio = MovementMath.VrSpeedFraction(0.6f);
            Assert.Less(poco, 0.2f, "empujar poco = paso lento");
            Assert.Greater(medio, poco);
            Assert.Less(medio, 0.5f);
            Assert.AreEqual(1f, MovementMath.VrSpeedFraction(1f), 1e-4f);
        }
    }
}

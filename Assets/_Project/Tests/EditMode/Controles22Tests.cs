using NUnit.Framework;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>controles22: lo soltado cae mas lento y mas tiempo, se da por apoyado al quedar quieto y la marca late y se apaga.</summary>
    public class Controles22Tests
    {
        [Test]
        public void CaidaLenta_TresSegundosYCaeCasiAUnMetroPorSegundo()
        {
            Assert.GreaterOrEqual(SlowFallMath.Seconds, 3f);
            float v = SlowFallMath.TerminalSpeed(9.81f, SlowFallMath.Damping);
            Assert.Less(v, 1.2f, "mas lento que en controles21");
            Assert.Greater(v, 0.6f, "pero se ve caer");
            Assert.IsTrue(SlowFallMath.Active(2.5f));
        }

        [Test]
        public void Apoyado_SoloQuietoYDespuesDeSalir()
        {
            Assert.IsFalse(SlowFallMath.Landed(0.1f, 0f), "recien soltada todavia no cuenta");
            Assert.IsFalse(SlowFallMath.Landed(1f, 0.9f), "cayendo");
            Assert.IsTrue(SlowFallMath.Landed(1f, 0.02f));
        }

        [Test]
        public void Marca_LateYSeApagaAlFinal()
        {
            Assert.IsTrue(LostBeaconMath.Active(1f));
            Assert.IsFalse(LostBeaconMath.Active(LostBeaconMath.Seconds + 0.01f));
            Assert.AreEqual(1f, LostBeaconMath.Fade(1f), 1e-5f);
            Assert.AreEqual(0f, LostBeaconMath.Fade(LostBeaconMath.Seconds), 1e-5f);
            for (float t = 0f; t < 2f; t += 0.13f)
            {
                float p = LostBeaconMath.Pulse(t);
                Assert.That(p, Is.InRange(0f, 1f));
            }
        }
    }
}

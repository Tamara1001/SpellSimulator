using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;
using SpellSimulator.Rendering;

namespace SpellSimulator.Tests
{
    /// <summary>controles21: el grip agarra con histeresis, los dedos se reparten entre los dos gatillos y lo soltado cae lento.</summary>
    public class Controles21Tests
    {
        [Test]
        public void Grip_AgarraAlPasarLaMitad_YSueltaAlAflojarBastante()
        {
            var s = new GrabTriggerMath.State();
            s.Step(0.3f);
            Assert.IsFalse(s.Held);
            s.Step(0.6f);
            Assert.IsTrue(s.Down && s.Held);
            s.Step(0.3f);
            Assert.IsTrue(s.Held, "aflojar un poco no suelta");
            s.Step(0.1f);
            Assert.IsTrue(s.Up && !s.Held);
        }

        [Test]
        public void Dedos_CadaGatilloCierraLosSuyos()
        {
            // El grip a fondo cierra mayor, anular y meñique; el gatillo suelto deja el índice abierto (y al revés).
            Assert.AreEqual(1f, GrabTriggerMath.FistCurl(1f));
            Assert.AreEqual(0f, GrabTriggerMath.FistCurl(0f));
            Assert.Greater(GrabTriggerMath.FistCurl(0.5f), 0.4f);
        }

        [Test]
        public void CaidaLenta_SoloSoltadoSinEnvion_YPorUnRato()
        {
            Assert.IsTrue(SlowFallMath.Applies(0f));
            Assert.IsTrue(SlowFallMath.Applies(1f));
            Assert.IsFalse(SlowFallMath.Applies(3f), "lo arrojado vuela normal");
            Assert.IsTrue(SlowFallMath.Active(0.5f));
            Assert.IsFalse(SlowFallMath.Active(SlowFallMath.Seconds + 0.01f));
            float v = SlowFallMath.TerminalSpeed(9.81f, SlowFallMath.Damping);
            Assert.Less(v, 2f, "cae a menos de 2 m/s");
            Assert.Greater(v, 0.8f, "pero cae (no flota)");
        }

        [Test]
        public void ContornoDeCerca_DistintoDelRayo()
        {
            Color far = AimOutlineMath.Tint(0.5f), near = AimOutlineMath.NearTint(0.5f);
            Assert.Greater(near.b - near.r, 0.1f, "de cerca: frio");
            Assert.Less(far.b - far.r, 0.05f, "con el rayo: crema");
        }
    }
}

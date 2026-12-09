using NUnit.Framework;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>sprint18: correr sigue hasta quedarse quieto (no se apaga al centrar el stick ni al soltar Shift).</summary>
    public class SprintLatchTests
    {
        private const float Dt = 0.02f;

        [Test]
        public void UnToque_SigueCorriendo_AunqueSeSuelteYSeCentreElStick()
        {
            var s = new SprintLatch();
            Assert.IsTrue(s.Step(true, 4f, true, Dt), "al apretar, corre");
            Assert.IsTrue(s.Step(false, 4f, true, Dt), "soltó Shift: sigue");
            for (int i = 0; i < 5; i++) Assert.IsTrue(s.Step(false, 3f, false, Dt), "centró el stick un instante, todavía en marcha");
            Assert.IsTrue(s.Step(false, 0.1f, false, Dt), "frenando para girar (menos de 0,25 s quieto)");
            Assert.IsTrue(s.Step(false, 4f, true, Dt), "y retoma corriendo");
        }

        [Test]
        public void QuietoUnRato_DejaDeCorrer_YNoVuelveSinApretar()
        {
            var s = new SprintLatch();
            s.Step(true, 4f, true, Dt);
            int steps = 0;
            while (s.Step(false, 0.05f, false, Dt) && steps < 100) steps++;
            Assert.AreEqual(SprintLatch.StillSeconds, (steps + 1) * Dt, Dt * 1.01f, "se apaga a los ~0,25 s quieto");
            Assert.IsFalse(s.Step(false, 4f, true, Dt), "caminar de nuevo no vuelve a correr solo");
        }

        [Test]
        public void ContraUnaPared_ConInput_SigueCorriendo_YStopLoApaga()
        {
            var s = new SprintLatch();
            s.Step(true, 4f, true, Dt);
            for (int i = 0; i < 50; i++) Assert.IsTrue(s.Step(false, 0f, true, Dt), "empujando contra la pared no está quieto");
            s.Stop();
            Assert.IsFalse(s.On);
            Assert.IsFalse(s.Step(false, 4f, true, Dt));
        }

        [Test]
        public void ShiftMantenido_QuietoNoSeApaga()
        {
            var s = new SprintLatch();
            for (int i = 0; i < 50; i++) Assert.IsTrue(s.Step(true, 0f, false, Dt), "Shift apretado: corre apenas arranque");
        }
    }
}

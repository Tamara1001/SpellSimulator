using NUnit.Framework;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    public class HintDwellMathTests
    {
        private const float Dt = 1f / 60f;

        private static bool Run(ref HintDwellState s, int target, float degPerSec, float seconds, bool engaged = false)
        {
            bool shown = false;
            for (float t = 0f; t < seconds; t += Dt) shown = HintDwellMath.Step(ref s, target, degPerSec, Dt, engaged);
            return shown;
        }

        [Test]
        public void SaleSoloDespuesDeMirarLoMismoUnRato()
        {
            var s = new HintDwellState();
            Assert.IsFalse(Run(ref s, 7, 0f, HintDwellMath.DwellSeconds * 0.5f), "a medio camino todavía no");
            Assert.IsTrue(Run(ref s, 7, 0f, HintDwellMath.DwellSeconds * 0.6f), "pasado el tiempo, sí");
        }

        [Test]
        public void BarrerConLaVistaNoLasMuestra()
        {
            var s = new HintDwellState();
            Assert.IsFalse(Run(ref s, 7, HintDwellMath.CalmDegreesPerSecond * 3f, 3f), "girando rápido sobre lo mismo");
            var t = new HintDwellState();
            bool shown = false;
            // Pasa por objetos distintos cada 0,3 s: nunca llega.
            for (int i = 1; i <= 10; i++) shown |= Run(ref t, i, 0f, 0.3f);
            Assert.IsFalse(shown, "recorriendo objetos uno tras otro");
        }

        [Test]
        public void SiguenMientrasSeMireLoMismoYSeOcultanAlCambiar()
        {
            var s = new HintDwellState();
            Assert.IsTrue(Run(ref s, 7, 0f, HintDwellMath.DwellSeconds + 0.1f));
            Assert.IsTrue(Run(ref s, 7, HintDwellMath.CalmDegreesPerSecond * 3f, 0.5f), "ya salieron: mover la mira no las saca");
            Assert.IsFalse(HintDwellMath.Step(ref s, 8, 0f, Dt), "otro objeto: se ocultan y se espera de nuevo");
        }

        [Test]
        public void UnParpadeoDelRayoNoReiniciaLaEspera()
        {
            var s = new HintDwellState();
            Run(ref s, 7, 0f, HintDwellMath.DwellSeconds * 0.7f);
            Run(ref s, 0, 0f, HintDwellMath.LostGrace * 0.5f);
            Assert.IsTrue(Run(ref s, 7, 0f, HintDwellMath.DwellSeconds * 0.4f), "el tiempo de antes del parpadeo cuenta");
            Run(ref s, 0, 0f, HintDwellMath.LostGrace * 2f);
            Assert.IsFalse(HintDwellMath.Step(ref s, 7, 0f, Dt), "sin mirar nada un rato: vuelve a esperar");
        }

        [Test]
        public void UsandoLoMiradoSalenEnseguida()
        {
            var s = new HintDwellState();
            Assert.IsTrue(HintDwellMath.Step(ref s, 7, 200f, Dt, engaged: true));
        }
    }
}

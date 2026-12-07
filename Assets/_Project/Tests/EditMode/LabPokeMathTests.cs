using NUnit.Framework;
using SpellSimulator.Lab;
using UnityEngine;

namespace SpellSimulator.Tests
{
    public class LabPokeMathTests
    {
        private static readonly Vector2 Half = new Vector2(0.04f, 0.04f);

        private static bool Feed(ref LabPokeState s, float y, float t, float x = 0f) =>
            LabPokeMath.Step(ref s, new Vector3(x, y, 0f), Half, t);

        [Test]
        public void EntrarPorLaCara_DisparaUnaSolaVez()
        {
            var s = new LabPokeState { LastPress = -10f };
            Assert.IsFalse(Feed(ref s, 0.03f, 0f));   // delante: arma
            Assert.IsTrue(s.Armed);
            Assert.IsFalse(Feed(ref s, -0.005f, 0.05f)); // hunde poco: todavía no
            Assert.IsTrue(Feed(ref s, -0.015f, 0.1f));   // hunde lo suficiente: toque
            Assert.IsFalse(Feed(ref s, -0.02f, 0.15f));  // sigue adentro: no repite
            Assert.IsTrue(s.Down);
        }

        [Test]
        public void SinPasarPorDelante_NoDispara()
        {
            var s = new LabPokeState { LastPress = -10f };
            Assert.IsFalse(Feed(ref s, -0.02f, 0f));  // aparece ya adentro (vino de costado o de abajo)
            Assert.IsFalse(Feed(ref s, -0.03f, 0.1f));
            Assert.IsFalse(s.Down);
        }

        [Test]
        public void FueraDeLaHuella_NoDisparaYDesarma()
        {
            var s = new LabPokeState { LastPress = -10f };
            Feed(ref s, 0.02f, 0f);
            Assert.IsFalse(Feed(ref s, -0.02f, 0.1f, x: 0.2f));
            Assert.IsFalse(s.Armed);
        }

        [Test]
        public void HayQueSoltarYRespetarElTiempoEntreToques()
        {
            var s = new LabPokeState { LastPress = -10f };
            Feed(ref s, 0.02f, 0f);
            Assert.IsTrue(Feed(ref s, -0.015f, 0.05f));
            Feed(ref s, 0.002f, 0.08f);                  // sale (por encima de ReleaseDepth)
            Assert.IsFalse(s.Down);
            Assert.IsFalse(Feed(ref s, -0.015f, 0.1f));  // demasiado pronto
            Feed(ref s, 0.02f, 0.4f);
            Assert.IsTrue(Feed(ref s, -0.015f, 0.45f));  // pasado el Cooldown
        }

        [Test]
        public void AtravesarElMueble_NoCuentaComoToque()
        {
            var s = new LabPokeState { LastPress = -10f };
            Feed(ref s, 0.02f, 0f);
            Assert.IsFalse(Feed(ref s, -0.2f, 0.05f));
        }

        [Test]
        public void Push_SeRecortaAlHundimientoDeDisparo()
        {
            var s = new LabPokeState { LastPress = -10f };
            Feed(ref s, 0.02f, 0f);
            Feed(ref s, -0.03f, 0.05f);
            Assert.AreEqual(LabPokeMath.PressDepth, s.Push, 1e-6f);
        }

        [Test]
        public void StepValue_RecortaYDaLaVuelta()
        {
            Assert.AreEqual(3f, LabPokeMath.StepValue(2f, 1, 0f, 4f, 1f, false));
            Assert.AreEqual(4f, LabPokeMath.StepValue(4f, 1, 0f, 4f, 1f, false));
            Assert.AreEqual(0f, LabPokeMath.StepValue(0f, -1, 0f, 4f, 1f, false));
            Assert.AreEqual(0f, LabPokeMath.StepValue(4f, 1, 0f, 4f, 1f, true));
            Assert.AreEqual(4f, LabPokeMath.StepValue(0f, -1, 0f, 4f, 1f, true));
            Assert.AreEqual(0.5f, LabPokeMath.StepValue(0.45f, 1, 0.3f, 0.95f, 0.05f, false), 1e-5f);
            Assert.AreEqual(2f, LabPokeMath.StepValue(1f, 1, 0f, 4f, 0f, false)); // paso 0 = 1
        }
    }
}

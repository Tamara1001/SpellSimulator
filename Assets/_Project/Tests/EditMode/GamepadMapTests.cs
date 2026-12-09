using NUnit.Framework;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>Mando (tanda gamepad21): toque / mantener en un boton y paso de la barra con la cruceta.</summary>
    public class GamepadMapTests
    {
        private static void Run(ref TapHoldState s, bool down, float t, out bool tap, out bool holdStart, out bool holding) =>
            GamepadTapHold.Step(ref s, down, t, 0.6f, out tap, out holdStart, out holding);

        [Test]
        public void Toque_CuentaAlSoltarAntesDelUmbral()
        {
            var s = new TapHoldState();
            Run(ref s, true, 0f, out bool tap, out bool hs, out _);
            Assert.IsFalse(tap); Assert.IsFalse(hs);
            Run(ref s, true, 0.3f, out tap, out hs, out _);
            Assert.IsFalse(tap); Assert.IsFalse(hs);
            Run(ref s, false, 0.35f, out tap, out hs, out _);
            Assert.IsTrue(tap); Assert.IsFalse(hs);
        }

        [Test]
        public void Mantener_SaleUnaVezYNoDejaToque()
        {
            var s = new TapHoldState();
            Run(ref s, true, 0f, out _, out _, out _);
            Run(ref s, true, 0.61f, out bool tap, out bool hs, out bool holding);
            Assert.IsTrue(hs); Assert.IsTrue(holding); Assert.IsFalse(tap);
            Run(ref s, true, 1.5f, out tap, out hs, out holding);
            Assert.IsFalse(hs); Assert.IsTrue(holding);
            Run(ref s, false, 1.6f, out tap, out hs, out holding);
            Assert.IsFalse(tap); Assert.IsFalse(holding);
        }

        [Test]
        public void SinApretar_NoHaceNada()
        {
            var s = new TapHoldState();
            Run(ref s, false, 5f, out bool tap, out bool hs, out bool holding);
            Assert.IsFalse(tap || hs || holding);
        }

        [Test]
        public void Cruceta_PasaDeObjetoEnCirculo()
        {
            Assert.AreEqual(1, HotbarMath.Step(0, 1, 3));
            Assert.AreEqual(0, HotbarMath.Step(2, 1, 3));
            Assert.AreEqual(2, HotbarMath.Step(0, -1, 3));
            Assert.AreEqual(0, HotbarMath.Step(-1, 0, 3));
            Assert.AreEqual(-1, HotbarMath.Step(0, 1, 0));
        }

        [Test]
        public void Umbrales_TintaMasLargaQueZoom_ReinicioComoVr()
        {
            Assert.Greater(PlayerInputReader.PadInkCycleHoldSeconds, PlayerInputReader.PadZoomHoldSeconds);
            Assert.AreEqual(1.5f, PlayerInputReader.VrResetHoldSeconds);
        }
    }
}

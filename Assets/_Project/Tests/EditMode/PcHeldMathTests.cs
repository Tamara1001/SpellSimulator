using NUnit.Framework;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>[PC] Hojas y libretas en la mano; Tab mantenida = posicion de dibujo (matriz de agarre punto 5).</summary>
    public class PcHeldMathTests
    {
        [Test]
        public void HojasYLibretas_VanEnLaMano()
        {
            Assert.IsTrue(PcHeldMath.InHand(true, false), "hoja chica: en la mano");
            Assert.IsFalse(PcHeldMath.InHand(true, true), "lienzo de atril: a distancia");
            Assert.IsFalse(PcHeldMath.InHand(false, false), "una caja: se arrastra como siempre");
        }

        [Test]
        public void TabMantenida_EntraYAlSoltarSale()
        {
            Assert.AreEqual(PcHeldMath.FocusChange.Enter, PcHeldMath.Evaluate(true, false));
            Assert.AreEqual(PcHeldMath.FocusChange.None, PcHeldMath.Evaluate(true, true), "mientras se mantiene, queda");
            Assert.AreEqual(PcHeldMath.FocusChange.Exit, PcHeldMath.Evaluate(false, true));
            Assert.AreEqual(PcHeldMath.FocusChange.None, PcHeldMath.Evaluate(false, false));
        }
    }
}

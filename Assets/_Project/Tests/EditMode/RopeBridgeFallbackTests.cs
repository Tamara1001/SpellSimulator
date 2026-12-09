using NUnit.Framework;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>puente18: el puente colgante que se rompe solo queda fijo (se camina); el que corta una roca pesada, no.</summary>
    public class RopeBridgeFallbackTests
    {
        [Test]
        public void JuntaCortadaPorFuerza_SinGolpe_QuedaFijo()
        {
            Assert.IsTrue(RopeMath.BrokeOnItsOwn(true, false, 0f));
            Assert.IsFalse(RopeMath.BrokeOnItsOwn(true, true, 0f), "si una roca pesada corto una tabla, el resto puede romperse y caer de verdad");
        }

        [Test]
        public void TablaCaida_SinCorte_QuedaFijo_YElHamaqueoNoCuenta()
        {
            Assert.IsTrue(RopeMath.BrokeOnItsOwn(false, false, RopeMath.FallenDrop + 0.1f));
            Assert.IsFalse(RopeMath.BrokeOnItsOwn(false, false, 0.5f), "hamacarse con el viento baja medio metro como mucho");
            Assert.IsFalse(RopeMath.BrokeOnItsOwn(false, true, 3f), "cortado por una roca: cae");
        }
    }
}

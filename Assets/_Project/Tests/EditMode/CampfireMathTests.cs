using NUnit.Framework;
using SpellSimulator.Reactions;

namespace SpellSimulator.Tests
{
    /// <summary>Fogata: columna de aire caliente y calor (cuentas puras).</summary>
    public class CampfireMathTests
    {
        [Test]
        public void Lift_BeatsGravityLowAndFadesUp()
        {
            Assert.Greater(CampfireMath.Lift(0.2f, 0f, 0.8f, 0.2f), 9.81f);
            Assert.Greater(CampfireMath.Lift(0.5f, 0f, 0.8f, 0.2f), CampfireMath.Lift(2.5f, 0f, 0.8f, 0.2f));
            Assert.AreEqual(0f, CampfireMath.Lift(CampfireMath.ColumnHeight + 0.1f, 0f, 0.8f, 0.2f));
            Assert.AreEqual(0f, CampfireMath.Lift(0.5f, 1f, 0.8f, 0.2f), "fuera de la columna");
            Assert.AreEqual(0f, CampfireMath.Lift(0.5f, 0f, 0.8f, 5f), "lo pesado no sube");
        }

        [Test]
        public void Hover_IsInsideTheColumn_AndHeatOnlyNearTheFlames()
        {
            float hover = CampfireMath.HoverHeight(9.81f);
            Assert.Greater(hover, 1f);
            Assert.Less(hover, CampfireMath.ColumnHeight);
            Assert.Greater(CampfireMath.Heat(0.2f, 0f, 0.8f), 0.5f);
            Assert.AreEqual(0f, CampfireMath.Heat(hover, 0f, 0.8f), "lo que flota alto no se prende");
        }
    }
}

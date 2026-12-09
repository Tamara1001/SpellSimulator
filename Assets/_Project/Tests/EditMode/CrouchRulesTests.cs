using NUnit.Framework;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>terraza18: C alterna agacharse; bajo un techo no se para (y avisa) hasta tener lugar.</summary>
    public class CrouchRulesTests
    {
        [Test]
        public void C_UnToqueAgacha_OtroLevanta()
        {
            bool latched = CrouchRules.Toggle(false, true);
            Assert.IsTrue(latched, "un toque agacha");
            Assert.IsTrue(CrouchRules.Toggle(latched, false), "soltar no cambia nada (no es mantener)");
            Assert.IsFalse(CrouchRules.Toggle(latched, true), "otro toque levanta");
        }

        [Test]
        public void SinLugarArriba_SigueAgachado_YAvisa()
        {
            Assert.IsTrue(CrouchRules.StaysLow(true, false, false), "bajo la viga no se para");
            Assert.IsTrue(CrouchRules.StandBlocked(true, false, false), "y avisa");
            Assert.IsFalse(CrouchRules.StaysLow(true, false, true), "al salir de abajo se para solo");
            Assert.IsFalse(CrouchRules.StandBlocked(true, false, true));
        }

        [Test]
        public void PedirAgacharse_SiemprePuede_YNoAvisa()
        {
            Assert.IsTrue(CrouchRules.StaysLow(false, true, true));
            Assert.IsTrue(CrouchRules.StaysLow(false, true, false));
            Assert.IsFalse(CrouchRules.StandBlocked(true, true, false), "agachado a proposito no es «trabado»");
            Assert.IsFalse(CrouchRules.StaysLow(false, false, false), "de pie y sin pedir nada, queda de pie");
        }
    }
}

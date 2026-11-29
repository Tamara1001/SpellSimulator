using NUnit.Framework;
using SpellSimulator.Combat;

namespace SpellSimulator.Tests
{
    public class DuelRulesMathTests
    {
        [Test]
        public void FellOff_SoloPorDebajoDeLaProfundidad()
        {
            Assert.IsFalse(DuelRulesMath.FellOff(100f, 100f, 10f));
            Assert.IsFalse(DuelRulesMath.FellOff(90.5f, 100f, 10f));
            Assert.IsTrue(DuelRulesMath.FellOff(89f, 100f, 10f));
            Assert.IsTrue(DuelRulesMath.FellOff(2f, 100f, 10f));
        }

        [Test]
        public void HostLeft_SinDueloQuedaElMotivo()
        {
            Assert.AreEqual("motivo", DuelRulesMath.HostLeftMessage("motivo", false, false));
        }

        [Test]
        public void HostLeft_EnDueloGanaElCliente()
        {
            StringAssert.Contains("ganaste", DuelRulesMath.HostLeftMessage("motivo", true, false));
            StringAssert.DoesNotContain("ganaste", DuelRulesMath.HostLeftMessage("motivo", true, true));
        }
    }
}

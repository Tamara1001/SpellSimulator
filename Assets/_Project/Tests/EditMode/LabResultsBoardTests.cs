using NUnit.Framework;
using SpellSimulator.Compiler;
using SpellSimulator.Lab;

namespace SpellSimulator.Tests
{
    public class LabResultsBoardTests
    {
        [Test]
        public void LaLineaDiceElementoEstadoYAlcance()
        {
            Assert.AreEqual("fuego · lanzado · 6,5 m", LabResultsBoard.Describe(true, true, ElementType.Fire, 6.5f));
            Assert.AreEqual("luz · sin activar", LabResultsBoard.Describe(true, false, ElementType.Light, 3f));
            Assert.AreEqual("sin elemento · no válido", LabResultsBoard.Describe(false, false, ElementType.None, 0f));
        }

        [Test]
        public void LaEntradaCompletaTraeHoraPotenciaAlcanceDuracionFocoYGlifos()
        {
            var ir = new SpellIR
            {
                valid = true, active = true, element = ElementType.Water, sigilId = "water", strength = 0.5f, range = 0.25f, duration = 3.5f,
                focus = 0.4f, spread = 0.1f, quality = 0.9f, primaryManifestation = Manifestations.Directed,
                manifestations = new[] { new ManifestationStrength { Id = Manifestations.Column, Strength = 0.6f } }
            };
            string text = LabResultsBoard.DescribeSpell(ir, new System.DateTime(2026, 12, 10, 9, 3, 7));
            StringAssert.Contains("09:03:07", text);
            StringAssert.Contains("agua · lanzado · chorro", text);
            StringAssert.Contains("Potencia 50 %", text);
            StringAssert.Contains("Alcance 25 %", text);
            StringAssert.Contains("Duración 3,5 s", text);
            StringAssert.Contains("Foco 40 %", text);
            StringAssert.Contains("Glifos: water, columna", text);
            StringAssert.Contains("no válido", LabResultsBoard.DescribeSpell(SpellIR.Invalid("Sin sigilo", null), System.DateTime.Now));
        }
    }
}

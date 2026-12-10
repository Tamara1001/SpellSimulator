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
    }
}

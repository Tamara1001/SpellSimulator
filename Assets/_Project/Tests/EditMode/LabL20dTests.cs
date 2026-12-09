using NUnit.Framework;
using SpellSimulator.Lab;

namespace SpellSimulator.Tests
{
    /// <summary>Laboratorio 20 (L20d): «Probar» un glifo del grimorio en el sello del banco.</summary>
    public class LabL20dTests
    {
        private static readonly string[] Sigils = { "fuego", "agua" };
        private static readonly string[] Signs = { "flecha", "onda" };

        [Test]
        public void Probar_SigiloSignoYDesconocido()
        {
            Assert.IsTrue(LabLecternMath.Trial("agua", Sigils, Signs, 0, out var v, out int i, out int n));
            Assert.AreEqual(LabSealVarId.Sigil, v);
            Assert.AreEqual(1, i);
            Assert.AreEqual(-1, n, "un sigilo no toca los signos");

            Assert.IsTrue(LabLecternMath.Trial("onda", Sigils, Signs, 0, out v, out i, out n));
            Assert.AreEqual(LabSealVarId.SignType, v);
            Assert.AreEqual(1, i);
            Assert.AreEqual(LabLecternMath.TrialSignCount, n, "sin signos, se ponen para que se vea");

            Assert.IsTrue(LabLecternMath.Trial("flecha", Sigils, Signs, 2, out _, out _, out n));
            Assert.AreEqual(-1, n, "con signos, se deja la cantidad");

            Assert.IsFalse(LabLecternMath.Trial("circulo_magico", Sigils, Signs, 0, out _, out _, out _));
            Assert.IsFalse(LabLecternMath.Trial(null, Sigils, Signs, 0, out _, out _, out _));
        }
    }
}

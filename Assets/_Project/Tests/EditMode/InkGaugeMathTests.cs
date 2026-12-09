using NUnit.Framework;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>Tubito de tinta de las plumas (tanda plumas19): baja con la tinta, nunca desaparece del todo mientras queda.</summary>
    public class InkGaugeMathTests
    {
        [Test]
        public void Lleno_Es_TodoElTubito() => Assert.AreEqual(1f, InkGaugeMath.Level(1f), 1e-6f);

        [Test]
        public void Vacio_CasiNada_PeroNoCero()
        {
            Assert.AreEqual(InkGaugeMath.Empty, InkGaugeMath.Level(0f), 1e-6f);
            Assert.Greater(InkGaugeMath.Level(0f), 0f, "escala nula: matriz degenerada");
            Assert.AreEqual(InkGaugeMath.Empty, InkGaugeMath.Level(-0.3f), 1e-6f);
            Assert.AreEqual(InkGaugeMath.Empty, InkGaugeMath.Level(float.NaN), 1e-6f);
        }

        [Test]
        public void ConPocaTinta_SeVeUnFondito() => Assert.GreaterOrEqual(InkGaugeMath.Level(0.001f), InkGaugeMath.MinVisible);

        [Test]
        public void Baja_Monotono_ConLaTinta()
        {
            float last = InkGaugeMath.Level(0f);
            for (int i = 1; i <= 20; i++)
            {
                float l = InkGaugeMath.Level(i / 20f);
                Assert.Greater(l, last, $"a {i * 5} %");
                last = l;
            }
            Assert.AreEqual(1f, InkGaugeMath.Level(1.7f), 1e-6f, "más de lleno = lleno");
        }

        [Test]
        public void Mitad_SeVeCercaDeLaMitad() => Assert.AreEqual(0.5f, InkGaugeMath.Level(0.5f), 0.05f);
    }
}

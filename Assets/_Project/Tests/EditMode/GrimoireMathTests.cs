using NUnit.Framework;
using SpellSimulator.Learning;

namespace SpellSimulator.Tests
{
    public class GrimoireMathTests
    {
        [Test]
        public void LejosSueltoYConTiempo_Vuelve()
            => Assert.IsTrue(GrimoireMath.ShouldReturn(13f, false, false, 2.5f));

        [Test]
        public void Cerca_NoVuelve()
            => Assert.IsFalse(GrimoireMath.ShouldReturn(Grimoire.ReturnDistance - 1f, false, false, 10f));

        [Test]
        public void SostenidoOAbiertoEnMano_NoVuelve()
        {
            Assert.IsFalse(GrimoireMath.ShouldReturn(30f, true, false, 10f));
            Assert.IsFalse(GrimoireMath.ShouldReturn(30f, false, true, 10f));
        }

        [Test]
        public void PocoTiempo_NoVuelve()
            => Assert.IsFalse(GrimoireMath.ShouldReturn(30f, false, false, 1f));

        [TestCase(-0.10f, 0f)]
        [TestCase(-0.08f, 0f)]
        [TestCase(0f, 0.5f)]
        [TestCase(0.08f, 1f)]
        [TestCase(0.10f, 1f)]
        public void BarraDelAvatar_RecorreUnaVuelta(float localX, float expected)
            => Assert.That(GrimoireMath.AvatarTurn(localX, 0.16f), Is.EqualTo(expected).Within(0.0001f));
    }
}

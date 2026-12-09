using NUnit.Framework;
using SpellSimulator.Learning;

namespace SpellSimulator.Tests
{
    /// <summary>espejo20: el vestidor del espejo se cierra al alejarse.</summary>
    public class MirrorWardrobeMathTests
    {
        [Test]
        public void AbiertoDeCerca_CierraRecienPasadoElMinimo()
        {
            Assert.IsFalse(MirrorWardrobeMath.WalkedAway(1.2f, 1f), "moverse un poco frente al espejo no lo cierra");
            Assert.IsFalse(MirrorWardrobeMath.WalkedAway(2.9f, 1f));
            Assert.IsTrue(MirrorWardrobeMath.WalkedAway(3.1f, 1f));
        }

        [Test]
        public void AbiertoDeLejos_CuentaDesdeDondeSeAbrio()
        {
            // En VR se abre apuntando desde hasta 8 m.
            Assert.IsFalse(MirrorWardrobeMath.WalkedAway(6f, 6f), "quedarse donde se abrió no lo cierra");
            Assert.IsFalse(MirrorWardrobeMath.WalkedAway(7.4f, 6f));
            Assert.IsTrue(MirrorWardrobeMath.WalkedAway(7.6f, 6f));
        }

        [Test]
        public void Acercarse_NoLoCierra()
        {
            Assert.IsFalse(MirrorWardrobeMath.WalkedAway(0.5f, 6f));
        }
    }
}

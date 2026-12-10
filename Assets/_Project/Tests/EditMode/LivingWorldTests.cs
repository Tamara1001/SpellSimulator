using NUnit.Framework;
using SpellSimulator.Reactions;

namespace SpellSimulator.Tests
{
    /// <summary>optim27a: qué corta «Mundo vivo» en Calmo (el smoke lo prueba con el mundo de verdad).</summary>
    public class LivingWorldTests
    {
        [Test]
        public void Vivo_TodoComoSiempre()
        {
            Assert.IsTrue(LivingWorldMath.FireSpreadsBetweenObjects(true));
            Assert.IsTrue(LivingWorldMath.FireSpreadsThroughGrass(true));
            Assert.IsTrue(LivingWorldMath.FoliageRecovers(true));
            Assert.IsTrue(LivingWorldMath.Regrows(true, true));
        }

        [Test]
        public void Calmo_SinContagioNiRebrote()
        {
            Assert.IsFalse(LivingWorldMath.FireSpreadsBetweenObjects(false));
            Assert.IsFalse(LivingWorldMath.FireSpreadsThroughGrass(false));
            Assert.IsFalse(LivingWorldMath.FoliageRecovers(false));
            Assert.IsFalse(LivingWorldMath.Regrows(true, false));
        }

        [Test]
        public void SinLaPreferencia_NoSeRehaceAunqueElMundoEsteVivo()
        {
            Assert.IsFalse(LivingWorldMath.Regrows(false, true));
        }
    }
}

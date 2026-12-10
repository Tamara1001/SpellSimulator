using NUnit.Framework;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>optim27a (F1): cuándo un cuerpo lejano y dormido se congela y cuándo vuelve.</summary>
    public class FarFreezeMathTests
    {
        private static FarFreezeMath.Body At(float meters) => new FarFreezeMath.Body { NearestSqr = meters * meters, Sleeping = true };

        [Test]
        public void LejosYDormido_SeCongela()
        {
            Assert.IsTrue(FarFreezeMath.ShouldFreeze(At(41f)));
            Assert.IsFalse(FarFreezeMath.ShouldFreeze(At(39f)));
        }

        [Test]
        public void Despierto_NoSeCongela()
        {
            var b = At(80f);
            b.Sleeping = false;
            Assert.IsFalse(FarFreezeMath.ShouldFreeze(b));
        }

        [Test]
        public void SinNadieAQuienMedir_NoSeCongelaYSeSuelta()
        {
            var b = new FarFreezeMath.Body { NearestSqr = -1f, Sleeping = true };
            Assert.IsFalse(FarFreezeMath.ShouldFreeze(b));
            Assert.IsTrue(FarFreezeMath.ShouldThaw(b));
        }

        [TestCase("held")]
        [TestCase("reacting")]
        [TestCase("spell")]
        [TestCase("net")]
        [TestCase("excluded")]
        public void LoProtegido_NoSeCongelaYSiEstabaSeSuelta(string why)
        {
            var b = At(80f);
            switch (why)
            {
                case "held": b.Held = true; break;
                case "reacting": b.Reacting = true; break;
                case "spell": b.InSpell = true; break;
                case "net": b.NetDriven = true; break;
                case "excluded": b.Excluded = true; break;
            }
            Assert.IsFalse(FarFreezeMath.ShouldFreeze(b), why);
            Assert.IsTrue(FarFreezeMath.ShouldThaw(b), why);
        }

        [Test]
        public void CinematicoDeOtro_NoEsNuestro()
        {
            var b = At(80f);
            b.KinematicByOthers = true;
            Assert.IsFalse(FarFreezeMath.ShouldFreeze(b));
        }

        [Test]
        public void Histeresis_EntreLos35YLos40NoCambiaNada()
        {
            var b = At(37f);
            Assert.IsFalse(FarFreezeMath.ShouldFreeze(b));
            Assert.IsFalse(FarFreezeMath.ShouldThaw(b));
            Assert.IsTrue(FarFreezeMath.ShouldThaw(At(34f)));
        }

        [Test]
        public void Congelado_NoHaceFaltaQueSigaDormido()
        {
            // Un cinemático no duerme como un dinámico: estar congelado no depende de eso.
            var b = At(80f);
            b.Sleeping = false;
            Assert.IsFalse(FarFreezeMath.ShouldThaw(b));
        }

        [Test]
        public void AlcanceDelHechizo_ConMargen()
        {
            Assert.IsTrue(FarFreezeMath.InReach(10f + FarFreezeMath.SpellMargin - 0.1f, 0f, 0f, 10f));
            Assert.IsFalse(FarFreezeMath.InReach(10f + FarFreezeMath.SpellMargin + 0.1f, 0f, 0f, 10f));
        }
    }
}

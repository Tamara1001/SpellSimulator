using NUnit.Framework;
using SpellSimulator.Rendering;

namespace SpellSimulator.Tests
{
    public class FrameBudgetMathTests
    {
        [Test]
        public void Take_ConcedeHastaElTopeYSeReiniciaEnCuadroNuevo()
        {
            var q = default(FrameQuota);
            Assert.AreEqual(30, FrameBudgetMath.Take(ref q, 10, 30, 48));
            Assert.AreEqual(18, FrameBudgetMath.Take(ref q, 10, 30, 48), "lo que queda del cuadro");
            Assert.AreEqual(0, FrameBudgetMath.Take(ref q, 10, 5, 48), "cuota agotada");
            Assert.AreEqual(5, FrameBudgetMath.Take(ref q, 11, 5, 48), "cuadro nuevo: cuota llena");
            Assert.AreEqual(0, FrameBudgetMath.Take(ref q, 11, 0, 48));
            Assert.AreEqual(0, FrameBudgetMath.Take(ref q, 11, -3, 48));
        }

        [Test]
        public void Limit_ElVisorTieneLaMitadOMenos()
        {
            for (var k = BudgetKind.Puffs; k < BudgetKind.Count; k++)
            {
                int pc = FrameBudgetMath.Limit(k, false), vr = FrameBudgetMath.Limit(k, true);
                Assert.Greater(vr, 0, k.ToString());
                Assert.LessOrEqual(vr * 2, pc, k.ToString());
            }
        }

        [Test]
        public void NextAliveFactor_BajaArribaDelTopeYConvergeSinOscilar()
        {
            const int max = 2000;
            float k = 1f;
            int demand = 5000; // partículas que habría sin recorte
            for (int i = 0; i < 20; i++)
            {
                int alive = (int)(demand * k);
                k = FrameBudgetMath.NextAliveFactor(alive, max, k);
            }
            int final = (int)(demand * k);
            Assert.LessOrEqual(final, max, "queda dentro del tope");
            Assert.Greater(final, max * FrameBudgetMath.RestoreBelow, "no recorta de más (sin oscilar a la baja)");
        }

        [Test]
        public void NextAliveFactor_HisteresisYRecuperacion()
        {
            const int max = 1000;
            Assert.AreEqual(0.5f, FrameBudgetMath.NextAliveFactor(900, max, 0.5f), 1e-5f, "entre 80 % y el tope: quieto");
            Assert.AreEqual(0.6f, FrameBudgetMath.NextAliveFactor(100, max, 0.5f), 1e-5f, "debajo del 80 %: sube de a un paso");
            Assert.AreEqual(1f, FrameBudgetMath.NextAliveFactor(0, max, 0.95f), 1e-5f, "no pasa de 1");
            Assert.AreEqual(FrameBudgetMath.MinFactor, FrameBudgetMath.NextAliveFactor(1000000, max, 1f), 1e-5f, "piso");
            Assert.AreEqual(1f, FrameBudgetMath.NextAliveFactor(99999, 0, 0.3f), 1e-5f, "sin tope: sin recorte");
        }

        [Test]
        public void ShouldApply_EvitaReescriturasChicas()
        {
            Assert.IsFalse(FrameBudgetMath.ShouldApply(0.5f, 0.52f));
            Assert.IsTrue(FrameBudgetMath.ShouldApply(0.5f, 0.56f));
            Assert.IsTrue(FrameBudgetMath.ShouldApply(0.97f, 1f), "volver a 1 siempre");
            Assert.IsFalse(FrameBudgetMath.ShouldApply(1f, 1f));
        }

        [Test]
        public void ScaledMax_NuncaPasaDelOriginalNiBajaDeUno()
        {
            Assert.AreEqual(160, FrameBudgetMath.ScaledMax(160, 1f));
            Assert.AreEqual(80, FrameBudgetMath.ScaledMax(160, 0.5f));
            Assert.AreEqual(1, FrameBudgetMath.ScaledMax(3, 0.01f));
            Assert.AreEqual(160, FrameBudgetMath.ScaledMax(160, 3f));
            Assert.AreEqual(1, FrameBudgetMath.ScaledMax(1, 0.2f));
            Assert.AreEqual(0, FrameBudgetMath.ScaledMax(0, 0.2f));
        }

        [Test]
        public void MaxActiveSpells_PorPlataforma()
        {
            Assert.AreEqual(6, FrameBudgetMath.MaxActiveSpells(6, false));
            Assert.AreEqual(FrameBudgetMath.VrMaxActiveSpells, FrameBudgetMath.MaxActiveSpells(6, true));
            Assert.AreEqual(2, FrameBudgetMath.MaxActiveSpells(2, true), "si se configuró menos, se respeta");
            Assert.AreEqual(1, FrameBudgetMath.MaxActiveSpells(0, false));
        }
    }
}

using NUnit.Framework;
using SpellSimulator.Reactions;

namespace SpellSimulator.Tests
{
    /// <summary>follaje18: despues de quemarse, primero el arbol vuelve a su color y bastante despues vuelven las hojas.</summary>
    public class Follaje18Tests
    {
        private const float Tick = 1f / 15f;   // MagicWorld avanza el follaje a 15 Hz

        [Test]
        public void ElCarbonNoSeVaMientrasArdeNiAntesDelRetardo()
        {
            Assert.AreEqual(1f, FoliageReactionMath.CharFade(1f, 999f, true, Tick), "mientras arde no aclara");
            Assert.AreEqual(1f, FoliageReactionMath.CharFade(1f, FoliageReactionMath.CharFadeDelay - 0.1f, false, Tick), "recien apagado no aclara");
            Assert.AreEqual(0f, FoliageReactionMath.CharFade(0f, 999f, false, Tick), "sano queda sano");
            Assert.Less(FoliageReactionMath.CharFade(1f, FoliageReactionMath.CharFadeDelay, false, Tick), 1f);
        }

        [Test]
        public void LosTiemposSonLosPedidos()
        {
            // Tamara: el color en 60–90 s y las hojas en 3–5 min.
            Assert.That(FoliageReactionMath.CharFadeSeconds, Is.InRange(60f, 90f));
            float leavesBack = FoliageReactionMath.CharFadeDelay + FoliageReactionMath.CharFadeSeconds * (1f - FoliageReactionMath.CharClearAt)
                + FoliageReactionMath.RegrowDelay + FoliageReactionMath.RegrowSeconds;
            Assert.That(leavesBack, Is.InRange(180f, 300f));
        }

        [Test]
        public void ArbolQuemadoEntero_PrimeroElColorDespuesLasHojas()
        {
            // Mismo orden que FoliageBurn.Step con el fuego recien apagado: carbon 1 y copa pelada.
            float burn = 1f, thin = 1f, sinceFire = 0f, sinceDamage = 0f, t = 0f;
            float clean = -1f, firstLeaves = -1f, fullCrown = -1f;
            while (t < 600f && fullCrown < 0f)
            {
                sinceFire += Tick;
                burn = FoliageReactionMath.CharFade(burn, sinceFire, false, Tick);
                if (FoliageReactionMath.LeavesWait(burn)) sinceDamage = 0f; else sinceDamage += Tick;
                thin = FoliageReactionMath.Regrow(thin, sinceDamage, false, Tick);
                t += Tick;
                if (clean < 0f && burn <= 0f) clean = t;
                if (firstLeaves < 0f && !FoliageReactionMath.Hidden(thin)) firstLeaves = t;
                if (thin <= 0f) fullCrown = t;
            }
            Assert.That(clean, Is.EqualTo(FoliageReactionMath.CharFadeDelay + FoliageReactionMath.CharFadeSeconds).Within(0.5f), "tronco limpio");
            Assert.Greater(firstLeaves, clean, "las hojas vuelven con el tronco ya limpio");
            Assert.Greater(firstLeaves - clean, 20f, "y bastante despues");
            Assert.That(fullCrown, Is.InRange(180f, 300f), "copa entera a los 3–5 min");
        }

        [Test]
        public void CopaRaleadaPorElViento_SinCarbon_NoEsperaAlTronco()
        {
            Assert.IsFalse(FoliageReactionMath.LeavesWait(0f));
            Assert.IsTrue(FoliageReactionMath.LeavesWait(0.5f));
            float thin = FoliageReactionMath.WindMaxThin;
            Assert.Less(FoliageReactionMath.Regrow(thin, FoliageReactionMath.RegrowDelay, false, Tick), thin, "pasado el retardo crece");
        }
    }
}

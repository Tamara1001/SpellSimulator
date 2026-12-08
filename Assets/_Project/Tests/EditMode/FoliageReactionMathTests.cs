using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Reactions;

namespace SpellSimulator.Tests
{
    /// <summary>follaje-reacciona: las copas se ralean con el viento y el fuego, gotean mojadas y vuelven a crecer.</summary>
    public class FoliageReactionMathTests
    {
        private const float Tick = 1f / MagicWorld.TickRate;

        [Test]
        public void ElVientoRaleaLaCopaPeroNoLaPela()
        {
            float thin = 0f;
            for (int i = 0; i < 15; i++) thin = FoliageReactionMath.WindThin(thin, 1f, Tick); // un segundo de viento fuerte
            Assert.That(thin, Is.EqualTo(FoliageReactionMath.WindStripPerSecond).Within(0.001f));
            for (int i = 0; i < 15 * 60; i++) thin = FoliageReactionMath.WindThin(thin, 1f, Tick);
            Assert.AreEqual(FoliageReactionMath.WindMaxThin, thin, 1e-5f);
            Assert.IsFalse(FoliageReactionMath.Hidden(thin), "con viento solo siempre quedan hojas");
            Assert.AreEqual(0f, FoliageReactionMath.WindThin(0f, 0f, Tick), "sin viento no se ralea");
            Assert.AreEqual(FoliageReactionMath.WindThin(0f, 1f, Tick), FoliageReactionMath.WindThin(0f, 5f, Tick), "la intensidad se acota a 1");
        }

        [Test]
        public void ElFuegoPelaLaCopaAntesDeTerminarDeArder()
        {
            float thin = 0f, last = 0f;
            float bareAt = -1f;
            for (int i = 1; i <= 100; i++)
            {
                float p = i / 100f;
                thin = FoliageReactionMath.BurnThin(thin, last, p);
                last = p;
                if (bareAt < 0f && FoliageReactionMath.Hidden(thin)) bareAt = p;
            }
            Assert.AreEqual(1f, thin, 1e-5f);
            Assert.That(bareAt, Is.GreaterThan(0.7f).And.LessThan(1f));
            Assert.AreEqual(0.3f, FoliageReactionMath.BurnThin(0.3f, 1f, 1f), 1e-6f, "un arbol ya quemado no vuelve a pelar lo que rebroto");
            Assert.AreEqual(0.3f, FoliageReactionMath.BurnThin(0.3f, 0.8f, 0f), 1e-6f, "el reinicio (quemado que baja) no suma");
        }

        [Test]
        public void ElRebroteEsperaYTardaLoQueDice()
        {
            Assert.AreEqual(1f, FoliageReactionMath.Regrow(1f, FoliageReactionMath.RegrowDelay - 0.1f, false, Tick), "antes del retardo no crece");
            Assert.AreEqual(1f, FoliageReactionMath.Regrow(1f, 999f, true, Tick), "mientras arde no crece");
            float thin = 1f, since = FoliageReactionMath.RegrowDelay;
            int ticks = 0;
            while (thin > 0f && ticks < 100000) { thin = FoliageReactionMath.Regrow(thin, since, false, Tick); since += Tick; ticks++; }
            Assert.That(ticks * Tick, Is.EqualTo(FoliageReactionMath.RegrowSeconds).Within(0.2f));
            Assert.AreEqual(0f, thin);
        }

        [Test]
        public void LaErosionVaDeLaDelArtistaALaPelada()
        {
            Assert.AreEqual(0.6f, FoliageReactionMath.Erode(0.6f, 0f), 1e-6f);
            Assert.AreEqual(FoliageReactionMath.FullErode, FoliageReactionMath.Erode(0.6f, 1f), 1e-6f);
            Assert.That(FoliageReactionMath.Erode(0.6f, 0.5f), Is.GreaterThan(0.6f).And.LessThan(FoliageReactionMath.FullErode));
        }

        [Test]
        public void LasHojitasSumanLoPeladoSinPerderFracciones()
        {
            float carry = 0f;
            int total = 0;
            for (int i = 0; i < 1000; i++) total += FoliageReactionMath.LeavesFor(0.001f, ref carry);
            Assert.That(total, Is.InRange(Mathf.FloorToInt(FoliageReactionMath.LeavesPerThin) - 1, Mathf.CeilToInt(FoliageReactionMath.LeavesPerThin)));
            Assert.AreEqual(0, FoliageReactionMath.LeavesFor(0f, ref carry));
        }

        [Test]
        public void GoteaSoloMojadaYConHojas()
        {
            float carry = 0f;
            int drops = 0;
            for (int i = 0; i < 15; i++) drops += FoliageReactionMath.DripsFor(1f, 0f, Tick, ref carry);
            Assert.That(drops, Is.InRange(Mathf.FloorToInt(FoliageReactionMath.DripsPerSecond) - 1, Mathf.CeilToInt(FoliageReactionMath.DripsPerSecond)));
            carry = 0f;
            Assert.AreEqual(0, FoliageReactionMath.DripsFor(0.05f, 0f, 1f, ref carry), "seca no gotea");
            Assert.AreEqual(0, FoliageReactionMath.DripsFor(1f, 1f, 1f, ref carry), "pelada no gotea");
            Color wet = FoliageReactionMath.Wet(Color.white, 0.35f, 1f);
            Assert.That(wet.g, Is.LessThan(1f).And.GreaterThan(0.75f));
            Assert.AreEqual(1f, wet.a);
        }
    }
}

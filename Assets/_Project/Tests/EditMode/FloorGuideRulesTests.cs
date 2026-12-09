using NUnit.Framework;
using SpellSimulator.World.Map;
using UnityEngine;

namespace SpellSimulator.Tests.EditMode
{
    public class FloorGuideRulesTests
    {
        [Test]
        public void LaQueSigue_EsLaPrimeraSinHacer()
        {
            Assert.AreEqual(0, FloorGuideRules.Next(new bool[7]));
            Assert.AreEqual(2, FloorGuideRules.Next(new[] { true, true, false, true, false, false, false }));
            Assert.AreEqual(3, FloorGuideRules.Next(new[] { true, true, true }), "todas hechas");
            Assert.IsTrue(FloorGuideRules.GuideLit(2, new[] { true, true, false, false }));
            Assert.IsFalse(FloorGuideRules.GuideLit(3, new[] { true, true, false, false }), "las que faltan quedan en sombra");
        }

        [Test]
        public void Faroles_DeLasHechas_QuedanPrendidos()
        {
            // pisos24 (Tamara): el farol de la mesa (tinta) se apagaba al cumplirla.
            var done = new[] { true, false, false };
            Assert.IsTrue(FloorGuideRules.GuideLit(0, done), "la mesa hecha sigue prendida");
            Assert.IsTrue(FloorGuideRules.GuideLit(1, done), "la que sigue");
            Assert.IsFalse(FloorGuideRules.GuideLit(2, done));
            Assert.IsTrue(FloorGuideRules.GuideLit(2, new[] { true, false, true }), "una salteada pero hecha tambien");
            Assert.IsFalse(FloorGuideRules.GuideLit(3, done), "fuera de rango");
            Assert.IsFalse(FloorGuideRules.GuideLit(0, null));
        }

        [Test]
        public void Salteo_AvisaLaQueFalta()
        {
            var done = new[] { true, false, false, false };
            Assert.AreEqual(1, FloorGuideRules.Skipped(3, done), "llego a la 4 sin hacer la 2");
            Assert.AreEqual(-1, FloorGuideRules.Skipped(1, done), "en la que sigue no hay aviso");
            Assert.AreEqual(-1, FloorGuideRules.Skipped(0, done));
            Assert.AreEqual(-1, FloorGuideRules.Skipped(-1, done), "lejos de las estaciones");
            Assert.AreEqual(-1, FloorGuideRules.Skipped(2, new[] { true, true, false, false }));
        }

        [Test]
        public void Cuerdas_CaenAlTerminarLaAnterior()
        {
            var done = new[] { true, false, true };
            Assert.IsTrue(FloorGuideRules.RopeOpen(0, done));
            Assert.IsFalse(FloorGuideRules.RopeOpen(1, done));
            Assert.IsTrue(FloorGuideRules.RopeOpen(2, done), "saltear no la pone de nuevo: cae cuando esa estacion esta hecha");
            Assert.IsFalse(FloorGuideRules.RopeOpen(5, done));
        }

        [Test]
        public void Latido_YCercania()
        {
            for (float t = 0f; t < 2f; t += 0.05f)
            {
                float p = FloorGuideRules.Pulse(t);
                Assert.GreaterOrEqual(p, FloorGuideRules.PulseMin - 1e-4f);
                Assert.LessOrEqual(p, 1f + 1e-4f);
            }
            var stands = new[] { new Vector2(0f, 0f), new Vector2(3f, 0f) };
            Assert.AreEqual(1, FloorGuideRules.Nearest(new Vector2(2.5f, 0.2f), stands));
            Assert.AreEqual(-1, FloorGuideRules.Nearest(new Vector2(1.5f, 0f), stands), "a 1,5 m de las dos: ninguna");
        }
    }
}

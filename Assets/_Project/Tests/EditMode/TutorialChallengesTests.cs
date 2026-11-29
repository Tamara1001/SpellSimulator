using System.Collections.Generic;
using NUnit.Framework;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests
{
    public class TutorialChallengesTests
    {
        [Test]
        public void Ids_SonUnicos_YTienenSitioCartelYSigilo()
        {
            var ids = new HashSet<string>();
            foreach (var c in TutorialChallenges.All)
            {
                Assert.IsTrue(ids.Add(c.Id), $"id repetido: {c.Id}");
                Assert.IsFalse(string.IsNullOrEmpty(c.Site), c.Id);
                Assert.IsFalse(string.IsNullOrEmpty(c.Sign), c.Id);
                Assert.IsFalse(string.IsNullOrEmpty(c.Sigil), c.Id);
                Assert.Greater(c.Wait, 0f, c.Id);
            }
        }

        [Test]
        public void LienzoFijo_TieneNombre_YPapelNo()
        {
            foreach (var c in TutorialChallenges.All)
                Assert.AreEqual(c.Canvas == ChallengeCanvas.Fixed, !string.IsNullOrEmpty(c.FixedCanvas), c.Id);
        }

        [Test]
        public void ObjetivosConBlancos_TienenBlancos()
        {
            foreach (var c in TutorialChallenges.All)
            {
                bool needs = c.Goal == ChallengeGoal.TargetsMoved || c.Goal == ChallengeGoal.TargetsInWater || c.Goal == ChallengeGoal.TargetsBurning
                    || c.Goal == ChallengeGoal.TargetsLifted || c.Goal == ChallengeGoal.TargetThroughRing;
                if (needs) Assert.Greater(c.Targets.Length, 0, c.Id);
                if (c.SignId != null) Assert.Greater(c.SignCount, 0, c.Id);
            }
        }

        [Test]
        public void CadaCartelDeLosCampos_TieneAlMenosUnEjercicio()
        {
            var signs = new HashSet<string>();
            foreach (var c in TutorialChallenges.All) signs.Add(c.Sign);
            foreach (string s in new[] { "Sign_EarthShop_1", "Sign_EarthShop_2", "Sign_EarthShop_3", "Sign_EarthShop_4", "Sign_WaterLab_2", "Sign_WaterLab_3",
                         "Sign_FireField_1", "Sign_FireField_2", "Sign_WindField_1", "Sign_WindField_2", "Sign_WindField_3" })
                Assert.IsTrue(signs.Contains(s), $"el cartel {s} no tiene ejercicio");
        }

        [Test]
        public void Variantes_EmpiezanPorLaIdeal_YSonDistintas()
        {
            var full = TutorialChallenges.Variants();
            var quick = TutorialChallenges.Variants(true);
            Assert.AreEqual("ideal", full[0].Label);
            Assert.AreEqual("ideal", quick[0].Label);
            Assert.Greater(full.Count, quick.Count);
            var labels = new HashSet<string>();
            foreach (var v in full) Assert.IsTrue(labels.Add(v.Label), v.Label);
            Assert.AreEqual(0f, full[0].Tremor);
            Assert.AreEqual(1f, full[0].SigilScale);
            Assert.IsFalse(full[0].Informative, "la ideal siempre cuenta");
        }

        [Test]
        public void Sencillo_PideLaIdealYElUmbral()
        {
            Assert.IsTrue(TutorialChallenges.Easy(9, 11, true));
            Assert.IsFalse(TutorialChallenges.Easy(8, 11, true));
            Assert.IsFalse(TutorialChallenges.Easy(11, 11, false));
            Assert.IsFalse(TutorialChallenges.Easy(0, 0, true));
        }
    }
}

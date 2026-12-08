using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Output;
using SpellSimulator.World;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests
{
    /// <summary>Tutoriales del cristal y de las runas (pedidos de Tamara, 2026-12-07): datos del catalogo y reglas puras.</summary>
    public class RuneAndPrismLessonTests
    {
        private static TutorialChallenge Find(string id)
        {
            foreach (var c in TutorialChallenges.All) if (c.Id == id) return c;
            return null;
        }

        [Test]
        public void Cristal_FueraDelAtrilDeLaLuz_HastaQueMidaBien()
        {
            // Tanda 3 de PC2: archive.crystal midio 0/10 (el sello sintetico compila como tierra). Salida aprobada por Tamara: deja de ser
            // ofrecido y el atril de la luz vuelve a una sola pagina. Los datos quedan listos para cuando el reconocimiento lo lea bien.
            var crystal = Find("archive.crystal");
            Assert.IsNotNull(crystal);
            Assert.IsFalse(crystal.Offered);
            Assert.IsNull(TutorialChallenges.StationOf(crystal), "no ofrecido: sin estacion");
            Assert.AreEqual(1, TutorialChallenges.StationPages("archive.light").Count);
            Assert.AreEqual("crystal_shard", crystal.Recipe);
            Assert.AreEqual(ChallengeGoal.CrystalBody, crystal.Goal, "la esquirla no es un ExpiringBody");
            Assert.IsTrue(crystal.PrismFlash);
        }

        [Test]
        public void Prisma_DestellaConCristalCerca_NoConOtraCosa()
        {
            Assert.AreEqual(SpellOutputController.CrystalSigil, PrismFlashRules.CrystalSigil);
            Assert.IsTrue(PrismFlashRules.Catches(true, "crystal"));
            Assert.IsFalse(PrismFlashRules.Catches(true, "light"));
            Assert.IsFalse(PrismFlashRules.Catches(false, "crystal"));

            // Geometria del rincon: el lienzo apunta a la lampara y el prisma queda a ~19 grados de esa salida.
            var crystal = Find("archive.crystal");
            Vector3 aim = crystal.Aim.normalized, toPrism = crystal.AimPoint - crystal.CanvasAt;
            Assert.IsTrue(PrismFlashRules.Hits(crystal.CanvasAt, aim, crystal.AimPoint), $"prisma a {Vector3.Angle(aim, toPrism):0} grados");
            Assert.IsFalse(PrismFlashRules.Hits(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, -2f)), "por detras");
            Assert.IsFalse(PrismFlashRules.Hits(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 9f)), "muy lejos");
            for (float t = 0f; t < 1f; t += 0.05f) Assert.That(PrismFlashRules.Scale(t), Is.InRange(1f, 1f + PrismFlashRules.PulseAmount + 1e-5f));
        }

        [Test]
        public void Runas_AtrilFrenteALaTienda_ConMesita()
        {
            var rune = Find("rune.paper");
            Assert.IsNotNull(rune);
            Assert.IsTrue(rune.Offered && rune.RuneLesson && rune.Guided);
            Assert.AreEqual(TutorialChallenges.RuneShopSite, rune.Site);
            Assert.AreEqual(ChallengeCanvas.PaperFlat, rune.Canvas);
            Assert.AreEqual("rune.paper", TutorialChallenges.StationOf(rune), "estacion propia");
            // La demo de runas ocupa x -1,7..1,7 frente a la tienda: el lienzo y la mesita (a su izquierda) quedan afuera.
            Assert.Less(rune.CanvasAt.x, -1.7f - 0.3f);
        }

        [Test]
        public void Runas_CuentaSoloCerca()
        {
            Assert.IsTrue(RuneLessonRules.Counts(new Vector3(3f, 0f, 4f), Vector3.zero));
            Assert.IsFalse(RuneLessonRules.Counts(new Vector3(9f, 0f, 0f), Vector3.zero));
            Assert.AreNotEqual(RuneLessonLamp.ProgressKey, LampProgress.Key("TutLamp_archive_light"));
        }
    }
}

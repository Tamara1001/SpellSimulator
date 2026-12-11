using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests
{
    /// <summary>
    /// Romper en el Taller de piedra (info8, pedido de Tamara 2026-12-08): tierra + crush, el unico signo de romper del diccionario.
    /// Una roca que se pulveriza y un murito que se perfora, cada uno con su atril.
    /// </summary>
    public class EarthCrushLessonTests
    {
        private static TutorialChallenge Find(string id)
        {
            foreach (var c in TutorialChallenges.All) if (c.Id == id) return c;
            return null;
        }

        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        private static void AssertAimsAt(TutorialChallenge c, Vector3 target)
        {
            Assert.AreNotEqual(Vector3.forward, c.Aim, c.Id + ": mira explicita");
            float angle = Vector3.Angle(c.Aim, target - c.CanvasAt);
            Assert.Less(angle, 5f, $"{c.Id}: la mira pasa a {angle:0}° del centro del blanco");
            Assert.Less((target - c.CanvasAt).magnitude, 1.6f, c.Id + ": el crush alcanza ~1,7 m de frente");
        }

        [Test]
        public void Romper_RocaYMurito_DosAtrilesConLaRecetaDeAplastar()
        {
            var rock = Find("earth.pulverize");
            var wall = Find("earth.crush");
            Assert.IsNotNull(rock);
            Assert.IsNotNull(wall);
            foreach (var c in new[] { rock, wall })
            {
                Assert.IsTrue(c.Offered, c.Id);
                Assert.AreEqual(TutorialChallenges.EarthSite, c.Site, c.Id);
                Assert.AreEqual("earth", c.Sigil, c.Id);
                Assert.AreEqual("crush", c.SignId, c.Id);
                Assert.AreEqual("earth_crush", c.Recipe, c.Id);
                Assert.IsFalse(c.Guided, c.Id + ": zona, la plantilla aparece tras 2 fallos");
                // tutoext30: la piedrita se rompe con el papel ACOSTADO a 60 cm (el golpe del crush dura 0,32 s y alcanza 1,3 m); el murito, parado.
                Assert.AreEqual(c == rock ? ChallengeCanvas.PaperFlat : ChallengeCanvas.PaperUpright, c.Canvas, c.Id);
                Assert.AreEqual(c.Id, TutorialChallenges.StationOf(c), c.Id + ": atril propio");
            }
            Assert.AreEqual(ChallengeGoal.TargetsBroken, rock.Goal);
            CollectionAssert.AreEqual(new[] { TutorialChallenges.EarthCrushRock }, rock.Targets);
            Assert.AreEqual(ChallengeGoal.WallBroken, wall.Goal);
            CollectionAssert.AreEqual(new[] { TutorialChallenges.EarthCrushWall }, wall.Targets, "con blanco, el harness solo cuenta el murito");
        }

        [Test]
        public void Romper_BlancosAlAlcanceYLejosDelEdificio()
        {
            // El crush actua en una esfera chica delante del sello: el papel va a ~1,5 m del blanco (como archive.crush).
            Assert.Less(Flat(Find("earth.pulverize").CanvasAt, TutorialChallenges.EarthCrushRockAt), 1.8f);
            Assert.Less(Flat(Find("earth.crush").CanvasAt, TutorialChallenges.EarthCrushWallAt), 1.8f);
            // Tanda 11 (PC1: earth.pulverize 0/2 con la emision a 37°): la mira va explicita al centro del blanco, no depende del Build.
            // tutoext30: la piedrita va con el papel acostado a menos de 1 m (burst de 1,3 m de alcance), sigue apuntando arriba.
            var rockPage = Find("earth.pulverize");
            Assert.AreEqual(Vector3.up, rockPage.Aim);
            Assert.Less(Flat(rockPage.CanvasAt, TutorialChallenges.EarthCrushRockAt), 1.0f, "el papel esta a menos de 1 m de la roca");
            Assert.Less(Vector3.Distance(rockPage.CanvasAt, TutorialChallenges.EarthCrushRockAt + Vector3.up * 0.26f), 1.0f);
            AssertAimsAt(Find("earth.crush"), TutorialChallenges.EarthCrushWallAt + Vector3.up * (TutorialChallenges.EarthCrushWallSize.y * 0.52f));
            // Fisica: no cortar la pared del taller (muro del fondo en z 5,6, 0,45 de medio espesor).
            float backFace = 5.6f - 0.45f;
            Assert.GreaterOrEqual(backFace - (TutorialChallenges.EarthCrushWallAt.z + TutorialChallenges.EarthCrushWallSize.z * 0.5f), 0.75f);
            Assert.GreaterOrEqual(backFace - (TutorialChallenges.EarthCrushRockAt.z + TutorialChallenges.EarthCrushRockSize * 0.5f), 0.75f);
            // Ni encima de las cajas del patio (x -1,3 a 1,6, z 3,5-3,9) ni de los otros atriles del taller.
            foreach (var c in TutorialChallenges.All)
            {
                if (!c.Offered || c.Site != TutorialChallenges.EarthSite) continue;
                if (c.Id == "earth.pulverize" || c.Id == "earth.crush" || c.Id == "earth.sink") continue;
                Assert.Greater(Flat(c.CanvasAt, Find("earth.pulverize").CanvasAt), 1.2f, c.Id);
                Assert.Greater(Flat(c.CanvasAt, Find("earth.crush").CanvasAt), 1.2f, c.Id);
            }
            Assert.Greater(Mathf.Abs(TutorialChallenges.EarthCrushRockAt.x) - 1.3f, 0.6f, "la roca no toca la caja A");
            Assert.Greater(TutorialChallenges.EarthCrushWallAt.x - TutorialChallenges.EarthCrushWallSize.x * 0.5f - 1.6f, 0.3f, "el murito no toca la caja C");
        }

        [Test]
        public void HundirElPiso_AcostadoAfueraEnElPasto_LejosDeLoFijo()
        {
            // info8-suelo (fisica-suelo2): el crater solo sale con el sello en el piso y nada fijo a menos de ~1,15 radios (radio hasta 2,2 m).
            var sink = Find("earth.sink");
            Assert.IsNotNull(sink);
            Assert.IsTrue(sink.Offered);
            Assert.AreEqual(ChallengeCanvas.PaperFlat, sink.Canvas);
            Assert.AreEqual(Vector3.up, sink.Aim);
            Assert.AreEqual("earth_crush", sink.Recipe);
            Assert.AreEqual(ChallengeGoal.GroundSunk, sink.Goal);
            Assert.AreEqual(sink.Id, TutorialChallenges.StationOf(sink), "atril propio");
            Vector3 p = sink.CanvasAt;
            Assert.IsTrue(Mathf.Abs(p.x) > 4f + 2.5f || p.z < -3f - 2.5f || p.z > 6.5f + 2.5f, "afuera del taller (x -4..4, z -3..6,5) con margen");
            // Fisica: el crater cae ADELANTE (lejos de quien dibuja), con centro hasta SinkReach m del papel y radio hasta 2,2 m; nada fijo
            // a menos de 1,15 radios de ese centro. Carteles del taller (x ±3,9; z 0,8 y 3,0), pircas del fondo (x ±3,4; z 5,6) y blancos.
            Vector3 ahead = new Vector3(p.x - sink.StandAt.x, 0f, p.z - sink.StandAt.z).normalized;
            Assert.Greater(Mathf.Abs(ahead.x), 0.9f, "el crater cae hacia un costado");
            Assert.AreEqual(Mathf.Sign(p.x), Mathf.Sign(ahead.x), "hacia afuera del taller, no hacia adentro");
            // Tanda 11: tambien la rampa de los bolos (pie en x 5,2, z 3,7-5,1), su cartel Sign_Bowling (6,0; 2,5) y el papel de arriba.
            foreach (float d in new[] { 0.7f, 1.6f, TutorialChallenges.SinkReach })
                foreach (var fixedAt in new[] { new Vector3(3.9f, 0f, 0.8f), new Vector3(3.9f, 0f, 3.0f), new Vector3(-3.9f, 0f, 0.8f), new Vector3(-3.9f, 0f, 3.0f),
                             new Vector3(3.4f, 0f, 5.6f), new Vector3(-3.4f, 0f, 5.6f), TutorialChallenges.EarthCrushWallAt, TutorialChallenges.EarthCrushRockAt,
                             new Vector3(6.0f, 0f, 2.5f), new Vector3(5.2f, 0f, 3.7f), new Vector3(7.0f, 0f, 3.7f), new Vector3(8.6f, 0f, 3.7f), new Vector3(9.1f, 0f, 4.4f) })
                    Assert.GreaterOrEqual(Flat(p + ahead * d, fixedAt), 2.2f * 1.15f, $"centro a {d} m: {fixedAt}");
            Assert.Greater(Flat(sink.StandAt, p), 0.6f, "quien dibuja no se para encima del papel");
        }
    }
}

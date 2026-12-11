using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SpellSimulator.Compiler;
using SpellSimulator.Learning;
using SpellSimulator.World;
using SpellSimulator.World.Map;
using UnityEngine;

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
                    || c.Goal == ChallengeGoal.TargetsLifted || c.Goal == ChallengeGoal.TargetThroughRing || c.Goal == ChallengeGoal.FireOut;
                if (needs) Assert.Greater(c.Targets.Length, 0, c.Id);
                if (c.SignId != null) Assert.Greater(c.SignCount, 0, c.Id);
            }
        }

        [Test]
        public void Juguetes_SinPlantilla_ConRecetaYLineaDeAyuda()
        {
            // Docs/TUTORIALCITOS_JUGUETES.md: un atril sin premio por juguete (11), cada uno con su sello conocido y su «Probá: …».
            int toys = 0;
            foreach (var c in TutorialChallenges.All)
            {
                if (!c.Toy) continue;
                toys++;
                Assert.IsTrue(c.Id.StartsWith("toy."), c.Id);
                Assert.IsTrue(c.Offered, c.Id);
                Assert.IsFalse(c.Guided, c.Id + ": como en las zonas, la plantilla aparece tras 2 fallos");
                Assert.IsFalse(string.IsNullOrEmpty(c.Recipe), c.Id + ": el sello del cartel es una receta conocida");
                Assert.IsTrue(c.Hint != null && c.Hint.StartsWith("Probá:"), c.Id);
                Assert.AreNotEqual(Vector3.zero, c.StandAt - c.CanvasAt, c.Id);
                if (c.Site == TutorialChallenges.WorldSite) Assert.Greater(new Vector2(c.CanvasAt.x, c.CanvasAt.z).magnitude, 10f, c.Id + ": coordenadas de mundo");
            }
            Assert.AreEqual(11, toys);   // tutoext30 fase B: + remolino, aliento, muro de viento, aguacero y ola
        }

        [Test]
        public void CadaCartelDeLosCampos_TieneAlMenosUnEjercicio()
        {
            var signs = new HashSet<string>();
            foreach (var c in TutorialChallenges.All) signs.Add(c.Sign);
            foreach (string s in new[] { "Sign_EarthShop_1", "Sign_EarthShop_2", "Sign_EarthShop_3", "Sign_EarthShop_4", "Sign_WaterLab_2", "Sign_WaterLab_3",
                         "Sign_FireField_1", "Sign_FireField_2", "Sign_WindField_1", "Sign_WindField_2", "Sign_WindField_3",
                         "Sign_Archive_1", "Sign_Archive_2", "Sign_Archive_3" })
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

        [Test]
        public void RecetaEquivalente_TieneExactamenteElMismoSello()
        {
            var jsons = new List<string>();
            foreach (string f in Directory.GetFiles("Assets/_Project/Data/Spells", "*.json")) jsons.Add(File.ReadAllText(f));
            SpellCatalog catalog = SpellCatalog.FromJsons(jsons);
            foreach (var c in TutorialChallenges.All)
            {
                if (c.Recipe == null) continue;
                SpellDef def = catalog.Get(c.Recipe);
                Assert.IsNotNull(def, $"{c.Id}: no existe la receta {c.Recipe}");
                Assert.AreEqual(c.Sigil, def.Sigil, c.Id);
                if (c.DrawFromRecipe) continue;   // signos girados o mezclados: el sello sale de la receta, no del tipo de signo repartido
                int count = c.SignId != null ? c.SignCount : 0;
                Assert.AreEqual(count, def.Signs.Count, c.Id);
                for (int k = 0; k < count; k++)
                {
                    Assert.AreEqual(c.SignId, def.Signs[k].Id, c.Id);
                    Assert.AreEqual(Mathf.Repeat(c.SignAngle + k * 360f / count, 360f), Mathf.Repeat(def.Signs[k].AngleDeg, 360f), 0.01f, $"{c.Id} signo {k}");
                    Assert.AreEqual(0f, def.Signs[k].TurnDeg, $"{c.Id} signo {k}: el catalogo no gira signos");
                }
            }
        }

        [Test]
        public void Archivo_LlevaPlantilla_YLosCamposNo()
        {
            foreach (var c in TutorialChallenges.All)
            {
                Assert.AreEqual(c.Site == TutorialChallenges.ArchiveSite || c.Site == TutorialChallenges.RuneShopSite, c.Guided, c.Id);   // info2: runas con plantilla
                if (c.Goal == ChallengeGoal.LampLit) Assert.AreNotEqual(Vector3.zero, c.AimPoint, c.Id);
                if (c.TargetOnCanvas) Assert.AreEqual(ChallengeCanvas.PaperFlat, c.Canvas, c.Id);
            }
        }

        [Test]
        public void AtrilesParados_AlturaParaDibujarDePieEnVR()
        {
            // KI-170: los papeles parados que se ofrecen quedan a una altura comoda para dibujar de pie con el visor.
            foreach (var c in TutorialChallenges.All)
                if (c.Offered && c.Canvas == ChallengeCanvas.PaperUpright)
                    Assert.GreaterOrEqual(c.CanvasAt.y, TutorialChallenges.MinUprightCanvasHeight, c.Id);
        }

        [Test]
        public void Luz_DaEnLaLampara_SoloDentroDelConoYDelAlcance()
        {
            Vector3 o = Vector3.zero;
            Assert.IsTrue(LightCatchRules.Hits(o, Vector3.forward, new Vector3(0f, 0f, 2f)));
            Assert.IsTrue(LightCatchRules.Hits(o, Vector3.forward, new Vector3(0.3f, 0f, 2f)), "8,5 grados: adentro");
            Assert.IsFalse(LightCatchRules.Hits(o, Vector3.forward, new Vector3(1f, 0f, 2f)), "26 grados: afuera");
            Assert.IsFalse(LightCatchRules.Hits(o, Vector3.forward, new Vector3(0f, 0f, LightCatchRules.MaxDistance + 0.5f)), "fuera de alcance");
            Assert.IsFalse(LightCatchRules.Hits(o, Vector3.back, new Vector3(0f, 0f, 2f)), "hacia atras");
        }

        [Test]
        public void SelloPedido_PideSigiloYSigno()
        {
            SpellIR Ir(string sigil, params string[] signs)
            {
                var ms = new ManifestationStrength[signs.Length];
                for (int i = 0; i < signs.Length; i++) ms[i] = new ManifestationStrength { Id = signs[i], Strength = 1f };
                return new SpellIR { valid = true, sigilId = sigil, manifestations = ms };
            }
            Assert.IsTrue(TutorialSealMatch.Matches(Ir("earth", "column"), "earth", "column"));
            Assert.IsFalse(TutorialSealMatch.Matches(Ir("earth", "column"), "earth", "crush"), "otro signo");
            Assert.IsFalse(TutorialSealMatch.Matches(Ir("fire", "column"), "earth", "column"), "otro sigilo");
            Assert.IsTrue(TutorialSealMatch.Matches(Ir("earth", Manifestations.Aura), "earth", null), "sigilo solo: el aura no es un signo");
            Assert.IsFalse(TutorialSealMatch.Matches(Ir("earth", "column"), "earth", null), "sigilo solo con un signo de mas");
            var invalid = Ir("earth", "column"); invalid.valid = false;
            Assert.IsFalse(TutorialSealMatch.Matches(invalid, "earth", "column"), "invalido");
            // archivo26: «region» deja la manifestacion «directed» (antes archive.region no se daba nunca por hecho).
            Assert.IsTrue(TutorialSealMatch.Matches(Ir("earth", Manifestations.Directed), "earth", "region"), "region = directed");
            Assert.IsFalse(TutorialSealMatch.Matches(Ir("earth", "crush"), "earth", "region"), "crush no es region");
        }

        /// <summary>archivo26: cada signo que pide un ejercicio se reconoce por la manifestacion que le da el diccionario.</summary>
        [Test]
        public void SelloPedido_SignoSeReconocePorSuManifestacionDelDiccionario()
        {
            string dir = Path.Combine(Application.dataPath, "_Project/Data/Dictionary/signs");
            var manifestation = new Dictionary<string, string>();
            foreach (string f in Directory.GetFiles(dir, "*.json"))
            {
                string json = File.ReadAllText(f);
                var id = System.Text.RegularExpressions.Regex.Match(json, "\"id\"\\s*:\\s*\"([^\"]+)\"");
                var man = System.Text.RegularExpressions.Regex.Match(json, "\"manifestation\"\\s*:\\s*\"([^\"]+)\"");
                if (id.Success) manifestation[id.Groups[1].Value] = man.Success ? man.Groups[1].Value : id.Groups[1].Value;
            }
            foreach (var c in TutorialChallenges.All)
            {
                if (string.IsNullOrEmpty(c.SignId)) continue;
                Assert.IsTrue(manifestation.ContainsKey(c.SignId), c.Id + ": el signo " + c.SignId + " no esta en el diccionario");
                Assert.AreEqual(manifestation[c.SignId], TutorialSealMatch.ManifestationOf(c.SignId), c.Id + ": manifestacion de " + c.SignId);
            }
        }

        /// <summary>archivo26: los tutoriales del Archivo ofrecidos piden sellos que existen y un objetivo que se puede cumplir.</summary>
        [Test]
        public void Archivo_CadaTutorialOfrecidoTieneSelloYObjetivo()
        {
            var ids = new List<string>();
            foreach (var c in TutorialChallenges.All)
            {
                if (c.Site != TutorialChallenges.ArchiveSite || !c.Offered) continue;
                ids.Add(c.Id);
                Assert.IsFalse(string.IsNullOrEmpty(c.Sigil), c.Id);
                Assert.IsTrue(c.Guided, c.Id + ": el Archivo lleva la plantilla dibujada");
                if (c.Goal == ChallengeGoal.LampLit)
                {
                    Vector3 from = c.CanvasAt, to = c.AimPoint;
                    Assert.IsTrue(LightCatchRules.Hits(from, c.Aim, to), c.Id + ": el papel apunta a la lampara");
                }
                if (c.Goal == ChallengeGoal.TargetsMoved || c.Goal == ChallengeGoal.TargetsLifted || c.Goal == ChallengeGoal.WallBroken)
                    Assert.Greater(c.Targets.Length, 0, c.Id + ": necesita blancos");
            }
            CollectionAssert.AreEquivalent(new[] { "archive.light", "archive.levitate", "archive.disperse", "archive.spike", "archive.crush", "archive.region" }, ids);
        }

        [Test]
        public void Estaciones_PaginasCompartenApunteAyudaYLugar()
        {
            var names = new HashSet<string>();
            foreach (string station in TutorialChallenges.Stations())
            {
                Assert.IsTrue(names.Add(TutorialChallenges.CanvasName(station)), station);
                var pages = TutorialChallenges.StationPages(station);
                Assert.Greater(pages.Count, 0, station);
                Assert.AreEqual(station, pages[0].Id, "la estacion se llama como su primer ejercicio");
                foreach (var p in pages)
                {
                    Assert.AreEqual(pages[0].Aim, p.Aim, $"{station}/{p.Id}: un lienzo fijo tiene un solo apunte");
                    Assert.AreEqual(pages[0].Guided, p.Guided, $"{station}/{p.Id}");
                    Assert.AreEqual(pages[0].StandAt, p.StandAt, $"{station}/{p.Id}");
                }
            }
            Assert.IsNull(TutorialChallenges.StationOf(null));
            foreach (var c in TutorialChallenges.All)
                if (c.Canvas == ChallengeCanvas.Fixed) Assert.IsNull(TutorialChallenges.StationOf(c), c.Id);
        }
    }
}

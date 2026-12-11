using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Compiler;
using SpellSimulator.Core;
using SpellSimulator.Glyphs;
using SpellSimulator.Learning;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests
{
    /// <summary>
    /// Regresion de lo que ya se aprendio: el plan de cada hechizo de Data/Spells y de cada reto ofrecido de los tutoriales,
    /// leido con las orientaciones de su receta, no cambia de primitivas. Ninguno re-forma (R-27) ni hace nubarron (R-36), y el
    /// crush del archivo sigue rompiendo. Si una tanda cambia esto a proposito, se actualiza la tabla en el mismo commit.
    /// Tabla generada el 2026-12-07 (fase 3 + verbos 1 y 2, igual que antes de los verbos).
    /// </summary>
    public class LearnedSealPlanTests
    {
        private const string SpellDir = "Assets/_Project/Data/Spells";

        private static readonly Dictionary<string, string> RecipePrimitives = new Dictionary<string, string>
        {
            { "blaze", "Burst, Jet" },
            { "crystal_dome", "Burst, Jet, Spray" },
            { "crystal_shard", "Burst, Jet" },
            { "downpour", "Burst, Jet, Spray" },
            { "earth_crush", "Burst" },   // info8: tierra + crush (rompe, no crea)
            { "earth_spike", "Burst, Jet" },
            { "fire_wall", "Burst, Jet, Spray" },
            { "flame_shot", "Burst, Jet" },
            { "grasping_wind", "Intake, Whirlpool" },
            { "gust", "Burst, Jet" },
            { "light_rain", "Burst, Jet, Spray" },
            { "pyreball", "Burst, Hold" },
            { "ring_of_fire", "Burst, Jet, Spray" },
            { "small_flame", "Burst, Jet" },
            { "stone_wall", "Burst, Jet" },
            { "thrown_rock", "Burst, Jet, Hold" },
            { "updraft", "Burst, Hold" },
            { "wall_bend", "Intake, Whirlpool" },
            { "water_draw", "Intake, Whirlpool" },
            { "water_jet", "Burst, Jet" },
            { "water_lance", "Burst, Jet" },
            { "water_orb", "Burst, Jet" },
            { "wave", "Burst, Jet, Spray" },
            { "whirl", "Burst, Vortex" },
            { "wind_breath", "Burst, Jet, Spray" },
            { "wind_fan", "Burst, Fan" },
            { "wind_wall", "Burst, Jet, Fan" },
        };

        private static readonly Dictionary<string, string> ChallengePrimitives = new Dictionary<string, string>
        {
            { "archive.light", "Burst, Jet" },
            { "archive.levitate", "Burst, Hold" },
            { "archive.disperse", "Burst, Jet, Spray" },
            { "archive.spike", "Burst, Jet" },
            { "archive.crush", "Burst" },
            { "archive.region", "Burst" },
            { "earth.rock", "Burst" },
            { "earth.wall", "Burst, Jet" },
            { "earth.pulverize", "Burst" },   // info8: el mismo sello que archive.crush
            { "earth.crush", "Burst" },
            { "earth.sink", "Burst" },   // info8-suelo: el mismo sello, acostado
            { "fire.embers", "Burst, Jet, Spray" },
            { "wind.gust", "Burst, Jet" },
            { "wind.hold", "Burst, Hold" },
            { "wind.pull", "Intake, Whirlpool" },   // tutoext30 fase B: Viento que agarra con farolito
            { "water.jet", "Burst, Jet" },   // fase B: el chorro lleva los barquitos
            { "rune.paper", "Burst" },
            { "toy.bridge", "Burst, Jet" },
            { "toy.chute", "Burst, Jet" },
            { "toy.campfire", "Burst, Jet" },
            { "toy.boats", "Burst, Jet" },
            { "toy.ring", "Burst, Jet" },
            { "toy.windmill", "Burst, Jet" },
            { "toy.whirl", "Burst, Vortex" },   // fase B: sello de la receta whirl (signos girados)
            { "toy.breath", "Burst, Jet, Spray" },
            { "toy.wall", "Burst, Jet, Fan" },   // receta wind_wall (signos mezclados)
            { "toy.downpour", "Burst, Jet, Spray" },
            { "toy.wave", "Burst, Jet, Spray" },
        };

        private static SignReading Read(GlyphDictionary dictionary, string id, float angleDeg, float turnDeg) => new SignReading
        {
            Id = id,
            Manifestation = dictionary.Get(id).Semantic.manifestation,
            At = GeometryUtils.VectorFromAngleDeg(angleDeg) * 0.8f,
            Length = 1f,
            Facing = GeometryUtils.VectorFromAngleDeg(angleDeg + 180f + turnDeg),
            FacingTrust = 0.92f,
            FacingFromPose = true
        };

        private static void AssertLearned(string what, SpellPlan plan, string primitives)
        {
            Assert.AreEqual(primitives, plan.Primitives.ToString(), what + ": primitivas");
            Assert.AreEqual(0f, plan.Reform, what + ": no re-forma");
            Assert.IsFalse(plan.Notes.Contains("thunderhead"), what + ": no es nubarron");
        }

        [Test]
        public void EveryLearnedSpell_KeepsItsPlan()
        {
            var dictionary = TestAssets.Dictionary;
            var seen = new HashSet<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:TextAsset", new[] { SpellDir }))
            {
                SpellDef def = SpellDef.FromJson(AssetDatabase.LoadAssetAtPath<TextAsset>(AssetDatabase.GUIDToAssetPath(guid)).text);
                if (def == null) continue;
                Assert.IsTrue(RecipePrimitives.TryGetValue(def.Id, out string primitives), def.Id + ": hechizo nuevo, sumarlo a la tabla");
                var signs = def.Signs.Select(s => Read(dictionary, s.Id, s.AngleDeg, s.TurnDeg)).ToList();
                AssertLearned(def.Id, PlanResolver.Resolve(signs, def.Sigil, def.Element, 0.9f), primitives);
                seen.Add(def.Id);
            }
            Assert.AreEqual(RecipePrimitives.Count, seen.Count, "faltan hechizos de la tabla en Data/Spells");
        }

        [Test]
        public void EveryOfferedChallenge_KeepsItsPlan()
        {
            var dictionary = TestAssets.Dictionary;
            int offered = 0;
            foreach (var c in TutorialChallenges.All)
            {
                if (!c.Offered) continue;
                offered++;
                Assert.IsTrue(ChallengePrimitives.TryGetValue(c.Id, out string primitives), c.Id + ": reto nuevo, sumarlo a la tabla");
                if (c.DrawFromRecipe)
                {
                    // Sello de receta (signos girados o mezclados): el plan es el de la receta, ya cubierto por EveryLearnedSpell.
                    Assert.IsTrue(RecipePrimitives.TryGetValue(c.Recipe, out string recipePrimitives), c.Id + ": receta " + c.Recipe + " fuera de la tabla");
                    Assert.AreEqual(recipePrimitives, primitives, c.Id);
                    continue;
                }
                var signs = new List<SignReading>();
                for (int i = 0; i < c.SignCount; i++) signs.Add(Read(dictionary, c.SignId, c.SignAngle + 360f * i / c.SignCount, 0f));
                AssertLearned(c.Id, PlanResolver.Resolve(signs, c.Sigil, c.Sigil, 0.9f), primitives);
            }
            Assert.AreEqual(ChallengePrimitives.Count, offered, "la tabla tiene retos que ya no se ofrecen");
        }

        [Test]
        public void ArchiveCrush_StillBreaks()
        {
            var dictionary = TestAssets.Dictionary;
            var c = TutorialChallenges.All.First(x => x.Id == "archive.crush");
            var plan = PlanResolver.Resolve(new List<SignReading> { Read(dictionary, c.SignId, c.SignAngle, 0f) }, c.Sigil, c.Sigil, 0.9f);
            Assert.Greater(plan.Crush, 0f, "la piedra del archivo se rompe con crush dibujado normal");
            Assert.AreEqual(0f, plan.Reform);
        }
    }
}

using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Compiler;
using SpellSimulator.Reactions;

namespace SpellSimulator.Tests
{
    /// <summary>Reglas del mundo reactivo (ReactionModel) y matriz elemento x material (ReactionTable).</summary>
    public class ReactionTests
    {
        private const float Dt = 1f / MagicWorld.TickRate;

        private static ReactionEvents Run(ref ReactiveState s, MaterialParams m, Exposure e, float seconds)
        {
            var all = ReactionEvents.None;
            for (float t = 0f; t < seconds; t += Dt) all |= ReactionModel.Step(ref s, m, e, Dt);
            return all;
        }

        private static Exposure Fire => new Exposure { Heat = 3f };
        private static Exposure Water => new Exposure { Heat = -2f, Wet = 1.2f };

        [Test]
        public void Wood_IgnitesUnderFire()
        {
            var s = ReactiveState.Fresh;
            var events = Run(ref s, MaterialParams.Wood, Fire, 1f);
            Assert.IsTrue((events & ReactionEvents.Ignited) != 0);
            Assert.IsTrue(s.Burning);
        }

        [Test]
        public void Stone_NeverIgnites()
        {
            var s = ReactiveState.Fresh;
            Run(ref s, MaterialParams.Stone, Fire, 5f);
            Assert.IsFalse(s.Burning);
        }

        [Test]
        public void Fire_KeepsBurningWithoutSource_UntilConsumed()
        {
            var s = ReactiveState.Fresh;
            Run(ref s, MaterialParams.Wood, Fire, 1f);
            var events = Run(ref s, MaterialParams.Wood, default, 13f);
            Assert.IsTrue((events & ReactionEvents.BurnedOut) != 0);
            Assert.IsTrue((events & ReactionEvents.Broken) != 0, "La madera consumida se rompe.");
            Assert.AreEqual(1f, s.BurnProgress);
        }

        [Test]
        public void Water_Extinguishes()
        {
            var s = ReactiveState.Fresh;
            Run(ref s, MaterialParams.Wood, Fire, 1f);
            var events = Run(ref s, MaterialParams.Wood, Water, 1f);
            Assert.IsTrue((events & ReactionEvents.Extinguished) != 0);
            Assert.IsFalse(s.Burning);
        }

        [Test]
        public void Water_ExtinguishesALongFire_StillUnderFire()
        {
            // Prueba en Play Mode 2026-10-07: tras 10 s ardiendo bajo el chorro, el calor llegaba a 10 y el agua se
            // evaporaba antes de apagarlo.
            var s = ReactiveState.Fresh;
            Run(ref s, MaterialParams.Wood, Fire, 8f);
            var both = Fire;
            both.Add(Water, 1f);
            var events = Run(ref s, MaterialParams.Wood, both, 2f);
            Assert.IsTrue((events & ReactionEvents.Extinguished) != 0);
            Assert.LessOrEqual(s.Heat, ReactionModel.MaxHeatFactor);
        }

        [Test]
        public void WetWood_DoesNotIgnite_UntilItDries()
        {
            var s = ReactiveState.Fresh;
            Run(ref s, MaterialParams.Wood, Water, 1f);
            Run(ref s, MaterialParams.Wood, Fire, 0.5f);
            Assert.IsFalse(s.Burning, "Recien mojada no prende.");
            Run(ref s, MaterialParams.Wood, Fire, 6f);
            Assert.IsTrue(s.Burning, "El fuego la seca y termina prendiendo.");
        }

        [Test]
        public void Wind_FansTheFire()
        {
            var calm = ReactiveState.Fresh;
            var windy = ReactiveState.Fresh;
            Run(ref calm, MaterialParams.Wood, Fire, 1f);
            Run(ref windy, MaterialParams.Wood, Fire, 1f);
            Run(ref calm, MaterialParams.Wood, default, 3f);
            Run(ref windy, MaterialParams.Wood, new Exposure { Fan = 1f }, 3f);
            Assert.Greater(windy.BurnProgress, calm.BurnProgress * 1.5f);
        }

        [Test]
        public void Wind_CoolsWhatIsNotBurning()
        {
            var calm = new ReactiveState { Integrity = 1f, Heat = 0.8f };
            var windy = calm;
            Run(ref calm, MaterialParams.Wood, default, 1f);
            Run(ref windy, MaterialParams.Wood, new Exposure { Fan = 1f }, 1f);
            Assert.Less(windy.Heat, calm.Heat);
        }

        [Test]
        public void Earth_BreaksWood_ButStoneLasts()
        {
            var wood = ReactiveState.Fresh;
            var stone = ReactiveState.Fresh;
            var earth = new Exposure { Impact = 1.2f };
            var woodEvents = Run(ref wood, MaterialParams.Wood, earth, 1f);
            Run(ref stone, MaterialParams.Stone, earth, 1f);
            Assert.IsTrue((woodEvents & ReactionEvents.Broken) != 0);
            Assert.IsFalse(stone.Broken);
        }

        [Test]
        public void Soaked_FiresOnce()
        {
            var s = ReactiveState.Fresh;
            var events = Run(ref s, MaterialParams.Wood, Water, 2f);
            Assert.IsTrue((events & ReactionEvents.Soaked) != 0);
            events = Run(ref s, MaterialParams.Wood, Water, 1f);
            Assert.IsFalse((events & ReactionEvents.Soaked) != 0);
        }

        [Test]
        public void ItDries_OverTime()
        {
            var s = new ReactiveState { Integrity = 1f, Wetness = 1f };
            Run(ref s, MaterialParams.Wood, default, 10f);
            Assert.Less(s.Wetness, 0.7f);
        }

        [Test]
        public void Table_ScalesByMaterialOverride()
        {
            var table = ScriptableObject.CreateInstance<ReactionTable>();
            var paper = ScriptableObject.CreateInstance<MaterialProfile>();
            table.overrides.Add(new ReactionTable.MaterialOverride { material = paper, element = ElementType.Water, multiplier = 2f });

            Assert.AreEqual(3f, table.For(ElementType.Fire, paper).Heat);
            Assert.AreEqual(2.4f, table.For(ElementType.Water, paper).Wet, 1e-5f);
            Assert.AreEqual(1.2f, table.For(ElementType.Water, null).Wet, 1e-5f);

            Object.DestroyImmediate(table);
            Object.DestroyImmediate(paper);
        }

        // opt-batcher: MagicWorld saltea los reactivos quietos; Step no tiene que cambiar nada en ese estado.
        [Test]
        public void AtRest_StepWithoutExposureChangesNothing()
        {
            foreach (var m in new[] { MaterialParams.Wood, MaterialParams.Stone })
            {
                var s = ReactiveState.Fresh;
                Assert.IsTrue(ReactionModel.IsAtRest(s, m));
                var before = s;
                Assert.AreEqual(ReactionEvents.None, Run(ref s, m, default, 5f));
                Assert.AreEqual(before.Heat, s.Heat);
                Assert.AreEqual(before.Wetness, s.Wetness);
                Assert.AreEqual(before.BurnProgress, s.BurnProgress);
                Assert.AreEqual(before.Integrity, s.Integrity);
                Assert.AreEqual(before.Burning, s.Burning);
            }
        }

        [Test]
        public void AtRest_FalseWhileSomethingEvolves()
        {
            var m = MaterialParams.Wood;
            Assert.IsFalse(ReactionModel.IsAtRest(new ReactiveState { Integrity = 1f, Wetness = 0.3f }, m));
            Assert.IsFalse(ReactionModel.IsAtRest(new ReactiveState { Integrity = 1f, Heat = 0.2f }, m));
            Assert.IsFalse(ReactionModel.IsAtRest(new ReactiveState { Integrity = 1f, Burning = true }, m));
            Assert.IsTrue(ReactionModel.IsAtRest(new ReactiveState { Integrity = 0f, Broken = true, Burning = true }, m));
            // Carbonizado y frio: quieto (el aspecto ya quedo pintado).
            Assert.IsTrue(ReactionModel.IsAtRest(new ReactiveState { Integrity = 1f, BurnProgress = 0.6f }, m));
        }

        [Test]
        public void AtRest_FalseIfItWouldIgniteByItself()
        {
            var m = MaterialParams.Wood;
            m.ignitionHeat = 0f;
            var s = ReactiveState.Fresh;
            Assert.IsFalse(ReactionModel.IsAtRest(s, m));
            Assert.IsTrue((ReactionModel.Step(ref s, m, default, Dt) & ReactionEvents.Ignited) != 0);
        }

        [Test]
        public void AtRest_ReachedAfterDryingAndCooling()
        {
            var m = MaterialParams.Wood;
            var s = new ReactiveState { Integrity = 1f, Wetness = 0.4f, Heat = 0.5f };
            Run(ref s, m, default, 30f);
            Assert.IsTrue(ReactionModel.IsAtRest(s, m), $"humedad {s.Wetness}, calor {s.Heat}");
        }
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Parsing;
using SpellSimulator.Recognition;

namespace SpellSimulator.Tests
{
    /// <summary>Piezas puras de la busqueda de particiones (como tests/groupingPartition.test.ts de la referencia).</summary>
    public class PartitionGrouperTests
    {
        private static GroupHypothesis Group(int mask, float value) => new GroupHypothesis { Mask = mask, Value = value };

        private static List<int> Masks(List<GroupHypothesis> groups)
        {
            var masks = new List<int>();
            foreach (var g in groups) masks.Add(g.Mask);
            masks.Sort();
            return masks;
        }

        [Test]
        public void BestPartition_PicksTheCoverWithTheHighestTotal()
        {
            // El par 0-1 vale mas que suelto, pero {0} + {1,2} suma todavia mas.
            var groups = new List<GroupHypothesis>
            {
                Group(0b001, 0.4f), Group(0b010, 0.1f), Group(0b100, 0.1f), Group(0b011, 0.6f), Group(0b110, 0.5f)
            };

            CollectionAssert.AreEqual(new[] { 0b001, 0b110 }, Masks(PartitionGrouper.BestPartition(3, groups)));
        }

        [Test]
        public void ProposeByAffinity_OffersSinglesAndEveryMergeNode()
        {
            var affinity = new float[3, 3];
            affinity[0, 1] = affinity[1, 0] = 0.9f;
            affinity[1, 2] = affinity[2, 1] = 0.3f;
            var proposed = new List<int>();

            PartitionGrouper.ProposeByAffinity(3, affinity, proposed.Add);

            CollectionAssert.AreEqual(new[] { 0b001, 0b010, 0b100, 0b011, 0b111 }, proposed);
        }

        [Test]
        public void Components_NeverCrossWeakAffinity()
        {
            var affinity = new float[4, 4];
            affinity[0, 2] = affinity[2, 0] = 0.5f;
            affinity[1, 3] = affinity[3, 1] = 0.1f;

            var components = PartitionGrouper.Components(new List<int> { 0, 1, 2, 3 }, affinity, 0.2f);

            Assert.AreEqual(3, components.Count);
            CollectionAssert.AreEqual(new[] { 0, 2 }, components[0]);
        }

        [Test]
        public void GroupValue_ChargesOrphanedInk()
        {
            // Dos trazos muy afines: juntos retienen toda su afinidad; separados pierden cohesion y pagan dos grupos.
            var affinity = new float[2, 2];
            affinity[0, 1] = affinity[1, 0] = 1f;
            var ink = new[] { 0.8f, 0.2f };

            float together = PartitionGrouper.GroupValue(0b11, 0f, affinity, ink);
            float apart = PartitionGrouper.GroupValue(0b01, 0f, affinity, ink) + PartitionGrouper.GroupValue(0b10, 0f, affinity, ink);

            Assert.Greater(together, apart);
        }

        [Test]
        public void SigilWithTouchingSign_IsSplitByRecognition()
        {
            var center = new Vector2(0.5f, 0.5f);
            var dictionary = TestAssets.Dictionary;
            var session = TestStrokes.FromTemplate(dictionary.Get("fire").TemplateStrokes, center, 0.23f);
            foreach (var s in TestStrokes.FromTemplate(dictionary.Get("column").TemplateStrokes, center + new Vector2(0f, -0.18f), 0.11f).Strokes)
                session.AddStroke(s);
            session.AddStroke(TestStrokes.Circle(center, 0.4f, 64));
            var ring = RingDetector.Detect(session);

            var groups = PartitionGrouper.Group(session, ring, s => DecompositionScorer.Wholeness(s, ring, dictionary));

            Assert.AreEqual(2, groups.Count, "sigilo y columna quedan separados");
        }

        private static ParsedSeal SealWithSigil(params Vector2[][] strokes)
        {
            var session = new DrawingSession();
            foreach (var points in strokes) session.Strokes.Add(new Stroke(new List<Vector2>(points)));
            var ring = new RingInfo { Found = true, Complete = true, Center = new Vector2(0.5f, 0.5f), Radius = 0.4f };
            return new ParsedSeal { Ring = ring, SigilCandidate = SymbolCandidate.Build(session, ring.Center, ring.Radius) };
        }

        [Test]
        public void HasStrayInk_OnlyWhenASigilStrokeSitsOutsideTheSigilZone()
        {
            // KI-020: compuerta de la particion arbitrada. Radio 0.4: la zona del sigilo llega a 0.45 * 0.4 = 0.18 del centro.
            Vector2[] core = { new Vector2(0.45f, 0.5f), new Vector2(0.55f, 0.5f) };
            Vector2[] near = { new Vector2(0.5f, 0.45f), new Vector2(0.5f, 0.55f) };
            Vector2[] far = { new Vector2(0.5f, 0.74f), new Vector2(0.5f, 0.8f) };
            Assert.IsFalse(SealParser.HasStrayInk(SealWithSigil(core), 0.45f), "un solo trazo");
            Assert.IsFalse(SealParser.HasStrayInk(SealWithSigil(core, near), 0.45f), "todo adentro");
            Assert.IsTrue(SealParser.HasStrayInk(SealWithSigil(core, far), 0.45f), "un trazo pegado afuera");
        }

    }
}

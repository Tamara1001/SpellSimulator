using NUnit.Framework;
using SpellSimulator.Output;
using SpellSimulator.Reactions;

namespace SpellSimulator.Tests
{
    /// <summary>Auditoría de diseño #13 y #17: tope de llamas visibles por cercanía y tope de tamaño en pantalla de las partículas.</summary>
    public class FlameCapMathTests
    {
        [Test]
        public void Cap_VrShowsFewerFlamesThanPc()
        {
            Assert.AreEqual(8, FlameCapMath.Cap(true));
            Assert.AreEqual(16, FlameCapMath.Cap(false));
        }

        [Test]
        public void SelectNearest_PicksTheKSmallestScores()
        {
            float[] scores = { 9f, 1f, 25f, 4f, 16f };
            var chosen = new bool[scores.Length];
            int picked = FlameCapMath.SelectNearest(scores, scores.Length, 2, chosen);
            Assert.AreEqual(2, picked);
            CollectionAssert.AreEqual(new[] { false, true, false, true, false }, chosen);
        }

        [Test]
        public void SelectNearest_FewerThanKPicksAllButTheInactive()
        {
            float[] scores = { 3f, float.PositiveInfinity, 1f };
            var chosen = new bool[4];
            chosen[3] = true;   // basura de un reparto anterior más largo: fuera de count no se mira
            int picked = FlameCapMath.SelectNearest(scores, 3, 8, chosen);
            Assert.AreEqual(2, picked);
            Assert.IsTrue(chosen[0]);
            Assert.IsFalse(chosen[1]);
            Assert.IsTrue(chosen[2]);
        }

        [Test]
        public void SelectNearest_ClearsPreviousChoices()
        {
            float[] scores = { 5f, 1f };
            var chosen = new[] { true, true };
            FlameCapMath.SelectNearest(scores, 2, 1, chosen);
            CollectionAssert.AreEqual(new[] { false, true }, chosen);
        }

        [Test]
        public void Score_ShownFlameKeepsItsPlaceAgainstASlightlyCloserOne()
        {
            // La que se ve a 10 m no le cede la llama a una nueva a 9 m (histéresis 0,8), pero sí a una a 7 m.
            float shown = FlameCapMath.Score(100f, true, true);
            Assert.Less(shown, FlameCapMath.Score(81f, false, true));
            Assert.Greater(shown, FlameCapMath.Score(49f, false, true));
        }

        [Test]
        public void Score_InactiveNeverShowsFlames()
        {
            Assert.IsTrue(float.IsPositiveInfinity(FlameCapMath.Score(0f, true, false)));
        }

        [Test]
        public void ParticleScreenCap_VrIsAQuarterOfTheView()
        {
            Assert.AreEqual(0.25f, ParticleScreenCap.For(true));
            Assert.AreEqual(0.5f, ParticleScreenCap.For(false));
        }
    }
}

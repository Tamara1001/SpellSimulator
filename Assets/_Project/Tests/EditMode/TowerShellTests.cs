using NUnit.Framework;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>Torre destruible nivel 1 (fisica-romper2): la cascara rompible es la mitad de afuera del muro y no llega a las rampas.</summary>
    public class TowerShellTests
    {
        [Test]
        public void Shell_IsTheOuterHalfOfTheWall()
        {
            Assert.AreEqual(TowerBuilder.OuterRadius - TowerBuilder.Wall * 0.5f, TowerBuilder.MidRadius, 1e-5f);
            Assert.Greater(TowerBuilder.MidRadius, TowerBuilder.InnerRadius);
            Assert.Less(TowerBuilder.MidRadius, TowerBuilder.OuterRadius);
        }

        [Test]
        public void Shell_NeverReachesTheRamps()
        {
            Assert.Greater(TowerBuilder.MidRadius, TowerBuilder.RampOuter + 0.25f, "entre la cara de fondo y la rampa queda muro macizo");
        }

        [Test]
        public void RuntimeInnerRadius_MatchesTheBuilder()
        {
            Assert.AreEqual(TowerBuilder.InnerRadius, StructureBreakMath.TowerInnerRadius, 1e-5f);
        }

        [Test]
        public void ParapetBacking_IsBetweenItsFaces()
        {
            Assert.Greater(TowerBuilder.TerraceMid, TowerBuilder.TerraceRadius);
            Assert.Less(TowerBuilder.TerraceMid, TowerBuilder.TerraceOuter);
        }
    }
}

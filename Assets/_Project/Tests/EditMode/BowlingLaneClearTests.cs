using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests
{
    /// <summary>KI-216 (fisica-ki216): nada fijo del Taller de piedra en la linea de los bolos (bolos A y paso de la roca).</summary>
    public class BowlingLaneClearTests
    {
        private const float RockRadius = 0.28f, PinsHalfSpread = 0.26f + 0.055f, Margin = 0.2f;

        [Test]
        public void CrushWall_StaysOffTheBowlingLane()
        {
            float laneZ = MapToys.BowlCanvasAt.z;   // la rampa y la roca van por z = ChuteZ
            float wallNear = TutorialChallenges.EarthCrushWallAt.z + TutorialChallenges.EarthCrushWallSize.z * 0.5f;
            Assert.Less(wallNear, laneZ - Mathf.Max(RockRadius, PinsHalfSpread) - Margin, "el murito no toca bolos A ni la roca");
        }
    }
}

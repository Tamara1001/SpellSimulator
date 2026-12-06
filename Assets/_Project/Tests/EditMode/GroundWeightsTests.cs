using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests
{
    /// <summary>Pesos de superficie del suelo pintado: suman a lo sumo 1 y coinciden con lo que pinta GroundColor.</summary>
    public class GroundWeightsTests
    {
        [Test]
        public void Weights_AreInRange_AndLeaveGrassAsTheRest()
        {
            for (float x = -90f; x <= 90f; x += 7.3f)
            for (float z = -90f; z <= 90f; z += 6.1f)
            {
                float h = ValleyShape.Height(x, z);
                Vector4 w = ValleyShape.GroundWeights(x, z, h, 0.2f);
                Assert.That(w.x, Is.InRange(0f, 1f));
                Assert.That(w.y, Is.InRange(0f, 1f));
                Assert.That(w.z, Is.InRange(0f, 1f));
                Assert.That(w.w, Is.InRange(0f, 1f));
                Assert.LessOrEqual(w.x + w.y + w.z, 1.0001f);
            }
        }

        [Test]
        public void LakeIsSand_SteepIsRock_FieldIsGrass()
        {
            Vector2 lake = ValleyShape.LakeCenter;
            Assert.AreEqual(1f, ValleyShape.GroundWeights(lake.x, lake.y, -3f, 0f).x, 1e-4f);
            Assert.AreEqual(1f, ValleyShape.GroundWeights(0f, 0f, 0f, 2f).z, 1e-4f);
            Vector2 field = ValleyShape.FieldCenter;
            Vector4 w = ValleyShape.GroundWeights(field.x, field.y, 0f, 0f);
            Assert.Less(w.x + w.y + w.z, 0.05f);
        }
    }
}

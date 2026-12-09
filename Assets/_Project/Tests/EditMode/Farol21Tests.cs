using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests
{
    /// <summary>farol21/farol22: en la terraza no queda ningún testigo del tutorial en la viga, en el muro ni en el paso.</summary>
    public class Farol21Tests
    {
        /// <summary>Distancia horizontal de un punto (local a la torre) a la línea radial de ese ángulo.</summary>
        private static float Across(Vector3 p, float angle) =>
            Vector3.Cross(TowerBuilder.Polar(1f, angle, 0f), new Vector3(p.x, 0f, p.z)).magnitude;

        [Test]
        public void Testigos_EnLosCarteles_LejosDeLaVigaYDelMuro()
        {
            float y = TerraceRules.TerraceY;
            Vector3 jump = TerraceRules.CardPose(MapTutorial.JumpCardAngle, y, MapTutorial.JumpCardViewer(y), out _);
            Vector3 crouch = TerraceRules.CardPose(MapTutorial.CrouchCardAngle, y, MapTutorial.CrouchCardViewer(y), out _);
            float margin = TerraceRules.StripHalfWidth + 0.2f;   // franja donde se cuenta el salto / el agacharse
            foreach (Vector3 p in new[] { jump, crouch })
            {
                Assert.That(Across(p, MapTutorial.JumpWallAngle), Is.GreaterThan(margin), "lejos del muro de salto");
                Assert.That(Across(p, MapTutorial.BeamAngle), Is.GreaterThan(margin), "lejos de la viga");
                Assert.AreEqual(TowerBuilder.TerraceRadius, new Vector2(p.x, p.z).magnitude, 0.5f, "contra el parapeto (torre23)");
            }
        }
    }
}

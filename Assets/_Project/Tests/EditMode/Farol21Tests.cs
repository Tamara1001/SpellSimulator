using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests
{
    /// <summary>farol21: el testigo del salto de la terraza no estorba el salto ni la vista.</summary>
    public class Farol21Tests
    {
        [Test]
        public void TestigoDelSalto_FueraDeLaFranjaYAlto()
        {
            Vector3 lamp = MapTutorial.JumpLampLocal(TerraceRules.TerraceY);
            // Distancia horizontal a la línea radial del muro de salto.
            Vector3 line = TowerBuilder.Polar(1f, MapTutorial.JumpWallAngle, 0f);
            var flat = new Vector3(lamp.x, 0f, lamp.z);
            float across = Vector3.Cross(line, flat).magnitude;
            Assert.That(across, Is.GreaterThan(TerraceRules.StripHalfWidth + 0.2f), "fuera de la franja donde se cuenta el salto");
            Assert.That(lamp.y - TerraceRules.TerraceY - 0.14f, Is.GreaterThan(2.2f), "la base del farol queda sobre la cabeza");
            Assert.That(lamp.y - TerraceRules.TerraceY + 0.4f, Is.LessThan(TowerTerrace.CeilingHeight), "el brazo entra bajo el cielorraso");
            Vector3 post = TowerBuilder.Polar(TowerBuilder.PostRadius, MapTutorial.JumpLampPostAngle, lamp.y);
            Assert.AreEqual(MapTutorial.RoofPostHalf + MapTutorial.JumpLampArm, Vector3.Distance(post, lamp), 1e-3f, "el brazo llega a la cara del poste");
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(MapTutorial.JumpLampPostAngle, MapTutorial.JumpWallAngle)), Is.LessThan(18f), "es el poste de al lado del muro");
        }
    }
}

using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.Lab;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests
{
    /// <summary>torre23: los cuatro carteles de la terraza fuera del pasillo de juego y la tinta de BORRAR del grosor de una pluma media.</summary>
    public class Torre23Tests
    {
        [Test]
        public void CartelesDeLaTerraza_FueraDelPasillo_YLejosDeLaVigaYDelMuro()
        {
            float y = TerraceRules.TerraceY;
            Vector3 spawn = new Vector3(SpawnRules.TerraceOffset.x, y, SpawnRules.TerraceOffset.y);
            var cards = new[]
            {
                (TerraceRules.MoveCardAngle, spawn), (TerraceRules.SkipCardAngle, spawn),
                (TerraceRules.CrouchCardAngle, MapTutorial.CrouchCardViewer(y)), (TerraceRules.JumpCardAngle, MapTutorial.JumpCardViewer(y))
            };
            foreach (var (angle, viewer) in cards)
            {
                Vector3 at = TerraceRules.CardPose(angle, y, viewer, out Vector3 facing);
                Assert.IsFalse(TerraceRules.CardInLane(at, facing, TerraceRules.CardHalfWidth), $"el cartel de {angle}° queda fuera del pasillo");
            }
            // El de saltear, entre la palanca (102° + corrimiento) y la valla, sin tocar ninguna de las dos.
            Assert.Greater(Mathf.DeltaAngle(102f + TerraceRules.TutorialShift, TerraceRules.SkipCardAngle) * Mathf.Deg2Rad * 7.4f, TerraceRules.CardHalfWidth + 0.1f);
            Assert.Greater(Mathf.DeltaAngle(TerraceRules.SkipCardAngle, MapTutorial.FenceAngle) * Mathf.Deg2Rad * 7.4f, TerraceRules.CardHalfWidth + 0.1f);
        }

        [Test]
        public void TintaDeBorrar_AnchoDePlumaMedia()
        {
            int media = BrushRules.NearestInCatalog(TutorialEraseStation.SeedInkWidth);
            Assert.AreEqual("Pluma media", BrushRules.Catalog[media].name);
            Assert.AreEqual(BrushRules.Catalog[media].widthMeters, TutorialEraseStation.SeedInkWidth, 1e-5f);
        }
    }
}

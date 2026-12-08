using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>piedras-flores14: forma de las rocas, reglas de suavizado nuevas y flores de sprite.</summary>
    public class PiedrasFloresTests
    {
        [Test]
        public void Roca_DosSubdivisiones_128Caras_ParaElColliderConvexo()
        {
            Assert.AreEqual(32, MapBuilder.RockShape(0, 1, Vector3.one).TriangleCount);
            Assert.AreEqual(128, MapBuilder.RockShape(0, 2, Vector3.one).TriangleCount);   // convexo: menos de 256
        }

        [Test]
        public void Suavizado_SumaLasPiedrasParaTirar_YElCampoDeFuego()
        {
            Assert.AreEqual(65f, MeshSmoothing.AngleFor("WindGarden_Rock_2"));
            Assert.AreEqual(60f, MeshSmoothing.AngleFor("Struct_FireField"));
        }

        [Test]
        public void FloresViejas_CadaColorTieneSuGrupoDelAtlas()
        {
            Assert.AreEqual(3, FlowerSprites.ByColor.Length);
            foreach (var g in FlowerSprites.ByColor) Assert.Greater(g.Length, 0);
        }
    }
}

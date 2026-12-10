using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>luz26b: la luz horneada de la lejanía reproduce la de StylizedLit (sin rim ni luces adicionales).</summary>
    public class FarLightingTests
    {
        private static readonly Color Sun = new Color(1.35f, 0.96f, 0.53f);
        private static readonly Color Sky = new Color(0.42f, 0.42f, 0.74f), Equator = new Color(0.48f, 0.42f, 0.39f), Ground = new Color(0.13f, 0.11f, 0.07f);

        [Test]
        public void CaraAlSolEsAlbedoPorSol()
        {
            var c = FarLightingMath.Shade(new Color(0.5f, 0.6f, 0.7f, 1f), Vector3.up, Vector3.up, Sun, 1f, 1.6f, Sky, Equator, Ground);
            Assert.AreEqual(0.5f * Sun.r, c.r, 1e-4f);
            Assert.AreEqual(0.6f * Sun.g, c.g, 1e-4f);
            Assert.AreEqual(0.7f * Sun.b, c.b, 1e-4f);
        }

        [Test]
        public void SombraEsAmbienteFrio()
        {
            var albedo = new Color(0.5f, 0.5f, 0.5f, 1f);
            var lit = FarLightingMath.Shade(albedo, Vector3.up, Vector3.up, Sun, 1f, 1.6f, Sky, Equator, Ground);
            var shaded = FarLightingMath.Shade(albedo, Vector3.up, Vector3.up, Sun, 0f, 1.6f, Sky, Equator, Ground);
            Assert.Less(shaded.r + shaded.g + shaded.b, lit.r + lit.g + lit.b, "a la sombra es más oscuro");
            Assert.Greater(shaded.b, shaded.r, "y más frío (tinte azulado del cielo y de _ShadowTint)");
        }

        [Test]
        public void EspaldaDelSolNoRecibeSol()
        {
            var albedo = new Color(0.5f, 0.5f, 0.5f, 1f);
            var back = FarLightingMath.Shade(albedo, Vector3.right, Vector3.left, Sun, 1f, 1.6f, Sky, Equator, Ground);
            var shaded = FarLightingMath.Shade(albedo, Vector3.right, Vector3.left, Sun, 0f, 1.6f, Sky, Equator, Ground);
            Assert.AreEqual(shaded, back);
        }

        [Test]
        public void AmbienteTrilight()
        {
            Assert.AreEqual(Sky, FarLightingMath.Ambient(Vector3.up, Sky, Equator, Ground));
            Assert.AreEqual(Equator, FarLightingMath.Ambient(Vector3.right, Sky, Equator, Ground));
            Assert.AreEqual(Ground, FarLightingMath.Ambient(Vector3.down, Sky, Equator, Ground));
        }

        [TestCase(0f, 0f)]
        [TestCase(1f, 1f)]
        [TestCase(0.5f, 0.214f)]
        public void SrgbALineal(float srgb, float linear)
        {
            Assert.AreEqual(linear, FarLightingMath.SrgbToLinear(srgb), 0.001f);
        }

        [TestCase("FarRange", true)]
        [TestCase("MountainPines_3", true)]
        [TestCase("FarTrees_2", true)]
        [TestCase("Pine", false)]
        [TestCase("Terrain", false)]
        public void QueEsLejania(string name, bool far)
        {
            Assert.AreEqual(far, FarLightingBake.IsFar(name));
        }
    }
}

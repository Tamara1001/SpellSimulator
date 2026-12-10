using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>bake25: reglas de qué puede ser estático, qué ocluye y cuánto pesan los lightmaps en Quest.</summary>
    public class BakePolicyTests
    {
        [TestCase("Rigidbody")]
        [TestCase("Movable")]
        [TestCase("Holdable")]
        [TestCase("NetBody")]
        [TestCase("Respawnable")]
        [TestCase("FracturedProp")]
        [TestCase("Animator")]
        [TestCase("Cloth")]
        [TestCase("TutorialLampGlow")]
        public void LoQueSeMueveNoEsEstatico(string component)
        {
            Assert.IsTrue(BakePolicy.MovesAtRuntime(new[] { "Transform", "MeshFilter", "MeshRenderer", component }));
        }

        [Test]
        public void LoFijoPuedeSerEstatico()
        {
            // Una pared que se rompe, un arbusto que arde y una superficie donde se dibuja siguen quietos: pueden ir al batching.
            Assert.IsFalse(BakePolicy.MovesAtRuntime(new[] { "Transform", "MeshRenderer", "Breakable", "FoliageBurn", "Inscribable", "ElementReactive" }));
            Assert.IsFalse(BakePolicy.MovesAtRuntime(null));
        }

        [Test]
        public void ElEspejoSeVeAtravesDelMuro()
        {
            Assert.IsTrue(BakePolicy.SeenThroughWalls(new[] { "PlanarMirror", "Transform", "MeshRenderer" }));
            Assert.IsFalse(BakePolicy.MovesAtRuntime(new[] { "PlanarMirror" }), "el espejo no se mueve: su marco puede seguir estático");
        }

        [Test]
        public void ParedOpacaGrandeOcluye()
        {
            Assert.IsTrue(BakePolicy.CanOcclude(2000, false, false, new Vector3(4f, 3f, 0.3f)));
            Assert.IsTrue(BakePolicy.CanOcclude(2000, false, false, new Vector3(20f, 0.2f, 20f)), "piso");
        }

        [Test]
        public void LoChicoFinoOTransparenteNoOcluye()
        {
            Assert.IsFalse(BakePolicy.CanOcclude(2000, false, false, new Vector3(0.5f, 0.6f, 0.4f)), "taburete");
            Assert.IsFalse(BakePolicy.CanOcclude(2000, false, false, new Vector3(0.15f, 3f, 0.15f)), "poste");
            Assert.IsFalse(BakePolicy.CanOcclude(2450, false, false, new Vector3(4f, 4f, 4f)), "recorte (AlphaTest)");
            Assert.IsFalse(BakePolicy.CanOcclude(3000, false, false, new Vector3(4f, 4f, 4f)), "transparente");
            Assert.IsFalse(BakePolicy.CanOcclude(2000, true, false, new Vector3(4f, 4f, 4f)), "shader de follaje");
        }

        [Test]
        public void LoQueDesapareceNoOcluye()
        {
            Assert.IsTrue(BakePolicy.CanVanish(new[] { "Breakable" }));
            Assert.IsTrue(BakePolicy.CanVanish(new[] { "ElementReactive" }));
            Assert.IsFalse(BakePolicy.CanOcclude(2000, false, true, new Vector3(4f, 3f, 0.3f)), "pared rompible: dejaría un hueco invisible");
        }

        [TestCase("SpellSimulator/StylizedFoliage", true)]
        [TestCase("SpellSimulator/LanternGlass", true)]
        [TestCase("SpellSimulator/StylizedWater", true)]
        [TestCase("SpellSimulator/MirrorPane", true)]
        [TestCase("SpellSimulator/StylizedLit", false)]
        [TestCase("", true)]
        public void ShadersQueDejanVer(string shader, bool seeThrough)
        {
            Assert.AreEqual(seeThrough, BakePolicy.IsSeeThroughShader(shader));
        }

        [Test]
        public void ModoDeLasLuces()
        {
            Assert.AreEqual(LightmapBakeType.Mixed, BakePolicy.LightModeFor(true, true, false, false), "sol: directa realtime, rebote horneado");
            Assert.AreEqual(LightmapBakeType.Mixed, BakePolicy.LightModeFor(false, true, false, false), "farol fijo de la biblioteca: directa realtime, rebote horneado (luzfix27)");
            Assert.AreEqual(LightmapBakeType.Realtime, BakePolicy.LightModeFor(false, false, false, false), "portal o guía apagados al hornear");
            Assert.AreEqual(LightmapBakeType.Realtime, BakePolicy.LightModeFor(false, true, true, false), "runa que un script anima");
            Assert.AreEqual(LightmapBakeType.Realtime, BakePolicy.LightModeFor(false, true, false, true), "luz colgada de algo que se mueve");
        }

        [Test]
        public void VolumenApvCubreLaZonaJugable()
        {
            var b = ProbeVolumeSetup.FitBounds(76f, -1f, 30f);
            Assert.AreEqual(152f, b.size.x, 1e-4f);
            Assert.AreEqual(-3f, b.min.y, 1e-4f);
            Assert.AreEqual(32f, b.max.y, 1e-4f);
            Assert.AreEqual(ProbeVolumeSetup.MaxHeight, ProbeVolumeSetup.FitBounds(76f, 0f, 500f).size.y, 1e-4f, "acotado: no sube al cielo");
            Assert.AreEqual(ProbeVolumeSetup.MinHeight, ProbeVolumeSetup.FitBounds(76f, 0f, 1f).size.y, 1e-4f);
        }

        [Test]
        public void SombraSoloDondeAporta()
        {
            Assert.IsFalse(BakePolicy.CastsShadow(new Vector3(0.2f, 0.25f, 0.15f), "SpellSimulator/StylizedLit", false), "vela o libro quieto");
            Assert.IsTrue(BakePolicy.CastsShadow(new Vector3(0.2f, 0.25f, 0.15f), "SpellSimulator/StylizedLit", true), "caja chica que se agarra");
            Assert.IsTrue(BakePolicy.CastsShadow(new Vector3(1.2f, 0.8f, 0.6f), "SpellSimulator/StylizedLit", false), "mesa");
            Assert.IsFalse(BakePolicy.CastsShadow(new Vector3(2f, 1f, 2f), "SpellSimulator/LanternGlass", false), "vidrio");
            Assert.IsTrue(BakePolicy.CastsShadow(new Vector3(4f, 6f, 4f), "SpellSimulator/StylizedFoliage", false), "copa de árbol");
        }

        [Test]
        public void MemoriaDeLightmapsEnQuest()
        {
            // 1024² en ASTC 6x6 (3,56 bpp) con mips: ~0,59 MB por lightmap; 8 de 2048² ~19 MB (más el directional, el doble).
            Assert.AreEqual(0.59f, BakePolicy.LightmapMegabytes(1024, 1, 3.56f), 0.01f);
            Assert.AreEqual(19f, BakePolicy.LightmapMegabytes(2048, 8, 3.56f), 0.1f);
            Assert.AreEqual(0f, BakePolicy.LightmapMegabytes(0, 4, 3.56f));
        }
    }
}

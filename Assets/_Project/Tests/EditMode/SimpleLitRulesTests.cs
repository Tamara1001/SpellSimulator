using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>Auditoría de diseño #7 y M3: qué materiales URP Lit pasan a color de vértice y cómo quedan los que pasan a Simple Lit.</summary>
    public class SimpleLitRulesTests
    {
        private const string Lit = "Universal Render Pipeline/Lit";

        [Test]
        public void IsPlainColor_OpaqueUntexturedLitIsPlain()
        {
            Assert.IsTrue(SimpleLitRules.IsPlainColor(Lit, 0f, false, false, false, 0f));
        }

        [TestCase("SpellSimulator/StylizedLit", 0f, false, false, false, 0f)]   // ya es del estilo
        [TestCase(Lit, 1f, false, false, false, 0f)]                           // transparente (vidrio de la terraza)
        [TestCase(Lit, 0f, true, false, false, 0f)]                            // recorte
        [TestCase(Lit, 0f, false, true, false, 0f)]                            // con textura (papel de los lienzos: #7)
        [TestCase(Lit, 0f, false, false, true, 0f)]                            // emisivo (grabados de portal, brillos)
        [TestCase(Lit, 0f, false, false, false, 0.6f)]                         // metálico
        public void IsPlainColor_KeepsWhatVertexColorCannotShow(string shader, float surface, bool clip, bool texture, bool emission, float metallic)
        {
            Assert.IsFalse(SimpleLitRules.IsPlainColor(shader, surface, clip, texture, emission, metallic));
        }

        [Test]
        public void Keywords_MattePaperHasNoSpecularNorEmission()
        {
            foreach (string k in SimpleLitRules.Managed)
                Assert.IsFalse(SimpleLitRules.KeywordOn(k, false, false, true), k);
        }

        [Test]
        public void Keywords_GlowingGlyphKeepsEmissionAndSpecular()
        {
            Assert.IsTrue(SimpleLitRules.KeywordOn("_EMISSION", true, true, true));
            Assert.IsTrue(SimpleLitRules.KeywordOn("_SPECULAR_COLOR", true, true, true));
            Assert.IsFalse(SimpleLitRules.KeywordOn("_SPECGLOSSMAP", true, true, true));
            Assert.IsTrue(SimpleLitRules.KeywordOn("_RECEIVE_SHADOWS_OFF", false, false, false));
        }

        [Test]
        public void SpecularColor_MetalTakesItsColorDielectricStaysGrey()
        {
            var gold = new Color(1f, 0.8f, 0.3f);
            Color metal = SimpleLitRules.SpecularColor(gold, 1f);
            Color plain = SimpleLitRules.SpecularColor(gold, 0f);
            Assert.AreEqual(gold.r, metal.r, 1e-5f);
            Assert.AreEqual(gold.b, metal.b, 1e-5f);
            Assert.AreEqual(0.2f, plain.r, 1e-5f);
            Assert.AreEqual(plain.r, plain.b, 1e-5f);
        }
    }
}

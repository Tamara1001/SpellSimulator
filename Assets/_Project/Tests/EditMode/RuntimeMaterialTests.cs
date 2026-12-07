using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools;
using SpellSimulator.Rendering;

namespace SpellSimulator.Tests
{
    /// <summary>KI-178: materiales creados en runtime que salían magenta en la build de Quest.</summary>
    public class RuntimeMaterialTests
    {
        [Test]
        public void BuiltInShaders_AreNotUrpSafe()
        {
            Assert.IsFalse(RuntimeMaterialRules.IsUrpSafeName("Standard"));
            Assert.IsFalse(RuntimeMaterialRules.IsUrpSafeName("Standard (Specular setup)"));
            Assert.IsFalse(RuntimeMaterialRules.IsUrpSafeName("Legacy Shaders/Diffuse"));
            Assert.IsFalse(RuntimeMaterialRules.IsUrpSafeName("Mobile/Diffuse"));
            Assert.IsFalse(RuntimeMaterialRules.IsUrpSafeName("Hidden/InternalErrorShader"));
            Assert.IsFalse(RuntimeMaterialRules.IsUrpSafeName(""));
            Assert.IsFalse(RuntimeMaterialRules.IsUrpSafeName(null));
        }

        [Test]
        public void UrpAndSpriteShaders_AreUrpSafe()
        {
            Assert.IsTrue(RuntimeMaterialRules.IsUrpSafeName("Universal Render Pipeline/Lit"));
            Assert.IsTrue(RuntimeMaterialRules.IsUrpSafeName("Universal Render Pipeline/Particles/Unlit"));
            Assert.IsTrue(RuntimeMaterialRules.IsUrpSafeName("Sprites/Default"));
            Assert.IsTrue(RuntimeMaterialRules.IsUrpSafeName("SpellSimulator/Waterfall"));
        }

        [Test]
        public void EditorDefaultMaterialName_DetectsInstances()
        {
            Assert.IsTrue(RuntimeMaterialRules.IsEditorDefaultName("Lit"));
            Assert.IsTrue(RuntimeMaterialRules.IsEditorDefaultName("Lit (Instance)"));
            Assert.IsTrue(RuntimeMaterialRules.IsEditorDefaultName("Lit (Instance) (Instance)"));
            Assert.IsFalse(RuntimeMaterialRules.IsEditorDefaultName("VrBelt"));
            Assert.IsFalse(RuntimeMaterialRules.IsEditorDefaultName("Literal"));
        }

        [Test]
        public void Templates_AreInResourcesWithUrpShaders()
        {
            var lit = Resources.Load<Material>(RuntimeMaterials.LitPath);
            var unlit = Resources.Load<Material>(RuntimeMaterials.UnlitPath);
            Assert.IsNotNull(lit, "Falta Resources/" + RuntimeMaterials.LitPath);
            Assert.IsNotNull(unlit, "Falta Resources/" + RuntimeMaterials.UnlitPath);
            Assert.AreEqual("Universal Render Pipeline/Lit", lit.shader.name);
            Assert.AreEqual("Universal Render Pipeline/Unlit", unlit.shader.name);
        }

        [Test]
        public void Lit_CopiesTemplateAndColor()
        {
            Material m = RuntimeMaterials.Lit(Color.red, "Prueba");
            try
            {
                Assert.AreEqual("Universal Render Pipeline/Lit", m.shader.name);
                Assert.AreEqual("Prueba", m.name);
                Assert.AreEqual(Color.red, m.color);
                Assert.IsTrue(RuntimeMaterials.IsUrpSafe(m.shader));
            }
            finally { Object.DestroyImmediate(m); }
        }

        [Test]
        public void BeltShaderFinds_AreIncludedInBuild()
        {
            foreach (string risk in HarnessRuntimeMaterials.ShaderFindRisks())
                Assert.IsFalse(risk.Contains("VrInventoryBelt") || risk.Contains("RuntimeMaterials"), "Shader.Find sin garantía en la build: " + risk);
        }
    }
}

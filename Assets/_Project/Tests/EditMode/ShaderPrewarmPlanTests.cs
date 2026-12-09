using NUnit.Framework;
using SpellSimulator.Rendering;

namespace SpellSimulator.Tests
{
    public class ShaderPrewarmPlanTests
    {
        [Test]
        public void Etapas_SeSalteanLasVaciasYTerminan()
        {
            Assert.AreEqual(PrewarmStage.GraphicsStates, ShaderPrewarmPlan.First(true, true, true));
            Assert.AreEqual(PrewarmStage.VariantAsset, ShaderPrewarmPlan.First(false, true, true));
            Assert.AreEqual(PrewarmStage.RuntimeVariants, ShaderPrewarmPlan.First(false, false, true));
            Assert.AreEqual(PrewarmStage.Done, ShaderPrewarmPlan.First(false, false, false));

            Assert.AreEqual(PrewarmStage.RuntimeVariants, ShaderPrewarmPlan.Next(PrewarmStage.GraphicsStates, true, false, true));
            Assert.AreEqual(PrewarmStage.Done, ShaderPrewarmPlan.Next(PrewarmStage.RuntimeVariants, true, true, true));
            Assert.AreEqual(PrewarmStage.Done, ShaderPrewarmPlan.Next(PrewarmStage.VariantAsset, true, true, false));
        }

        [Test]
        public void Argumentos_SinDistinguirMayusculas()
        {
            var args = new[] { "SpellSimulator.exe", "-Shaders-Grabar", "-batchmode" };
            Assert.IsTrue(ShaderPrewarmPlan.HasArg(args, ShaderPrewarmPlan.RecordArg));
            Assert.IsFalse(ShaderPrewarmPlan.HasArg(args, ShaderPrewarmPlan.SkipArg));
            Assert.IsFalse(ShaderPrewarmPlan.HasArg(null, ShaderPrewarmPlan.RecordArg));
            Assert.IsFalse(ShaderPrewarmPlan.HasArg(args, ""));
        }

        [Test]
        public void EstadosGraficos_SoloEnApisConPipelineYNombrePorApi()
        {
            Assert.IsTrue(ShaderPrewarmPlan.SupportsGraphicsStates("Direct3D12"));
            Assert.IsTrue(ShaderPrewarmPlan.SupportsGraphicsStates("Vulkan"));
            Assert.IsTrue(ShaderPrewarmPlan.SupportsGraphicsStates("Metal"));
            Assert.IsFalse(ShaderPrewarmPlan.SupportsGraphicsStates("Direct3D11"));
            Assert.IsFalse(ShaderPrewarmPlan.SupportsGraphicsStates("OpenGLES3"));
            Assert.AreEqual("SpellSimulator_Vulkan.graphicsstate", ShaderPrewarmPlan.GraphicsStateFile("Vulkan"));
            Assert.AreEqual("Warmup/SpellSimulator_Vulkan", ShaderPrewarmPlan.GraphicsStateResource("Vulkan"));
        }

        [Test]
        public void PorCuadro_ElVisorGastaMenos()
        {
            Assert.Less(ShaderPrewarmPlan.PerFrame(true), ShaderPrewarmPlan.PerFrame(false));
            Assert.Greater(ShaderPrewarmPlan.PerFrame(true), 0);
        }
    }
}

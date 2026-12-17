using NUnit.Framework;
using SpellSimulator.Rendering;

namespace SpellSimulator.Tests
{
    /// <summary>post-vr19: post-proceso del visor por nivel y dónde corre el bloom adaptativo.</summary>
    public class VrPostProcessTests
    {
        private const int A = GraphicsOptions.Auto;

        [Test]
        public void Visor_PorDefectoLlevaBrilloHdrYPostProcesoDelNivel()
        {
            // rendimiento25: Media en Bajo (sin oclusion ambiental), Alta en Alto; 2026-12-17 (KI-253): Baja sin brillo, HDR ni post.
            int[] expected = { GraphicsOptions.PostOff, GraphicsOptions.PostLow, GraphicsOptions.PostHigh };
            foreach (GraphicsQualityLevel level in System.Enum.GetValues(typeof(GraphicsQualityLevel)))
            {
                var p = GraphicsOptions.Resolve(GraphicsPlatform.Vr, level, A, A, A, A, A);
                bool on = level != GraphicsQualityLevel.Low;
                Assert.AreEqual(on, p.Bloom && p.Hdr && p.PostProcess, level.ToString());
                Assert.AreEqual(on, p.Bloom || p.Hdr || p.PostProcess, level.ToString());
                Assert.AreEqual(expected[(int)level], p.PostQuality, level.ToString());
            }
            Assert.IsFalse(VrPostPolicy.AmbientOcclusion(GraphicsOptions.Resolve(GraphicsPlatform.Vr, GraphicsQualityLevel.Medium, A, A, A, A, A).PostQuality),
                "en Media la AO queda para quien la pida");
        }

        [Test]
        public void Visor_ElJugadorPuedeApagarlo()
        {
            var off = GraphicsOptions.Resolve(GraphicsPlatform.Vr, GraphicsQualityLevel.High, A, A, 0, A, A, A, GraphicsOptions.PostOff, A);
            Assert.IsFalse(off.PostProcess);
            Assert.IsFalse(off.Hdr);
            Assert.IsFalse(VrPostPolicy.AmbientOcclusion(off.PostQuality));
            Assert.AreEqual(0, VrPostPolicy.BloomIterations(off.PostQuality));
        }

        [Test]
        public void AmbientOcclusion_SoloDesdeMedio()
        {
            Assert.IsFalse(VrPostPolicy.AmbientOcclusion(GraphicsOptions.PostOff));
            Assert.IsFalse(VrPostPolicy.AmbientOcclusion(GraphicsOptions.PostLow), "en Bajo no da en el Quest");
            Assert.IsTrue(VrPostPolicy.AmbientOcclusion(GraphicsOptions.PostMedium));
            Assert.IsTrue(VrPostPolicy.AmbientOcclusion(GraphicsOptions.PostHigh));
        }

        [Test]
        public void Bloom_IteracionesCrecenConElNivelYAltoLlegaAlRadioDePc()
        {
            Assert.AreEqual(3, VrPostPolicy.BloomIterations(GraphicsOptions.PostLow));
            Assert.AreEqual(4, VrPostPolicy.BloomIterations(GraphicsOptions.PostMedium));
            Assert.AreEqual(5, VrPostPolicy.BloomIterations(GraphicsOptions.PostHigh));
        }

        [Test]
        public void BloomAdaptativo_EnPcConPropuestaYEnElVisorNoEnWebGL()
        {
            Assert.IsTrue(AdaptiveBloomGate.Allows(GraphicsPlatform.Pc, true));
            Assert.IsFalse(AdaptiveBloomGate.Allows(GraphicsPlatform.Pc, false), "la comparativa de PC sin propuesta lo apaga");
            Assert.IsTrue(AdaptiveBloomGate.Allows(GraphicsPlatform.Vr, false));
            Assert.IsFalse(AdaptiveBloomGate.Allows(GraphicsPlatform.WebGL, true));
        }
    }
}

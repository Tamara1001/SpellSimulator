using NUnit.Framework;
using SpellSimulator.Rendering;

namespace SpellSimulator.Tests
{
    public class GraphicsOptionsTests
    {
        private const int A = GraphicsOptions.Auto;

        private static GraphicsProfile Defaults(GraphicsPlatform platform, GraphicsQualityLevel level) =>
            GraphicsOptions.Resolve(platform, level, A, A, A, A, A);

        [Test]
        public void PcYVisor_PorDefectoSonLosPresetsDeSiempre()
        {
            foreach (GraphicsQualityLevel level in System.Enum.GetValues(typeof(GraphicsQualityLevel)))
            {
                foreach (bool vr in new[] { false, true })
                {
                    var preset = GraphicsQuality.Get(level, vr);
                    var p = Defaults(vr ? GraphicsPlatform.Vr : GraphicsPlatform.Pc, level);
                    string what = level + (vr ? " VR" : " PC");
                    Assert.AreEqual(preset.RenderScale, p.RenderScale, 1e-4f, what);
                    Assert.AreEqual(0, p.PixelCap, what);
                    Assert.AreEqual(preset.MsaaSamples, p.MsaaSamples, what);
                    Assert.AreEqual(preset.ShadowDistance, p.ShadowDistance, 1e-4f, what);
                    Assert.AreEqual(preset.ShadowCascades, p.ShadowCascades, what);
                    Assert.AreEqual(preset.Hdr, p.Hdr, what);
                    Assert.AreEqual(preset.PostProcess, p.PostProcess, what);
                    Assert.AreEqual(preset.Outline ? 1f : 0f, p.OutlineStrength, 1e-4f, what);
                    Assert.AreEqual(preset.InkWidth, p.InkWidth, 1e-4f, what);
                    Assert.AreEqual(ParticleBudget.CalculateScale(level, vr), p.ParticleScale, 1e-4f, what);
                    Assert.AreEqual(ParticleBudget.CalculateMaxAlive(level, vr), p.ParticleMaxAlive, what);
                }
            }
        }

        [Test]
        public void WebGL_MediaEsElPerfilLiviano()
        {
            var p = Defaults(GraphicsPlatform.WebGL, GraphicsQualityLevel.Medium);
            Assert.AreEqual(1920 * 1080, p.PixelCap);
            Assert.AreEqual(1, p.MsaaSamples);
            Assert.IsFalse(p.Hdr);
            Assert.IsFalse(p.Bloom);
            Assert.IsTrue(p.PostProcess, "viñeta, tonemapping y color siguen");
            Assert.AreEqual(20f, p.ShadowDistance, 1e-4f);
            Assert.AreEqual(1, p.ShadowCascades);
            Assert.AreEqual(0f, p.OutlineStrength, 1e-4f);
            Assert.AreEqual(0.5f, p.InkWidth, 1e-4f);
            Assert.AreEqual(ParticleBudget.LowScale, p.ParticleScale, 1e-4f);

            var low = Defaults(GraphicsPlatform.WebGL, GraphicsQualityLevel.Low);
            Assert.AreEqual(1280 * 720, low.PixelCap);
            Assert.IsFalse(low.PostProcess);
            Assert.AreEqual(0f, low.InkWidth, 1e-4f);

            var high = Defaults(GraphicsPlatform.WebGL, GraphicsQualityLevel.High);
            Assert.AreEqual(2560 * 1440, high.PixelCap);
            Assert.IsTrue(high.Hdr && high.Bloom);
            Assert.AreEqual(2, high.MsaaSamples);
            Assert.AreEqual(1f, high.OutlineStrength, 1e-4f);
        }

        [Test]
        public void AjusteSuelto_ReemplazaSoloEseValor()
        {
            var p = GraphicsOptions.Resolve(GraphicsPlatform.Pc, GraphicsQualityLevel.High, A, 0, A, A, 0);
            Assert.AreEqual(0f, p.ShadowDistance, "sombras: No");
            Assert.AreEqual(ParticleBudget.LowScale, p.ParticleScale, 1e-4f, "partículas: Pocas");
            Assert.AreEqual(GraphicsQualityLevel.Low, p.ParticleLevel);
            Assert.AreEqual(1f, p.RenderScale, 1e-4f, "lo demás sigue en Alta");
            Assert.IsTrue(p.Bloom);

            var web = GraphicsOptions.Resolve(GraphicsPlatform.WebGL, GraphicsQualityLevel.Medium, 3, A, A, A, A);
            Assert.AreEqual(0, web.PixelCap, "Nativa = sin tope");

            var vrBloom = GraphicsOptions.Resolve(GraphicsPlatform.Vr, GraphicsQualityLevel.Medium, A, A, 1, A, A);
            Assert.IsTrue(vrBloom.Bloom && vrBloom.Hdr && vrBloom.PostProcess, "el brillo prende el post-proceso que el visor apaga");
        }

        [Test]
        public void EleccionInvalida_CaeAlValorDeLaCalidad()
        {
            Assert.AreEqual(GraphicsOptions.Default(GraphicsSetting.Shadows, GraphicsPlatform.Pc, GraphicsQualityLevel.Low),
                GraphicsOptions.Effective(GraphicsSetting.Shadows, GraphicsPlatform.Pc, GraphicsQualityLevel.Low, 9));
            Assert.AreEqual(1, GraphicsOptions.Effective(GraphicsSetting.Resolution, GraphicsPlatform.WebGL, GraphicsQualityLevel.Medium, A));
        }

        [Test]
        public void Step_DaLaVuelta()
        {
            Assert.AreEqual(0, GraphicsOptions.Step(3, 1, 4));
            Assert.AreEqual(3, GraphicsOptions.Step(0, -1, 4));
            Assert.AreEqual(2, GraphicsOptions.Step(1, 1, 4));
        }

        [Test]
        public void Labels_EnEspanolYPorPlataforma()
        {
            Assert.AreEqual("1080p", GraphicsOptions.Label(GraphicsSetting.Resolution, GraphicsPlatform.WebGL, 1));
            Assert.AreEqual("Nativa", GraphicsOptions.Label(GraphicsSetting.Resolution, GraphicsPlatform.WebGL, 3));
            Assert.AreEqual("85 %", GraphicsOptions.Label(GraphicsSetting.Resolution, GraphicsPlatform.Pc, 2));
            Assert.AreEqual("115 %", GraphicsOptions.Label(GraphicsSetting.Resolution, GraphicsPlatform.Vr, 3));
            Assert.AreEqual("No", GraphicsOptions.Label(GraphicsSetting.Shadows, GraphicsPlatform.Pc, 0));
            Assert.AreEqual("Finos", GraphicsOptions.Label(GraphicsSetting.Outline, GraphicsPlatform.WebGL, 1));
            Assert.AreEqual("Muchas", GraphicsOptions.Label(GraphicsSetting.Particles, GraphicsPlatform.Pc, 2));
        }

        [Test]
        public void TopeDePixeles_CompensaElDevicePixelRatio()
        {
            // Notebook 1920x1080 CSS con escala 150 %: el lienzo tiene 2880x1620; con tope 1080p se dibuja a 2/3.
            Assert.AreEqual(2f / 3f, GraphicsOptions.CappedScale(1f, 1920 * 1080, 2880, 1620), 1e-3f);
            Assert.AreEqual(1f, GraphicsOptions.CappedScale(1f, 1920 * 1080, 1600, 900), 1e-6f, "si entra, nativa");
            Assert.AreEqual(0.85f, GraphicsOptions.CappedScale(0.85f, 0, 3840, 2160), 1e-6f, "sin tope, la escala base");
            Assert.AreEqual(0.25f, GraphicsOptions.CappedScale(1f, 1000, 7680, 4320), 1e-6f, "con piso");
        }
    }
}

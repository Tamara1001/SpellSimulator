using NUnit.Framework;
using SpellSimulator.Rendering;

namespace SpellSimulator.Tests
{
    /// <summary>webgl-marcos: sin tonemapping (WebGL en Media, el visor) los brillos HDR se comprimen en vez de recortarse a violeta saturado.</summary>
    public class LdrGlowTests
    {
        [Test]
        public void SoloHayTonemappingConHdrYPostProceso()
        {
            Assert.IsTrue(LdrGlowMath.Tonemapped(true, true, true));     // PC
            Assert.IsFalse(LdrGlowMath.Tonemapped(true, false, true));   // WebGL Media: sin HDR
            Assert.IsFalse(LdrGlowMath.Tonemapped(true, true, false));   // visor / WebGL: sin post-proceso
            Assert.IsFalse(LdrGlowMath.Tonemapped(false, true, true));
        }

        [Test]
        public void ElVioletaDeLasRejas_QuedaLavanda_SinRecortar()
        {
            // Magic de MapTutorial (1,5; 0,7; 2,6): recortado da (1; 0,7; 1), magenta plano; comprimido conserva el tono.
            float r = LdrGlowMath.Compress(1.5f), g = LdrGlowMath.Compress(0.7f), b = LdrGlowMath.Compress(2.6f);
            Assert.Less(r, 1f);
            Assert.Less(b, 1f);
            Assert.Greater(b, r);
            Assert.Greater(r, g);
            Assert.AreEqual(0f, LdrGlowMath.Compress(0f), 1e-6f);
            Assert.AreEqual(0.632f, LdrGlowMath.Compress(1f), 1e-3f);
        }
    }
}

using NUnit.Framework;
using SpellSimulator.Rendering;
using UnityEngine;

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

        [Test]
        public void NucleoCaliente_AclaraLasRejas_SinCambiarElTono()
        {
            var magic = new Color(1.5f, 0.7f, 2.6f);   // MapTutorial.Magic: rejas de luz de la barrera
            Color ldr = LdrGlowMath.Ldr(magic);
            float plainSat = Sat(LdrGlowMath.Compress(1.5f), LdrGlowMath.Compress(0.7f), LdrGlowMath.Compress(2.6f));
            Assert.Less(Sat(ldr.r, ldr.g, ldr.b), plainSat * 0.75f, "menos saturado que solo comprimido");
            Assert.Greater(ldr.b, ldr.r, "sigue siendo lavanda");
            Assert.Greater(ldr.r, ldr.g);
            Assert.LessOrEqual(ldr.b, 1f);
            Assert.AreEqual(LdrGlowMath.Compress(2.6f), ldr.b, 1e-5f, "el pico no cambia: no se quema a blanco");

            Color flame = LdrGlowMath.Ldr(new Color(3.2f, 2f, 0.7f));   // llamas de la arana de la terraza
            Assert.Greater(flame.r, flame.g);
            Assert.Greater(flame.g, flame.b, "la llama sigue calida");
        }

        private static float Sat(float r, float g, float b)
        {
            float max = Mathf.Max(r, Mathf.Max(g, b)), min = Mathf.Min(r, Mathf.Min(g, b));
            return max <= 0f ? 0f : (max - min) / max;
        }
    }
}

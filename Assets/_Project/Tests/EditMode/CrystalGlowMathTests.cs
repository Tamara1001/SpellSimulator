using NUnit.Framework;
using SpellSimulator.Output;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>cristales18: la luz unica del cristal destella, queda suave, se apaga al final y tiene tope (mas bajo en VR).</summary>
    public class CrystalGlowMathTests
    {
        [Test]
        public void Destella_QuedaSuave_YSeApaga()
        {
            const float life = 10f;
            float peak = CrystalGlowMath.Intensity(CrystalGlowMath.FlashSeconds * 0.2f, life, false);
            Assert.AreEqual(CrystalGlowMath.FlashIntensity, peak, 1e-4f, "destello al lanzar");
            Assert.AreEqual(CrystalGlowMath.HoldIntensity, CrystalGlowMath.Intensity(5f, life, false), 1e-4f, "suave mientras dura");
            Assert.Less(CrystalGlowMath.Intensity(life - 0.2f, life, false), CrystalGlowMath.HoldIntensity * 0.25f, "se apaga al final");
            Assert.AreEqual(0f, CrystalGlowMath.Intensity(life, life, false));
            Assert.AreEqual(0f, CrystalGlowMath.Intensity(0f, life, false), 1e-4f, "arranca apagada (sin salto)");
        }

        [Test]
        public void VrMasSuaveYConMenosRango()
        {
            Assert.Less(CrystalGlowMath.Intensity(5f, 10f, true), CrystalGlowMath.Intensity(5f, 10f, false));
            Assert.AreEqual(CrystalGlowMath.MaxRangeVr, CrystalGlowMath.Range(8f, true), 1e-4f, "tope de rango en VR");
            Assert.AreEqual(CrystalGlowMath.MaxRange, CrystalGlowMath.Range(8f, false), 1e-4f, "tope de rango en PC");
            Assert.AreEqual(CrystalGlowMath.MinRange, CrystalGlowMath.Range(0.2f, false), 1e-4f);
            Assert.LessOrEqual(CrystalGlowMath.FlashIntensity, 2f, "nunca enceguece");
        }
    }
}

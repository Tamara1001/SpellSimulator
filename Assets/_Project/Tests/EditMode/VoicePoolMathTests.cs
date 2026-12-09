using NUnit.Framework;
using SpellSimulator.Audio;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>audio20: el pool de voces usa una libre, si no roba la menos importante y mas vieja, y nunca corta algo mas importante.</summary>
    public class VoicePoolMathTests
    {
        [Test]
        public void UsaUnaLibre_EnRonda()
        {
            var busy = new[] { true, false, true, false };
            var prio = new VoicePriority[4];
            var started = new float[4];
            Assert.AreEqual(1, VoicePoolMath.Pick(busy, prio, started, VoicePriority.Low, 0));
            Assert.AreEqual(3, VoicePoolMath.Pick(busy, prio, started, VoicePriority.Low, 2));
        }

        [Test]
        public void Llenas_RobaLaMenosImportanteYMasVieja()
        {
            var busy = new[] { true, true, true };
            var prio = new[] { VoicePriority.High, VoicePriority.Low, VoicePriority.Low };
            var started = new[] { 0f, 5f, 2f };
            Assert.AreEqual(2, VoicePoolMath.Pick(busy, prio, started, VoicePriority.Normal, 0), "el paso mas viejo");
        }

        [Test]
        public void UnPasoNoCortaUnHechizo()
        {
            var busy = new[] { true, true };
            var prio = new[] { VoicePriority.High, VoicePriority.High };
            var started = new[] { 0f, 1f };
            Assert.AreEqual(-1, VoicePoolMath.Pick(busy, prio, started, VoicePriority.Low, 0), "el paso no suena");
            Assert.AreEqual(0, VoicePoolMath.Pick(busy, prio, started, VoicePriority.High, 0), "otro hechizo corta el mas viejo");
            Assert.Less(VoicePoolMath.UnityPriority(VoicePriority.High), VoicePoolMath.UnityPriority(VoicePriority.Low));
        }
    }
}

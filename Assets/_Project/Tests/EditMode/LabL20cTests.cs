using NUnit.Framework;
using SpellSimulator.Lab;

namespace SpellSimulator.Tests
{
    /// <summary>Laboratorio 20 (L20c): fantasmas del campo y guía de 3 pasos.</summary>
    public class LabL20cTests
    {
        [Test]
        public void FlechaDelViento_CreceConLaVelocidadYRecorta()
        {
            Assert.AreEqual(LabGhostMath.WindMinLength, LabGhostMath.WindLength(0f), 1e-5f);
            Assert.AreEqual(LabGhostMath.WindMaxLength, LabGhostMath.WindLength(LabGhostMath.WindMaxSpeed), 1e-5f);
            Assert.AreEqual(LabGhostMath.WindMaxLength, LabGhostMath.WindLength(99f), 1e-5f);
            Assert.Less(LabGhostMath.WindLength(5f), LabGhostMath.WindLength(10f));
        }

        [Test]
        public void Fantasmas_BrillanAlCambiarYVuelvenAlReposo()
        {
            Assert.AreEqual(1f, LabGhostMath.Glow(0f), 1e-5f, "recién cambiado: brillo pleno");
            Assert.Less(LabGhostMath.Glow(0.6f), 1f);
            Assert.Greater(LabGhostMath.Glow(0.6f), LabGhostMath.IdleGlow);
            Assert.AreEqual(LabGhostMath.IdleGlow, LabGhostMath.Glow(LabGhostMath.FlashSeconds + 0.1f), 1e-5f);
            Assert.AreEqual(LabGhostMath.IdleGlow, LabGhostMath.Glow(-1f), 1e-5f, "sin cambios todavía");
        }

        [Test]
        public void Guia_PasoSegunLoQueHizoDesdeElUltimoLanzamiento()
        {
            Assert.AreEqual(1, LabStepGuideMath.Current(false, false));
            Assert.AreEqual(2, LabStepGuideMath.Current(true, false));
            Assert.AreEqual(3, LabStepGuideMath.Current(true, true));
            Assert.AreEqual(3, LabStepGuideMath.Current(false, true), "si ajustó algo, ya puede lanzar");
            Assert.IsTrue(LabStepGuideMath.IsGlyph(LabSealVarId.Sigil));
            Assert.IsTrue(LabStepGuideMath.IsGlyph(LabSealVarId.SignType));
            Assert.IsFalse(LabStepGuideMath.IsGlyph(LabSealVarId.SignCount));
            Assert.AreEqual(LabStepGuideMath.StepCount, LabStepGuideMath.Labels.Length);
        }
    }
}

using NUnit.Framework;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>Campo de vision de PC (Ajustes → Video, tanda menu19): 65 por defecto, de 60 a 100 de a 5.</summary>
    public class FieldOfViewTests
    {
        [Test]
        public void Default_IsFiveAboveOldSixty()
        {
            Assert.AreEqual(65f, PlayerSettings.FovDefault);
            Assert.That(PlayerSettings.FovDefault, Is.InRange(PlayerSettings.FovMin, PlayerSettings.FovMax));
        }

        [Test]
        public void StepFov_MovesByFive_AndClamps()
        {
            Assert.AreEqual(70f, PlayerSettings.StepFov(65f, 1));
            Assert.AreEqual(60f, PlayerSettings.StepFov(65f, -1));
            Assert.AreEqual(60f, PlayerSettings.StepFov(60f, -1), "no baja de 60");
            Assert.AreEqual(100f, PlayerSettings.StepFov(100f, 1), "no pasa de 100");
            Assert.AreEqual(70f, PlayerSettings.StepFov(66.4f, 1), "un valor suelto se redondea al paso");
            Assert.AreEqual(70f, PlayerSettings.StepFov(65f, 7), "dir se toma por su signo: un solo paso");
        }
    }
}

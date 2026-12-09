using NUnit.Framework;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>barandas23: sin paredes invisibles en las barandas; se saltan, pero caminando no se pasan.</summary>
    public class Barandas23Tests
    {
        [Test]
        public void Barandas_SeSaltan()
        {
            // El salto sube los pies JumpHeight (1 m, KI-192): con 15 cm de margen como minimo, la baranda queda abajo.
            Assert.Less(TowerBuilder.JumpableRail, PlayerMovement.JumpHeight - 0.15f);
            Assert.AreEqual(TowerBuilder.JumpableRail, MapTutorial.RailColliderHeight, 1e-5f, "las barandas del tutorial tambien (opcion A)");
            Assert.AreEqual(TowerBuilder.JumpableRail, TowerBuilder.ParapetHeight, 1e-5f, "el parapeto de la terraza tambien");
        }

        [Test]
        public void Barandas_NoSeSubenCaminando()
        {
            // Mas altas que el escalon que sube solo el jugador (0,35 m en PC, 0,5 m en VR): caminando no se pasan.
            Assert.Greater(TowerBuilder.JumpableRail, 0.5f + 0.2f);
        }

        [Test]
        public void RejaDelCentro_SigueCerrando()
        {
            // La reja magica del paso al centro no es una baranda: sigue sin poder saltarse hasta agacharse y saltar.
            Assert.Greater(MapTutorial.GateColliderHeight, PlayerMovement.JumpHeight + 1f);
        }
    }
}

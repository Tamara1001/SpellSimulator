using NUnit.Framework;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>fisica-viento11 (KI-204, jardín de viento): el poste del muñeco no toca el suelo al inclinarse, si no el contacto frena el giro.</summary>
    public class WindGardenDummyTests
    {
        [Test]
        public void Post_NeverReachesTheGround_UpToTheJointLimit()
        {
            for (float tilt = 0f; tilt <= MapWindGarden.DummyMaxTilt + 0.01f; tilt += 5f)
                Assert.Greater(MapWindGarden.DummyPostLowestCorner(tilt), 0.03f, $"a {tilt}° la esquina del poste queda a menos de 3 cm del suelo");
        }

        [Test]
        public void Post_StillReachesTheTorso()
        {
            Assert.GreaterOrEqual(MapWindGarden.DummyPostTop, 0.6f, "el poste llega al cuerpo (que arranca en 0,6 m)");
            Assert.Less(MapWindGarden.DummyPostBottom, MapWindGarden.DummyPostTop);
        }
    }
}

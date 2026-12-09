using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.Reactions;

namespace SpellSimulator.Tests
{
    /// <summary>smoke16-fisica: aterrizaje del que cae por el vidrio roto y lugar libre del muñeco A del jardín de viento.</summary>
    public class Smoke16FisicaTests
    {
        [Test]
        public void Glass_GroundedWhileStillFalling_IsNotALanding()
        {
            // Apoyado un instante en algo que tambien cae: «en el piso» pero bajando rapido.
            Assert.IsFalse(GlassBreakMath.RiderLanded(true, -6f, 1.2f));
            // Todavia a la altura del vidrio (no bajo nada): no aterrizo.
            Assert.IsFalse(GlassBreakMath.RiderLanded(true, 0f, 0.05f));
            // En el aire.
            Assert.IsFalse(GlassBreakMath.RiderLanded(false, 0f, 5f));
        }

        [Test]
        public void Glass_OnTheFloorBelow_IsALanding()
        {
            Assert.IsTrue(GlassBreakMath.RiderLanded(true, 0f, 5f));
            Assert.IsTrue(GlassBreakMath.RiderLanded(true, -0.5f, 4.8f));
        }

        [Test]
        public void WindGardenDummyA_ArmsClearTheChimePost()
        {
            Assert.Greater(MapWindGarden.DummyArmClearance(MapWindGarden.DummyA), 0.3f,
                "el travesaño del muñeco A tiene que quedar lejos del poste del carillón (si lo toca, la piedra no lo hamaca)");
            // Donde estaba antes (2,7; 3,4): la punta quedaba pegada al poste.
            Assert.Less(MapWindGarden.DummyArmClearance(new Vector2(2.7f, 3.4f)), 0.05f);
        }
    }
}

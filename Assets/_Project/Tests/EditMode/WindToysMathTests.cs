using NUnit.Framework;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>Molino y aro del campo de viento (KI-204): cuentas puras.</summary>
    public class WindToysMathTests
    {
        [Test]
        public void Rotor_TurnsOnlyWithRealWind()
        {
            Assert.AreEqual(0f, WindToysMath.RotorTorque(0.005f, 100f, 0.01f));
            Assert.AreEqual(4f, WindToysMath.RotorTorque(0.05f, 100f, 0.01f), 1e-4f);
            Assert.AreEqual(4f, WindToysMath.RotorTorque(-0.05f, 100f, 0.01f), 1e-4f, "viento de atras tambien lo gira");
        }

        [Test]
        public void Bucket_RisesWhileTurningAndSinksWhenStill()
        {
            float h = WindToysMath.BucketHeight(1f, 4f, 0.1f, 0.2f, 3f, 1f);
            Assert.AreEqual(1.4f, h, 1e-4f);
            Assert.AreEqual(0.8f, WindToysMath.BucketHeight(1f, 0f, 0.1f, 0.2f, 3f, 1f), 1e-4f);
            Assert.AreEqual(3f, WindToysMath.BucketHeight(2.9f, 10f, 0.1f, 0.2f, 3f, 1f), 1e-4f);
            Assert.AreEqual(0f, WindToysMath.BucketHeight(0.05f, 0f, 0.1f, 0.2f, 3f, 1f), 1e-4f);
        }

        [Test]
        public void Ring_CountsCrossingsAndCyclesBeads()
        {
            Assert.IsTrue(WindToysMath.PassedThrough(-0.3f, 0.2f));
            Assert.IsFalse(WindToysMath.PassedThrough(-0.3f, -0.1f));
            Assert.AreEqual(3, WindToysMath.LitBeads(3, 10));
            Assert.AreEqual(0, WindToysMath.LitBeads(11, 10));
        }
    }
}

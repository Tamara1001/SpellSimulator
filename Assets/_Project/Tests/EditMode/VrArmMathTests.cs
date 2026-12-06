using NUnit.Framework;
using SpellSimulator.Player;
using UnityEngine;

namespace SpellSimulator.Tests
{
    public class VrArmMathTests
    {
        [Test]
        public void Codo_ConservaLasLongitudesYSeDoblaHaciaAbajo()
        {
            Vector3 wrist = Vector3.forward * 0.4f;
            Vector3 elbow = VrArmMath.Elbow(Vector3.zero, wrist, Vector3.down, Vector3.forward,
                0.25f, 0.27f, out Vector3 normal);
            Assert.That(elbow.magnitude, Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(Vector3.Distance(elbow, wrist), Is.EqualTo(0.27f).Within(0.0001f));
            Assert.Less(elbow.y, 0f);
            Assert.That(normal, Is.EqualTo(Vector3.left));
        }

        [Test]
        public void Codo_SeAlineaConLaMunecaCuandoElMandoQuedaLejos()
        {
            Vector3 wrist = Vector3.forward * 0.7f;
            Vector3 elbow = VrArmMath.Elbow(Vector3.zero, wrist, Vector3.forward, Vector3.forward,
                0.25f, 0.25f, out Vector3 normal);
            Assert.That(elbow, Is.EqualTo(wrist * 0.5f));
            Assert.That(normal.sqrMagnitude, Is.EqualTo(1f).Within(0.0001f));
        }
    }
}

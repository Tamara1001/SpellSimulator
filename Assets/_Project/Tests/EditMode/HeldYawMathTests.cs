using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    public class HeldYawMathTests
    {
        [Test]
        public void SoloGiraSobreLaVertical_ComoElBrushbuddyAgarrado()
        {
            Assert.IsTrue(HeldYawMath.IsYawOnly(RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ));
            Assert.IsFalse(HeldYawMath.IsYawOnly(RigidbodyConstraints.FreezeRotation), "todo congelado: no gira");
            Assert.IsFalse(HeldYawMath.IsYawOnly(RigidbodyConstraints.None), "libre: rota como los demás objetos");
            Assert.IsTrue(HeldYawMath.IsYawOnly(RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ | RigidbodyConstraints.FreezePositionY));
        }

        [Test]
        public void Rumbo_DeLaMira()
        {
            Assert.IsTrue(HeldYawMath.Heading(Vector3.forward, out float a)); Assert.AreEqual(0f, a, 1e-3f);
            Assert.IsTrue(HeldYawMath.Heading(Vector3.right, out float b)); Assert.AreEqual(90f, b, 1e-3f);
            Assert.IsTrue(HeldYawMath.Heading(new Vector3(0f, -0.5f, -1f), out float c)); Assert.AreEqual(180f, Mathf.Abs(c), 1e-3f);
            Assert.IsFalse(HeldYawMath.Heading(Vector3.down, out _), "mirando derecho abajo no hay rumbo: se queda el último");
        }

        [Test]
        public void Muñeca_GirarALaDerecha_LoGiraALaDerecha()
        {
            Quaternion hand = Quaternion.LookRotation(new Vector3(0f, -0.3f, 1f));
            Assert.IsTrue(HeldYawMath.WristRoll(hand, out float r0));
            Assert.AreEqual(0f, r0, 1e-3f, "la mano derecha, sin girar");
            // Girar la muñeca a la derecha (en el sentido del reloj, visto desde atrás de la mano): el arriba va hacia la derecha.
            Quaternion right = hand * Quaternion.AngleAxis(-30f, Vector3.forward);
            Assert.IsTrue(HeldYawMath.WristRoll(right, out float r1));
            float yaw = HeldYawMath.RollToYaw(Mathf.DeltaAngle(r0, r1));
            Assert.AreEqual(30f, yaw, 1e-2f, "+30° de rumbo = a la derecha visto desde arriba");
            Assert.AreEqual(90f, (Quaternion.AngleAxis(90f, Vector3.up) * Vector3.forward).x * 90f, 1e-3f, "rumbo positivo gira +Z hacia +X");
            Assert.IsFalse(HeldYawMath.WristRoll(Quaternion.LookRotation(Vector3.down, Vector3.forward), out _), "apuntando abajo: sin muñeca");
        }

        [Test]
        public void VelocidadAngular_CaminoCorto_ConTope()
        {
            Assert.AreEqual(Mathf.Deg2Rad * 20f * 12f, HeldYawMath.AngularSpeed(350f, 10f, 12f, 99f), 1e-4f, "de 350 a 10: +20, no −340");
            Assert.AreEqual(-5f, HeldYawMath.AngularSpeed(0f, -170f, 12f, 5f), 1e-4f, "con tope");
            Assert.AreEqual(0f, HeldYawMath.AngularSpeed(45f, 405f, 12f, 5f), 1e-4f, "ya está");
        }
    }
}

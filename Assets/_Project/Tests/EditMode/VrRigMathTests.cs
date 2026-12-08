using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>[VR] Giro alrededor de la cabeza sin hundirse y aparicion con la cabeza en el punto pedido.</summary>
    public class VrRigMathTests
    {
        [Test]
        public void RotateAroundHead_KeepsHeight_AndMatchesQuaternion()
        {
            var body = new Vector3(2f, 7.3f, -1f);
            var head = new Vector3(2.4f, 9f, -0.5f);
            Vector3 r = VrRigMath.RotateAroundHead(body, head, 45f);
            Assert.AreEqual(body.y, r.y, 1e-6f);
            Vector3 expected = head + Quaternion.AngleAxis(45f, Vector3.up) * (new Vector3(body.x, head.y, body.z) - head);
            Assert.AreEqual(expected.x, r.x, 1e-4f);
            Assert.AreEqual(expected.z, r.z, 1e-4f);
        }

        [Test]
        public void RotateAroundHead_KeepsDistanceToHead_AndFullTurnIsIdentity()
        {
            var body = new Vector3(1f, 3f, 1f);
            var head = new Vector3(1.3f, 4f, 0.8f);
            Vector3 r = VrRigMath.RotateAroundHead(body, head, 90f);
            Assert.AreEqual(new Vector2(body.x - head.x, body.z - head.z).magnitude, new Vector2(r.x - head.x, r.z - head.z).magnitude, 1e-4f);
            Vector3 full = VrRigMath.RotateAroundHead(body, head, 360f);
            Assert.AreEqual(body.x, full.x, 1e-4f);
            Assert.AreEqual(body.z, full.z, 1e-4f);
        }

        [Test]
        public void GroundLift_NeverLowersTheBody()
        {
            // El piso toco a 1 m desde un origen en y=11: esfera de pies (r 0,3) y pies a 1 m bajo el centro.
            float min = VrRigMath.CenterYFromSphereHit(11f, 1f, 1f, 0.3f);
            Assert.AreEqual(10f + 1f - 0.3f + VrRigMath.GroundSkin, min, 1e-5f);
            Assert.AreEqual(20f, VrRigMath.LiftAbove(20f, min), 1e-6f); // ya estaba alto: no baja
            Assert.AreEqual(min, VrRigMath.LiftAbove(5f, min), 1e-6f);  // hundido: sube
        }

        [Test]
        public void PlaceHeadAt_PutsTheHeadOnTheSpawnPoint()
        {
            var target = new Vector3(10f, 4f, -6f);
            var body = new Vector3(0f, 0f, 0f);
            var head = new Vector3(0.8f, 1.7f, -0.5f); // el jugador camino 80 cm en la habitacion
            Vector3 placed = VrRigMath.PlaceHeadAt(target, body, head);
            Assert.AreEqual(target.y, placed.y, 1e-6f);
            Vector3 newHead = head + (placed - body); // la cabeza se mueve igual que el cuerpo
            Assert.AreEqual(0f, VrRigMath.HeadError(target, newHead), 1e-5f);
        }

        [Test]
        public void TurnInPlace_KeepsTheHead_AndNeverMovesTheBody()
        {
            // KI-189: cabeza a 1 m del pivote del cuerpo; girar 45° corre solo el rig y la cabeza no se mueve.
            var root = new Vector3(2f, 0f, 3f);
            var head = new Vector3(3f, 1.7f, 3f);
            foreach (float deg in new[] { 45f, -45f, 90f, 7f })
            {
                Vector3 shift = VrRigMath.TurnInPlaceRigShift(root, head, deg);
                Vector3 rotated = root + Quaternion.AngleAxis(deg, Vector3.up) * (head - root);
                Assert.AreEqual(0f, shift.y, 1e-6f);
                Assert.AreEqual(0f, VrRigMath.HeadError(head, rotated + shift), 1e-5f, deg.ToString());
            }
            Assert.AreEqual(Vector3.zero, VrRigMath.TurnInPlaceRigShift(root, root + Vector3.up * 1.7f, 45f)); // cabeza sobre el cuerpo: nada que correr
        }

        [Test]
        public void TrackingJump_IsARecenter_NotARealHeadMove()
        {
            // KI-190: de un cuadro al otro una cabeza se mueve centimetros; un recentrado la corre de golpe (la altura no cuenta).
            var a = new Vector3(0.3f, 1.6f, -0.2f);
            Assert.IsFalse(VrRigMath.IsTrackingJump(a, a + new Vector3(0.03f, 0.4f, 0.02f)));
            Assert.IsTrue(VrRigMath.IsTrackingJump(a, new Vector3(0f, 1.6f, 0f) + new Vector3(-0.1f, 0f, 0.2f)));
            Assert.IsTrue(VrRigMath.IsTrackingJump(a, a + new Vector3(VrRigMath.TrackingJump + 0.01f, 0f, 0f)));
        }

        [Test]
        public void HeadPullBack_OnlyWhenAWallIsBetweenBodyAndHead()
        {
            // Cabeza a 0,9 m del cuerpo: sin pared o con la pared mas lejos, nada; con la esfera chocando a 0,4 m, se la trae 0,5 m.
            Assert.AreEqual(0f, VrRigMath.HeadPullBack(0.9f, float.PositiveInfinity), 1e-6f);
            Assert.AreEqual(0f, VrRigMath.HeadPullBack(0.9f, 1.2f), 1e-6f);
            Assert.AreEqual(0.5f, VrRigMath.HeadPullBack(0.9f, 0.4f), 1e-5f);
            Assert.AreEqual(0.9f, VrRigMath.HeadPullBack(0.9f, -0.1f), 1e-5f);
        }

        [Test]
        public void RigShiftToHead_CentersTheHeadWithoutMovingTheBody()
        {
            // KI-168: cabeza a 1,4 m del centro del area de juego en el balcon: se corre el rig, el cuerpo queda en el punto.
            var target = new Vector3(0f, 16.7f, 6.6f);
            var head = new Vector3(0f, 18.4f, 5.2f);
            Vector3 shift = VrRigMath.RigShiftToHead(target, head);
            Assert.AreEqual(0f, shift.y, 1e-6f);
            Assert.AreEqual(0f, VrRigMath.HeadError(target, head + shift), 1e-5f);
        }
    }
}

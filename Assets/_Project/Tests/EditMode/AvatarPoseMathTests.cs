using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    public class AvatarPoseMathTests
    {
        [Test]
        public void PlantarPie_ConservaLongitudesYDoblaHaciaAdelante()
        {
            var target = new Vector3(0.07f, -0.61f, 0.14f);
            AvatarPoseMath.SolveLeg(Vector3.zero, target, Vector3.forward, 0.39f, 0.33f, out var knee, out var ankle);
            Assert.That(Vector3.Distance(ankle, target), Is.LessThan(0.0001f));
            Assert.That(knee.magnitude, Is.EqualTo(0.39f).Within(0.0001f));
            Assert.That(Vector3.Distance(knee, ankle), Is.EqualTo(0.33f).Within(0.0001f));

            Vector3 direction = target.normalized;
            Vector3 projected = Vector3.Project(knee, direction);
            Assert.That(Vector3.Dot(knee - projected, Vector3.forward), Is.GreaterThan(0.1f));
        }

        [Test]
        public void PlantarPie_LimitaAlcanceYSigueSiLaDireccionCoincideConElPolo()
        {
            AvatarPoseMath.SolveLeg(Vector3.zero, Vector3.forward * 10f, Vector3.forward, 0.39f, 0.33f,
                out var knee, out var ankle);
            Assert.That(ankle.magnitude, Is.EqualTo(0.719f).Within(0.0001f));
            Assert.That(knee.magnitude, Is.EqualTo(0.39f).Within(0.0001f));
            Assert.That(Vector3.Distance(knee, ankle), Is.EqualTo(0.33f).Within(0.0001f));
        }

        [Test]
        public void Paso_ApoyaEnLosExtremosYLevantaEnElMedio()
        {
            Vector3 from = Vector3.zero;
            var to = new Vector3(0f, 0.12f, 0.4f);
            Assert.That(AvatarPoseMath.Swing(from, to, 0f, 0.15f), Is.EqualTo(from));
            Assert.That(AvatarPoseMath.Swing(from, to, 1f, 0.15f), Is.EqualTo(to));
            Assert.That(AvatarPoseMath.Swing(from, to, 0.5f, 0.15f).y, Is.EqualTo(0.21f).Within(0.0001f));
            Assert.That(Vector3.Distance(AvatarPoseMath.Swing(from, to, 0.01f, 0.15f), from), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(AvatarPoseMath.Swing(from, to, 0.99f, 0.15f), to), Is.LessThan(0.001f));
        }

        [TestCase(4.2f)]
        [TestCase(7.4f)]
        public void Paso_AterrizaPorDelanteDeLaPosicionFutura(float speed)
        {
            const float reach = 0.44f;
            var velocity = new Vector3(-0.6f, 0f, 0.8f) * speed;
            float duration = AvatarPoseMath.StepDuration(speed, 0.3f, 0f, reach);
            Vector3 lead = AvatarPoseMath.StepLead(velocity, duration, reach);
            Vector3 atLanding = lead - velocity * duration;
            Assert.That(Vector3.Dot(atLanding, velocity.normalized), Is.GreaterThan(0.15f));
            Assert.That(atLanding.magnitude, Is.LessThan(reach));
            Assert.That(Vector3.Cross(velocity, atLanding).magnitude, Is.LessThan(0.0001f));
        }

        [Test]
        public void Paso_SeAcortaCuandoElPieDeApoyoQuedaAtras()
        {
            const float speed = 4.2f;
            const float reach = 0.44f;
            float steady = AvatarPoseMath.StepDuration(speed, 0.3f, 0f, reach);
            float starting = AvatarPoseMath.StepDuration(speed, -0.12f, 0f, reach);
            float afterTurn = AvatarPoseMath.StepDuration(speed, -0.12f, 0.20f * 0.20f, reach);
            Assert.That(starting, Is.LessThan(steady));
            Assert.That(speed * starting + 0.12f, Is.EqualTo(reach).Within(0.0001f));
            Assert.That(afterTurn, Is.LessThan(starting));
        }

        [Test]
        public void Apoyo_BajarPelvisAlcanzaElPieQueQuedoDeLado()
        {
            var hipFromAnkle = new Vector3(0.45f, 0.85f, 0.1f);
            const float reach = 0.96f;
            float drop = AvatarPoseMath.SupportDrop(hipFromAnkle, reach);
            Assert.That(drop, Is.GreaterThan(0f));
            Assert.That((hipFromAnkle - Vector3.up * drop).magnitude, Is.EqualTo(reach).Within(0.0001f));
            Assert.That(AvatarPoseMath.SupportDrop(new Vector3(0f, 0.85f, 0f), reach), Is.Zero);
        }

        [Test]
        public void Brazos_AcompananLaPiernaOpuestaYReducenElBalanceoLateral()
        {
            float leftFootForward = AvatarPoseMath.ArmSwing(0.25f, 2f, 2f, 1.35f);
            float rightFootForward = AvatarPoseMath.ArmSwing(-0.25f, 2f, 2f, 1.35f);
            Assert.That(leftFootForward, Is.LessThan(0f));
            Assert.That(rightFootForward, Is.EqualTo(-leftFootForward));
            Assert.That(AvatarPoseMath.ArmSwing(0.25f, 0f, 2f, 1.35f), Is.Zero);
        }

        [Test]
        public void Torso_SeInclinaEnLaDireccionDeViaje()
        {
            Vector3 right = AvatarPoseMath.ChestMotion(Vector3.right * 3f, 0f, 0f) * Vector3.up;
            Vector3 back = AvatarPoseMath.ChestMotion(Vector3.back * 3f, 0f, 0f) * Vector3.up;
            Assert.That(right.x, Is.GreaterThan(0.05f));
            Assert.That(back.z, Is.LessThan(-0.05f));
            Assert.That(AvatarPoseMath.ChestMotion(Vector3.zero, 0f, 0f), Is.EqualTo(Quaternion.identity));
        }

        [Test]
        public void Cabeza_SigueDireccionAunqueLaCamaraTengaRoll()
        {
            Quaternion plain = Quaternion.Euler(-18f, 36f, 0f);
            Quaternion rolled = plain * Quaternion.AngleAxis(42f, Vector3.forward);
            Quaternion aim = AvatarPoseMath.HeadAim(rolled * Vector3.forward);
            Assert.That(Quaternion.Angle(aim, plain), Is.LessThan(0.05f));
        }
    }
}

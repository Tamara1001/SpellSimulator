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

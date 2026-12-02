using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Core;

namespace SpellSimulator.Tests
{
    public class HandMotionTests
    {
        [Test]
        public void MovimientoConstante_DaLaVelocidad()
        {
            var m = new HandMotion();
            for (int i = 0; i <= 10; i++) m.Record(new Vector3(i * 0.02f, 0, 0), Quaternion.identity, i * 0.01f);
            Assert.AreEqual(2f, m.Velocity().x, 0.01f);
        }

        [Test]
        public void ManoQueFrena_ConservaElPico()
        {
            var m = new HandMotion();
            float t = 0, x = 0;
            for (int i = 0; i < 8; i++) { t += 0.01f; x += 0.03f; m.Record(new Vector3(x, 0, 0), Quaternion.identity, t); }
            for (int i = 0; i < 2; i++) { t += 0.01f; m.Record(new Vector3(x, 0, 0), Quaternion.identity, t); }
            Assert.Greater(m.Velocity().x, 1.5f);
        }

        [Test]
        public void SinMuestras_CeroYSaltoAtrasLimpia()
        {
            var m = new HandMotion();
            Assert.AreEqual(Vector3.zero, m.Velocity());
            m.Record(Vector3.zero, Quaternion.identity, 5f);
            m.Record(Vector3.right, Quaternion.identity, 5.01f);
            m.Record(Vector3.zero, Quaternion.identity, 1f); // reinicio del reloj
            Assert.AreEqual(Vector3.zero, m.Velocity());
        }

        [Test]
        public void Giro_DaVelocidadAngular()
        {
            var m = new HandMotion();
            for (int i = 0; i <= 10; i++) m.Record(Vector3.zero, Quaternion.Euler(0, i * 9f, 0), i * 0.01f); // 900 grados/s
            Assert.AreEqual(900f * Mathf.Deg2Rad, m.AngularVelocity().y, 0.2f);
        }

        [Test]
        public void Decide_UmbralesDeSoltar()
        {
            Assert.AreEqual(ThrowMath.Outcome.Throw, ThrowMath.Decide(2f, 1f, 0.25f));
            Assert.AreEqual(ThrowMath.Outcome.Drop, ThrowMath.Decide(0.5f, 1f, 0.25f));
            Assert.AreEqual(ThrowMath.Outcome.Pin, ThrowMath.Decide(0.1f, 1f, 0.25f));
        }
    }
}

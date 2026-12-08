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
        public void GiroDeMuneca_SumaVelocidadAlObjetoLejano()
        {
            Vector3 v = ThrowMath.GrabPointVelocity(Vector3.zero, new Vector3(0, 5f, 0), new Vector3(0, 0, 3f));
            Assert.AreEqual(5f, v.x, 0.001f); // brazo recortado a 1 m
        }

        [Test]
        public void Lanzamiento_LoPesadoSaleMasLentoYHayTope()
        {
            Vector3 v = Vector3.forward * 5f;
            Assert.Less(ThrowMath.Launch(v, 1.3f, 30f).z, ThrowMath.Launch(v, 1.3f, 1f).z);
            Assert.AreEqual(ThrowMath.MaxThrowSpeed, ThrowMath.Launch(Vector3.forward * 100f, 1.3f, 1f).z, 0.001f);
        }

        [Test]
        public void Punta_AtravesarElPapelSigueEnContactoYSeCorrige()
        {
            Assert.IsTrue(TipContactMath.Touches(-0.08f, true));
            Assert.IsFalse(TipContactMath.Touches(0.01f, false));
            Assert.IsTrue(TipContactMath.Touches(0.01f, true));
            Assert.AreEqual(0.081f, TipContactMath.PushOut(-0.08f), 0.0001f);
            Assert.AreEqual(0f, TipContactMath.PushOut(0.01f));
        }

        [Test]
        public void GiroDelJugador_NoEsMovimientoDeLaMano()
        {
            // Giro por pasos de 45° con la mano quieta respecto del jugador: en el mundo la mano salta ~0,4 m en un cuadro.
            var rig = new GameObject("RigPrueba").transform;
            var hand = new GameObject("ManoPrueba").transform;
            try
            {
                hand.SetParent(rig, false);
                hand.localPosition = new Vector3(0.3f, 1.2f, 0.4f);
                var m = new HandMotion();
                for (int i = 0; i <= 10; i++)
                {
                    if (i == 6) rig.rotation = Quaternion.Euler(0f, 45f, 0f);
                    m.RecordIn(rig, hand.position, hand.rotation, i * 0.011f);
                }
                Assert.Less(m.VelocityIn(rig).magnitude, 0.01f, "el giro no cuenta como tiro");
                Assert.Less(m.AngularVelocityIn(rig).magnitude, 0.01f);
            }
            finally { Object.DestroyImmediate(rig.gameObject); }
        }

        [Test]
        public void ManoQueSeMueve_EnEjesDelMundoDelJugadorGirado()
        {
            var rig = new GameObject("RigPrueba").transform;
            var hand = new GameObject("ManoPrueba").transform;
            try
            {
                hand.SetParent(rig, false);
                rig.rotation = Quaternion.Euler(0f, 90f, 0f); // el jugador mira a +x
                var m = new HandMotion();
                for (int i = 0; i <= 10; i++)
                {
                    hand.localPosition = new Vector3(0f, 1f, i * 0.03f); // hacia adelante del jugador, 3 m/s
                    m.RecordIn(rig, hand.position, hand.rotation, i * 0.01f);
                }
                Vector3 v = m.VelocityIn(rig);
                Assert.AreEqual(3f, v.x, 0.05f);
                Assert.AreEqual(0f, v.z, 0.05f);
            }
            finally { Object.DestroyImmediate(rig.gameObject); }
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

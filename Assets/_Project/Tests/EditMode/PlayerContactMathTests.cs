using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Net;

namespace SpellSimulator.Tests
{
    public class PlayerContactMathTests
    {
        private static readonly Vector3 Root = new Vector3(2f, 1f, -3f);

        [Test]
        public void Capsula_AdentroAfueraYAltura()
        {
            Assert.Less(PlayerContactMath.CapsuleDistance(Root, Root), 0f, "el centro está adentro");
            Assert.Less(PlayerContactMath.CapsuleDistance(Root + new Vector3(0.2f, 0.6f, 0f), Root), 0f, "a la altura del pecho, cerca del eje");
            Assert.Greater(PlayerContactMath.CapsuleDistance(Root + new Vector3(0.5f, 0f, 0f), Root), 0f, "a medio metro del eje está afuera");
            Assert.Greater(PlayerContactMath.CapsuleDistance(Root + Vector3.up * 1.2f, Root), 0f, "por encima de la cabeza está afuera");
            Assert.IsTrue(PlayerContactMath.HandTouches(Root + new Vector3(0.34f, 0f, 0f), Root, 0.04f), "rozando con margen cuenta");
        }

        [Test]
        public void Manotazo_UmbralYTope()
        {
            Assert.AreEqual(0f, PlayerContactMath.SlapStrength(PlayerContactMath.SlapMinSpeed - 0.1f));
            Assert.AreEqual(0.25f, PlayerContactMath.SlapStrength(PlayerContactMath.SlapMinSpeed), 1e-4f);
            Assert.AreEqual(1f, PlayerContactMath.SlapStrength(20f), 1e-4f);
            Assert.AreEqual(Vector3.zero, PlayerContactMath.SlapPush(Vector3.forward * 1f), "tocarse despacio no empuja");
            Vector3 push = PlayerContactMath.SlapPush(Vector3.right * 20f);
            Assert.AreEqual(PlayerContactMath.SlapMaxPush, push.magnitude, 1e-3f);
            Assert.Greater(push.x, 0f, "empuja hacia donde iba la mano");
            Assert.Greater(push.y, 0f, "con un poco hacia arriba");
            Assert.AreEqual(0f, PlayerContactMath.SlapDamage(PlayerContactMath.SlapMinSpeed), 1e-4f, "el manotazo flojo no lastima");
            Assert.AreEqual(PlayerContactMath.SlapMaxDamage, PlayerContactMath.SlapDamage(30f), 1e-3f);
        }

        [Test]
        public void Objeto_EmpujeProporcionalConTope()
        {
            Assert.AreEqual(Vector3.zero, PlayerContactMath.ObjectPush(Vector3.forward * 1f, 10f), "lento no empuja");
            float light = PlayerContactMath.ObjectPush(Vector3.forward * 8f, 1f).magnitude;
            float heavy = PlayerContactMath.ObjectPush(Vector3.forward * 8f, 10f).magnitude;
            Assert.Greater(heavy, light, "más masa, más empuje");
            Assert.AreEqual(PlayerContactMath.ObjectMaxPush, PlayerContactMath.ObjectPush(Vector3.forward * 30f, 50f).magnitude, 1e-3f);
            Assert.AreEqual(Vector3.up, PlayerContactMath.Direction(Vector3.down * 5f), "cayendo recto: hacia arriba");
        }

        [Test]
        public void Enfriamiento_PorParYClaves()
        {
            Assert.IsTrue(PlayerContactMath.PairReady(-1f, 0f), "nunca golpeó");
            Assert.IsFalse(PlayerContactMath.PairReady(1f, 1f + PlayerContactMath.PairCooldown * 0.5f));
            Assert.IsTrue(PlayerContactMath.PairReady(1f, 1f + PlayerContactMath.PairCooldown * 1.01f));
            Assert.AreNotEqual(PlayerContactMath.PairKey(1, 2), PlayerContactMath.PairKey(2, 1), "el par tiene orden");
        }

        [Test]
        public void VelocidadDeLaMano_Suavizada()
        {
            Vector3 v = PlayerContactMath.SmoothVelocity(Vector3.zero, Vector3.zero, Vector3.right * 0.1f, 0.02f, 1000f);
            Assert.AreEqual(5f, v.x, 1e-2f, "con suavizado casi nulo da la velocidad cruda");
            Assert.AreEqual(Vector3.one, PlayerContactMath.SmoothVelocity(Vector3.one, Vector3.zero, Vector3.right, 0f, 30f), "sin tiempo no cambia");
        }
    }
}

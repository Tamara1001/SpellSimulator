using NUnit.Framework;
using SpellSimulator.World;
using SpellSimulator.World.Map;
using UnityEngine;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>pisos24 (Tamara): la puerta de la bajada del piso de dibujo se destraba solo con un golpe fuerte de la piedra.</summary>
    public class StoneDoorRulesTests
    {
        [Test]
        public void Umbral_SoloLaPiedraFuerteSueltaLaTraba()
        {
            // La piedra mas chica del atril 7 (25 kg) tirada a 3 m/s: ~40 N·s.
            Assert.IsTrue(StoneDoorRules.Breaks(40f, 3f, 25f, false));
            Assert.IsFalse(StoneDoorRules.Breaks(StoneDoorRules.BreakImpulse - 1f, 3f, 25f, false), "golpe flojo");
            Assert.IsFalse(StoneDoorRules.Breaks(80f, 1f, 200f, false), "piedra grande arrimada despacio");
            Assert.IsFalse(StoneDoorRules.Breaks(60f, 10f, 6f, false), "una caja chica (6 kg) no, por fuerte que vaya");
            Assert.IsFalse(StoneDoorRules.Breaks(500f, 5f, 80f, true), "la mano (cinematica) no");
            Assert.IsTrue(StoneDoorRules.Breaks(StoneDoorRules.BreakImpulse, StoneDoorRules.BreakSpeed, StoneDoorRules.StoneMinMass, false), "en el umbral justo");
            Assert.Less(StoneDoorRules.StoneMinMass, 25f, "la piedra mas chica del atril 7 alcanza");
        }

        [Test]
        public void Limites_TrabadaApenasSeMueve_SueltaSeAbre()
        {
            Assert.That(StoneDoorRules.Limit(true), Is.InRange(1f, 5f), "trabada: se mueve un poquito");
            Assert.GreaterOrEqual(StoneDoorRules.Limit(false), 90f, "suelta: se abre del todo");
            Assert.Less(StoneDoorRules.RestOpen, StoneDoorRules.OpenLimit);
            Assert.AreEqual(-1f, StoneDoorRules.KickSign(0.5f), "golpe desde el frente: se aleja hacia atras");
            Assert.AreEqual(1f, StoneDoorRules.KickSign(-0.5f));
        }

        [Test]
        public void Puerta_TrabaYRearme()
        {
            var go = new GameObject("StoneDoorTest");
            GameObject boltGo = null;
            try
            {
                go.AddComponent<Rigidbody>();
                go.AddComponent<HingeJoint>().axis = Vector3.up;
                boltGo = new GameObject("Bolt");
                boltGo.transform.SetParent(go.transform, false);
                boltGo.transform.localPosition = new Vector3(-1f, 1f, -0.1f);
                boltGo.AddComponent<BoxCollider>();
                var door = go.AddComponent<StoneDoor>();
                door.Configure(boltGo.transform);

                Assert.IsFalse(door.Hit(10f, 3f, 25f, false, go.transform.position + Vector3.forward), "golpe flojo: sigue trabada");
                Assert.IsTrue(door.Latched);
                Assert.AreEqual(StoneDoorRules.LatchedPlay, door.Limit, 1e-3f);
                Assert.IsTrue(door.Hit(45f, 3f, 25f, false, go.transform.position + Vector3.forward));
                Assert.IsFalse(door.Latched);
                Assert.AreEqual(StoneDoorRules.OpenLimit, door.Limit, 1e-3f);
                Assert.AreNotEqual(go.transform, boltGo.transform.parent, "el pasador se suelta de la hoja");
                Assert.IsFalse(boltGo.GetComponent<Rigidbody>().isKinematic, "y cae con fisica");
                Assert.AreEqual(1, door.Releases);

                door.Rearm();
                Assert.IsTrue(door.Latched);
                Assert.AreEqual(StoneDoorRules.LatchedPlay, door.Limit, 1e-3f);
                Assert.AreEqual(go.transform, boltGo.transform.parent, "el pasador vuelve a su lugar");
                Assert.IsTrue(boltGo.GetComponent<Rigidbody>().isKinematic);

                door.ReleaseOpen();
                Assert.IsFalse(door.Latched);
                Assert.Greater(Quaternion.Angle(Quaternion.identity, go.transform.rotation), 80f, "fuera del tutorial queda abierta");
            }
            finally
            {
                Object.DestroyImmediate(go);
                if (boltGo != null) Object.DestroyImmediate(boltGo);   // suelto queda en la raiz
            }
        }
    }
}

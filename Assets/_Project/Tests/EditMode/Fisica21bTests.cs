using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>fisica21b (KI-204): la junta del rotor del molino gira sobre su eje, no alrededor de un punto corrido.</summary>
    public class Fisica21bTests
    {
        private GameObject go;

        [TearDown]
        public void TearDown()
        {
            if (go != null) Object.DestroyImmediate(go);
        }

        private ConfigurableJoint Rotor(Vector3 at, Vector3 anchor)
        {
            go = new GameObject("Fisica21b_Rotor");
            go.transform.position = at;
            go.AddComponent<Rigidbody>();
            var j = go.AddComponent<ConfigurableJoint>();
            j.anchor = anchor;
            return j;
        }

        [Test]
        public void CenterAxle_AnclaCorrida_LaPoneEnElEjeYFijaElPuntoDelMundo()
        {
            var at = new Vector3(22.7f, 2.3f, -29.4f);
            var j = Rotor(at, new Vector3(0f, 0.9027827f, 0f));
            Assert.IsTrue(Windmill.CenterAxle(j, at));
            Assert.That(j.anchor.magnitude, Is.LessThan(1e-5f));
            Assert.IsFalse(j.autoConfigureConnectedAnchor);
            Assert.That((j.connectedAnchor - at).magnitude, Is.LessThan(1e-4f), "sin cuerpo conectado el ancla conectada va en mundo, en el cubo");
        }

        [Test]
        public void CenterAxle_AnclaYaEnElEje_NoTocaNada()
        {
            var j = Rotor(Vector3.one, Vector3.zero);
            j.autoConfigureConnectedAnchor = true;
            Assert.IsFalse(Windmill.CenterAxle(j, Vector3.one));
            Assert.IsTrue(j.autoConfigureConnectedAnchor);
        }

        [Test]
        public void CenterAxle_SinJunta_NoFalla()
        {
            Assert.IsFalse(Windmill.CenterAxle(null, Vector3.zero));
        }
    }
}

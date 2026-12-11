using NUnit.Framework;
using SpellSimulator.Player;
using UnityEngine;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>colgantes30: lo que cuelga de una joint se agarra del punto tocado (ObjectMover.IsSwing) y nunca va a la mano.</summary>
    public class SwingGrabTests
    {
        private GameObject go;

        [TearDown]
        public void TearDown()
        {
            if (go != null) Object.DestroyImmediate(go);
        }

        [Test]
        public void IsSwing_CuerpoDinamicoConJoint()
        {
            go = new GameObject("dummy");
            var rb = go.AddComponent<Rigidbody>();
            Assert.IsFalse(ObjectMover.IsSwing(rb), "sin joint no es colgante");
            go.AddComponent<HingeJoint>();
            Assert.IsTrue(ObjectMover.IsSwing(rb));
            Assert.IsTrue(ObjectMover.PrefersRemote(rb), "no va a la mano: la sacaria de su joint");
            rb.isKinematic = true;
            Assert.IsFalse(ObjectMover.IsSwing(rb), "un cinematico no cuelga de nada");
        }

        [Test]
        public void IsSwing_NullEsFalso() => Assert.IsFalse(ObjectMover.IsSwing(null));
    }
}

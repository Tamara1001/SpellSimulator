using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    public class RemoteGaitMathTests
    {
        [Test]
        public void GaitWeight_StandingAndWalking()
        {
            Assert.AreEqual(0f, RemoteGaitMath.GaitWeight(0f), 1e-5f);
            Assert.AreEqual(0f, RemoteGaitMath.GaitWeight(RemoteGaitMath.WalkStart * 0.5f), 1e-5f);
            Assert.AreEqual(1f, RemoteGaitMath.GaitWeight(3f), 1e-5f);
        }

        [Test]
        public void Phase_OneCycleIsTwoStrides()
        {
            float stride = 0.6f;
            // recorrer dos pasos (1,2 m) da una vuelta completa del ciclo
            float phase = 0f;
            for (int i = 0; i < 100; i++) phase = RemoteGaitMath.AdvancePhase(phase, 1.2f, 0.01f, stride);
            Assert.AreEqual(0f, Mathf.Min(phase, 2f * Mathf.PI - phase), 1e-3f);
            Assert.AreEqual(0.5f, RemoteGaitMath.AdvancePhase(0.5f, 1f, 0f, stride), 1e-6f, "sin tiempo no avanza");
        }

        [Test]
        public void Feet_AlternateAndLiftOnlyGoingForward()
        {
            RemoteGaitMath.FootOffset(Mathf.PI * 0.5f, 0, 1f, 0.8f, 0.1f, out float leftAlong, out float leftLift);
            RemoteGaitMath.FootOffset(Mathf.PI * 0.5f, 1, 1f, 0.8f, 0.1f, out float rightAlong, out float rightLift);
            Assert.AreEqual(0.4f, leftAlong, 1e-4f, "izquierdo adelante");
            Assert.AreEqual(-0.4f, rightAlong, 1e-4f, "derecho atras");
            Assert.AreEqual(0f, leftLift, 1e-4f);
            Assert.AreEqual(0f, rightLift, 1e-4f);
            RemoteGaitMath.FootOffset(0f, 0, 1f, 0.8f, 0.1f, out _, out float lifting);
            RemoteGaitMath.FootOffset(Mathf.PI, 0, 1f, 0.8f, 0.1f, out _, out float planted);
            Assert.AreEqual(0.1f, lifting, 1e-4f, "va hacia adelante: en el aire");
            Assert.AreEqual(0f, planted, 1e-4f, "va hacia atras: apoyado");
            RemoteGaitMath.FootOffset(1f, 0, 0f, 0.8f, 0.1f, out float still, out float noLift);
            Assert.AreEqual(0f, still); Assert.AreEqual(0f, noLift);
        }

        [Test]
        public void Hands_AssignedBySide()
        {
            Assert.IsTrue(RemoteGaitMath.MainIsRight(new Vector3(0.3f, 0, 0.3f), new Vector3(-0.3f, 0, 0.3f)));
            Assert.IsFalse(RemoteGaitMath.MainIsRight(new Vector3(-0.2f, 0, 0.3f), new Vector3(0.25f, 0, 0.3f)), "zurdo");
        }

        [Test]
        public void Velocity_IgnoresTeleportsAndHeight()
        {
            Vector3 v = RemoteGaitMath.SmoothVelocity(Vector3.zero, new Vector3(0.02f, 0.5f, 0f), 0.02f, 1000f);
            Assert.AreEqual(1f, v.x, 1e-3f);
            Assert.AreEqual(0f, v.y, 1e-6f, "subir o bajar no es caminar");
            Assert.AreEqual(Vector3.zero, RemoteGaitMath.SmoothVelocity(new Vector3(2f, 0f, 0f), new Vector3(5f, 0f, 0f), 0.02f, 15f));
        }
    }
}

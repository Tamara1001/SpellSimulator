using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Lab;

namespace SpellSimulator.Tests
{
    public class LabHandDragTests
    {
        [Test]
        public void RightAndUpIncrease_LeftAndDownDecrease()
        {
            Assert.Greater(LabHandDrag.ViewPlaneDelta(new Vector3(0.1f, 0f, 0f), Vector3.right, Vector3.up), 0f);
            Assert.Greater(LabHandDrag.ViewPlaneDelta(new Vector3(0f, 0.1f, 0f), Vector3.right, Vector3.up), 0f);
            Assert.Less(LabHandDrag.ViewPlaneDelta(new Vector3(-0.1f, 0f, 0f), Vector3.right, Vector3.up), 0f);
            Assert.Less(LabHandDrag.ViewPlaneDelta(new Vector3(0f, -0.1f, 0f), Vector3.right, Vector3.up), 0f);
            Assert.AreEqual(0.2f, LabHandDrag.ViewPlaneDelta(new Vector3(0.1f, 0.1f, 0.5f), Vector3.right, Vector3.up), 1e-5f);
        }

        [Test]
        public void ForwardMotionIsIgnored()
        {
            Assert.AreEqual(0f, LabHandDrag.ViewPlaneDelta(new Vector3(0f, 0f, 0.3f), Vector3.right, Vector3.up), 1e-6f);
        }

        [Test]
        public void FullRangeTravelCoversWholeRange()
        {
            float v = LabHandDrag.Value(0f, new Vector3(LabHandDrag.FullRangeMeters, 0f, 0f), Vector3.right, Vector3.up, 0f, 10f);
            Assert.AreEqual(10f, v, 1e-4f);
            float half = LabHandDrag.Value(0f, new Vector3(0f, LabHandDrag.FullRangeMeters * 0.5f, 0f), Vector3.right, Vector3.up, 0f, 10f);
            Assert.AreEqual(5f, half, 1e-4f);
        }

        [Test]
        public void ValueIsClamped()
        {
            Assert.AreEqual(10f, LabHandDrag.Value(9f, new Vector3(1f, 0f, 0f), Vector3.right, Vector3.up, 0f, 10f));
            Assert.AreEqual(0f, LabHandDrag.Value(1f, new Vector3(-1f, 0f, 0f), Vector3.right, Vector3.up, 0f, 10f));
        }

        [Test]
        public void RotatedView_UsesViewAxes()
        {
            // Mirando hacia +X: la derecha de la vista es -Z.
            Vector3 right = new Vector3(0f, 0f, -1f);
            Assert.Greater(LabHandDrag.ViewPlaneDelta(new Vector3(0f, 0f, -0.1f), right, Vector3.up), 0f);
        }

        // KI-175: perillas con la muñeca.
        [Test]
        public void Twist_ClockwiseRaises_FullRangeIsComfortable()
        {
            // Horario visto desde atras del mando = roll negativo; con el eje de la pieza mirando hacia quien la gira (-1), sube.
            Assert.AreEqual(10f, LabHandDrag.TwistValue(0f, -LabHandDrag.FullRangeDegrees, -1f, 0f, 10f), 1e-4f);
            Assert.AreEqual(5f, LabHandDrag.TwistValue(0f, -LabHandDrag.FullRangeDegrees * 0.5f, -1f, 0f, 10f), 1e-4f);
            Assert.AreEqual(0f, LabHandDrag.TwistValue(5f, LabHandDrag.FullRangeDegrees, -1f, 0f, 10f), 1e-4f);
            // Todo el rango con menos de media vuelta de muñeca (antes: 0,28 m de mano, ~2 m en el visor).
            Assert.LessOrEqual(LabHandDrag.FullRangeDegrees, 180f);
        }

        [Test]
        public void Twist_FollowsVisibleSideOfKnob()
        {
            Vector3 ray = Vector3.forward;
            Assert.AreEqual(1f, LabHandDrag.VisualSign(Vector3.forward, ray));
            Assert.AreEqual(-1f, LabHandDrag.VisualSign(Vector3.back, ray));
            // Pieza al reves (eje con el rayo): el mismo giro horario baja (asi la pieza sigue girando hacia donde gira la mano).
            Assert.Less(LabHandDrag.TwistValue(5f, -30f, 1f, 0f, 10f), 5f);
            Assert.AreEqual(5f, LabHandDrag.TwistValue(5f, 0f, 1f, 0f, 10f), 1e-6f);
        }
    }
}

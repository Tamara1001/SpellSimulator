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
    }
}

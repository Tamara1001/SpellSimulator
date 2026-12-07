using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Reactions;

namespace SpellSimulator.Tests
{
    /// <summary>Fisica por elemento (FISICAS_PLAN F1): cuentas puras.</summary>
    public class ElementPhysicsMathTests
    {
        [Test]
        public void WaterMassScale_LeavesLightBodiesAndDampsHeavyOnes()
        {
            Assert.AreEqual(1f, ElementPhysicsMath.WaterMassScale(5f), 1e-5f);
            Assert.AreEqual(1f, ElementPhysicsMath.WaterMassScale(ElementPhysicsMath.WaterHeavyMass), 1e-5f);
            Assert.AreEqual(0.25f, ElementPhysicsMath.WaterMassScale(60f), 1e-4f);
            Assert.Less(ElementPhysicsMath.WaterMassScale(100f), 0.1f);
        }

        [Test]
        public void WindTorque_IsZeroWithoutWind_OrGain()
        {
            Assert.AreEqual(Vector3.zero, ElementPhysicsMath.WindTorque(Vector3.zero, 1f, 1f, 1f, 0.5f));
            Assert.AreEqual(Vector3.zero, ElementPhysicsMath.WindTorque(Vector3.right, 1f, 1f, 0f, 0.5f));
            Assert.AreEqual(Vector3.zero, ElementPhysicsMath.WindTorque(Vector3.up, 1f, 1f, 1f, 0.5f));
        }

        [Test]
        public void WindTorque_RollsDownwind_AndLightBodiesSpinMore()
        {
            Vector3 light = ElementPhysicsMath.WindTorque(Vector3.right, 0.5f, 1f, 1f, 0.5f);
            Vector3 heavy = ElementPhysicsMath.WindTorque(Vector3.right, 20f, 1f, 1f, 0.5f);
            // Viento hacia +X: rueda alrededor de -Z (cross(up, right) = -forward).
            Assert.Less(light.z, 0f);
            Assert.Greater(light.magnitude, heavy.magnitude);
            Assert.LessOrEqual(light.magnitude, ElementPhysicsMath.MaxWindTorque + 1e-4f);
        }

        [Test]
        public void WindTorque_IsDeterministicPerPhase()
        {
            Assert.AreEqual(ElementPhysicsMath.WindTorque(Vector3.forward, 2f, 1f, 1f, 0.2f), ElementPhysicsMath.WindTorque(Vector3.forward, 2f, 1f, 1f, 0.2f));
            Assert.AreNotEqual(ElementPhysicsMath.WindTorque(Vector3.forward, 2f, 1f, 1f, 0.1f).y, ElementPhysicsMath.WindTorque(Vector3.forward, 2f, 1f, 1f, 0.9f).y);
        }

        [Test]
        public void LeafShedCount_NeedsMinimumExposure_AndScalesWithBudget()
        {
            Assert.AreEqual(0, ElementPhysicsMath.LeafShedCount(0.1f, 1f));
            int pc = ElementPhysicsMath.LeafShedCount(1f, 1f);
            int vr = ElementPhysicsMath.LeafShedCount(1f, 0.5f);
            Assert.Greater(pc, vr);
            Assert.GreaterOrEqual(vr, 1);
        }

        [Test]
        public void ImpactEnergy_HasThreshold_AndHapticGrows()
        {
            Assert.AreEqual(0f, ElementPhysicsMath.ImpactEnergy(2f, 30f));
            float small = ElementPhysicsMath.ImpactEnergy(5f, 2f);
            float big = ElementPhysicsMath.ImpactEnergy(10f, 20f);
            Assert.Greater(big, small);
            ElementPhysicsMath.ImpactHaptic(small, out float a1, out float s1);
            ElementPhysicsMath.ImpactHaptic(big, out float a2, out float s2);
            Assert.Greater(a2, a1); Assert.Greater(s2, s1);
            ElementPhysicsMath.ImpactHaptic(0f, out float a0, out _);
            Assert.AreEqual(0f, a0);
        }

        [Test]
        public void Wash_BuildsUnderWater_AndDecaysWithout()
        {
            float w = 0f;
            for (int i = 0; i < 30; i++) w = ElementPhysicsMath.Wash(w, 1f, 0.1f);
            Assert.GreaterOrEqual(w, ElementPhysicsMath.WashThreshold);
            Assert.LessOrEqual(w, 1.5f);
            float dry = ElementPhysicsMath.Wash(0.5f, 0f, 1f);
            Assert.Less(dry, 0.5f);
            Assert.AreEqual(0f, ElementPhysicsMath.Wash(0.05f, 0f, 5f));
        }

        [Test]
        public void MudSpeedFactor_SlowsInTheCenter_AndFadesOutsideAndWithTime()
        {
            Assert.AreEqual(1f, ElementPhysicsMath.MudSpeedFactor(2f, 1.4f, 1f));
            Assert.AreEqual(ElementPhysicsMath.MinMudSpeed, ElementPhysicsMath.MudSpeedFactor(0f, 1.4f, 1f), 1e-4f);
            Assert.Greater(ElementPhysicsMath.MudSpeedFactor(0.9f, 1.4f, 1f), ElementPhysicsMath.MudSpeedFactor(0.2f, 1.4f, 1f));
            Assert.AreEqual(1f, ElementPhysicsMath.MudSpeedFactor(0f, 1.4f, 0f));
            Assert.AreEqual(1f, ElementPhysicsMath.MudVigor(0f, 20f));
            Assert.AreEqual(0.5f, ElementPhysicsMath.MudVigor(15f, 20f), 1e-4f);
            Assert.AreEqual(0f, ElementPhysicsMath.MudVigor(25f, 20f));
        }

        [Test]
        public void BurnReach_IsTheFarthestCorner_WithAMinimum()
        {
            var b = new Bounds(Vector3.zero, new Vector3(2f, 2f, 2f));
            Assert.AreEqual(Mathf.Sqrt(12f), ElementPhysicsMath.BurnReach(new Vector3(-1f, -1f, -1f), b), 1e-3f);
            Assert.AreEqual(0.1f, ElementPhysicsMath.BurnReach(Vector3.zero, new Bounds(Vector3.zero, Vector3.zero)), 1e-4f);
            Assert.AreEqual(1f, ElementPhysicsMath.BurnFront(3f));
            Assert.AreEqual(0f, ElementPhysicsMath.BurnFront(-1f));
        }

        [Test]
        public void ComboFor_CoversTheFourCombos()
        {
            var E = SpellSimulator.Compiler.ElementType.Earth;
            var W = SpellSimulator.Compiler.ElementType.Water;
            var A = SpellSimulator.Compiler.ElementType.Wind;
            Assert.AreEqual(ElementPhysicsMath.Combo.Steam, ElementPhysicsMath.ComboFor(W, true, 0.2f, false));
            Assert.AreEqual(ElementPhysicsMath.Combo.Mud, ElementPhysicsMath.ComboFor(W, false, 0f, true));
            Assert.AreEqual(ElementPhysicsMath.Combo.None, ElementPhysicsMath.ComboFor(W, false, 0f, false));
            Assert.AreEqual(ElementPhysicsMath.Combo.FannedFlames, ElementPhysicsMath.ComboFor(A, true, 0.1f, false));
            Assert.AreEqual(ElementPhysicsMath.Combo.None, ElementPhysicsMath.ComboFor(A, false, 0.1f, false));
            Assert.AreEqual(ElementPhysicsMath.Combo.Dust, ElementPhysicsMath.ComboFor(E, false, 0.6f, false));
            Assert.AreEqual(ElementPhysicsMath.Combo.None, ElementPhysicsMath.ComboFor(E, false, 0.1f, false));
        }

        [Test]
        public void ClosestOnBoundsToSegment_JetOverTheTopOfATallBox_TouchesItsTop()
        {
            // Caja de 0,8 x 1,5 x 0,8 apoyada en el suelo; chorro horizontal a 1,2 m: el centro (0,75 m) queda a 0,45 m del eje,
            // pero la cara de arriba de la caja esta sobre el eje.
            var box = new Bounds(new Vector3(2.5f, 0.75f, 0f), new Vector3(0.8f, 1.5f, 0.8f));
            Vector3 p = ElementPhysicsMath.ClosestOnBoundsToSegment(box, new Vector3(0f, 1.2f, 0f), Vector3.right, 5f);
            Vector3 offset = p - new Vector3(0f, 1.2f, 0f);
            float off = (offset - Vector3.right * Vector3.Dot(offset, Vector3.right)).magnitude;
            Assert.Less(off, 1e-3f, "el eje atraviesa la caja: distancia 0");
        }

        [Test]
        public void ClosestOnBoundsToSegment_BoxBelowTheJet_MeasuresTheGapNotTheCenter()
        {
            var box = new Bounds(new Vector3(2f, 0.25f, 0f), new Vector3(0.5f, 0.5f, 0.5f));   // tope a 0,5 m
            Vector3 origin = new Vector3(0f, 1f, 0f);
            Vector3 p = ElementPhysicsMath.ClosestOnBoundsToSegment(box, origin, Vector3.right, 5f);
            Assert.AreEqual(0.5f, p.y, 1e-4f, "el punto mas cercano esta en la cara de arriba");
            Assert.AreEqual(0.5f, Vector3.Distance(p, new Vector3(p.x, 1f, 0f)), 1e-4f, "hueco de 0,5 m hasta el eje");
        }

        [Test]
        public void ClosestOnBoundsToSegment_BeyondTheJetEnd_ClampsToTheTip()
        {
            var box = new Bounds(new Vector3(10f, 1f, 0f), Vector3.one);
            Vector3 p = ElementPhysicsMath.ClosestOnBoundsToSegment(box, new Vector3(0f, 1f, 0f), Vector3.right, 4f);
            Assert.AreEqual(9.5f, p.x, 1e-4f, "cara cercana de la caja");
            Assert.Greater(Vector3.Dot(p - new Vector3(0f, 1f, 0f), Vector3.right), 4f, "queda mas alla del largo: el chorro no la toca");
        }
    }
}

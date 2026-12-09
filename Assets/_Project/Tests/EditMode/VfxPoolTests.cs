using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Compiler;
using SpellSimulator.Output;

namespace SpellSimulator.Tests
{
    public class VfxPoolTests
    {
        [Test]
        public void TakeParticleSystem_OutsidePlay_CreatesLikeBefore()
        {
            var parent = new GameObject("Padre").transform;
            parent.position = new Vector3(1f, 2f, 3f);
            try
            {
                Quaternion rot = Quaternion.Euler(0f, 90f, 0f);
                ParticleSystem ps = VfxPool.TakeParticleSystem("Pista", parent, new Vector3(4f, 5f, 6f), rot);
                Assert.AreEqual("Pista", ps.name);
                Assert.AreSame(parent, ps.transform.parent);
                Assert.That(Vector3.Distance(ps.transform.position, new Vector3(4f, 5f, 6f)), Is.LessThan(1e-4f));
                Assert.That(Quaternion.Angle(ps.transform.rotation, rot), Is.LessThan(0.01f));
                Assert.IsTrue(ps.gameObject.activeSelf);
                Assert.IsNotNull(ps.GetComponent<ParticleSystemRenderer>());

                Light light = VfxPool.TakeLight("Glow", parent);
                Assert.AreEqual("Glow", light.name);
                Assert.AreSame(parent, light.transform.parent);
                Assert.IsTrue(light.gameObject.activeSelf);
            }
            finally { Object.DestroyImmediate(parent.gameObject); }
        }

        [Test]
        public void Prepare_GrowsStockToWhatTheElementUsed()
        {
            VfxPool.Learn(ElementType.Water, 30);
            VfxPool.Prepare(ElementType.Water);
            Assert.GreaterOrEqual(VfxPool.ParticleTarget, 30 + VfxPool.StockMargin);
            Assert.LessOrEqual(VfxPool.ParticleTarget, VfxPool.MaxParticleStock);

            VfxPool.Learn(ElementType.Water, 500);
            VfxPool.Prepare(ElementType.Water);
            Assert.AreEqual(VfxPool.MaxParticleStock, VfxPool.ParticleTarget, "tope de la reserva");
        }
    }
}

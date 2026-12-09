using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>cristales18b: esquirlas celestes (no blancas ni grises), brillo helado y destellos con presupuesto y tope.</summary>
    public class CrystalShardsMathTests
    {
        [Test]
        public void EsquirlasCelestes()
        {
            for (float t = 0f; t <= 1f; t += 0.25f)
            {
                Color c = CrystalShardsMath.ShardColor(t);
                Assert.Greater(c.b, c.r + 0.15f, "celeste: mas azul que rojo");
                Assert.GreaterOrEqual(c.g, c.r, "celeste, no violeta");
                Assert.LessOrEqual(c.b, 1f, "sin HDR (el color de particula es Color32)");
            }
            Assert.Greater(CrystalShardsMath.FrostGlow.a, 0f, "con brillo");
        }

        [Test]
        public void DestellosConPresupuestoYTope()
        {
            Assert.AreEqual(0, CrystalShardsMath.Glints(0f));
            Assert.AreEqual(CrystalShardsMath.GlintsPerBurst, CrystalShardsMath.Glints(1f));
            Assert.AreEqual(2, CrystalShardsMath.Glints(0.5f), "VR: la mitad");
            Assert.Less(CrystalShardsMath.MaxGlintsVR, CrystalShardsMath.MaxGlintsPC);
        }
    }
}

using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Reactions;

namespace SpellSimulator.Tests.EditMode
{
    public class GlassBreakMathTests
    {
        private static bool Breaks(float speed, float mass) =>
            GlassBreakMath.ShouldBreak(speed, mass, GlassBreakMath.DefaultMinSpeed, GlassBreakMath.DefaultLightImpulse, GlassBreakMath.DefaultHeavyImpulse);

        [Test]
        public void UnaPiedraTiradaRompeYSoltarlaNo()
        {
            Assert.IsTrue(Breaks(7f, 2f), "piedra de 2 kg tirada a 7 m/s");
            Assert.IsFalse(Breaks(4.4f, 2f), "piedra soltada desde 1 m");
            Assert.IsFalse(Breaks(8f, 0.3f), "pedregullo tirado");
            Assert.IsFalse(Breaks(4.4f, 15f), "caja apoyada / soltada desde 1 m");
            Assert.IsFalse(Breaks(20f, 0f), "lo estatico no rompe");
        }

        [Test]
        public void LaRocaDeTierraRompeAunqueVengaLenta()
        {
            Assert.IsTrue(Breaks(2f, 120f), "roca de tierra que cae o rueda encima");
            Assert.IsFalse(Breaks(0.5f, 120f), "roca apoyada casi quieta");
        }

        [Test]
        public void LasEsquirlasCubrenElDiscoSinSalirse()
        {
            const float radius = 3.9f;
            int n = GlassBreakMath.ShardsPC;
            float maxR = 0f, area = 0f;
            for (int i = 0; i < n; i++)
            {
                GlassBreakMath.Shard(i, n, radius, out Vector2 p, out float side, out float yaw);
                maxR = Mathf.Max(maxR, p.magnitude);
                area += side * side;
                Assert.That(yaw, Is.InRange(0f, 360f));
            }
            Assert.That(maxR, Is.LessThanOrEqualTo(radius), "dentro del disco");
            Assert.That(maxR, Is.GreaterThan(radius * 0.9f), "llegan al borde");
            float disc = Mathf.PI * radius * radius;
            Assert.That(area, Is.InRange(disc * 0.4f, disc * 1.05f), "tapan casi todo el disco sin duplicarlo");
        }

        [Test]
        public void LaEsquirlaSaleDelGolpeYLejosNoSeMueve()
        {
            Vector3 v = GlassBreakMath.ShardVelocity(new Vector3(1f, 0f, 0f), Vector3.zero, 3f, 1f);
            Assert.That(v.x, Is.GreaterThan(0f), "hacia afuera");
            Assert.That(v.y, Is.LessThan(0f), "hacia abajo");
            Assert.AreEqual(Vector3.zero, GlassBreakMath.ShardVelocity(new Vector3(5f, 0f, 0f), Vector3.zero, 3f, 1f));
        }
    }
}

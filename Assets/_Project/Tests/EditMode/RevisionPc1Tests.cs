using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>revision-pc1: manchas de roca pintadas en el valle (borde ondulado e islas de pasto) y flores que se borran de lejos.</summary>
    public class RevisionPc1Tests
    {
        [Test]
        public void RuidoDeLaMascara_EntreCeroYUno_YSiempreIgual()
        {
            for (int i = 0; i < 400; i++)
            {
                float x = -60f + i * 0.37f, z = 45f - i * 0.29f;
                float h = GroundSplat.Hash(Mathf.Floor(x), Mathf.Floor(z));
                float n = GroundSplat.Noise(x, z);
                Assert.That(h, Is.InRange(0f, 1f));
                Assert.That(n, Is.InRange(0f, 1f));
                Assert.AreEqual(n, GroundSplat.Noise(x, z));
            }
        }

        [Test]
        public void BordeOndulado_SoloEnElValle_YHastaUnMetro()
        {
            Assert.AreEqual(Vector2.zero, GroundSplat.Warp(70f, 0f), "en la montaña la mascara queda como la pinto el equipo");
            Assert.AreEqual(0f, GroundSplat.GrassIsland(0f, 80f));
            float max = 0f;
            for (int i = 0; i < 400; i++) max = Mathf.Max(max, GroundSplat.Warp(15f + i * 0.07f, 24f + i * 0.03f).magnitude);
            Assert.That(max, Is.GreaterThan(0.05f), "en la pradera el borde se mueve");
            Assert.That(max, Is.LessThanOrEqualTo(0.8f * 1.4143f));
        }

        [Test]
        public void IslaDePasto_SoloLeRestaALaRoca()
        {
            Assert.AreEqual(1f, GroundSplat.PaintedWeight(new Color(0f, 0f, 1f), 0f), 1e-5f);
            Assert.Less(GroundSplat.PaintedWeight(new Color(0f, 0f, 1f), 1f), GroundSplat.NotGrassThreshold, "en la isla va pasto 3D");
            Assert.AreEqual(1f, GroundSplat.PaintedWeight(new Color(0f, 1f, 0f), 1f), 1e-5f, "el camino no cambia");
            Assert.AreEqual(1f, GroundSplat.PaintedWeight(new Color(1f, 0f, 1f), 1f), 1e-5f, "la tierra 2 (magenta) no cambia");
        }

        [Test]
        public void GruposDeArbustos_CadaIntentoConSuSecuencia()
        {
            Assert.AreEqual(FoliagePrototype.GroupRng(12).Next(), FoliagePrototype.GroupRng(12).Next(), "el mismo intento da lo mismo");
            Assert.AreNotEqual(FoliagePrototype.GroupRng(12).Next(), FoliagePrototype.GroupRng(13).Next(), "otro intento, otro grupo");
        }

        [Test]
        public void Flores_SeBorranDeLejos_PeroNoCerca()
        {
            Assert.That(FoliagePrototype.FlowerFadeStart, Is.GreaterThanOrEqualTo(20f));
            Assert.That(FoliagePrototype.FlowerFadeEnd, Is.GreaterThan(FoliagePrototype.FlowerFadeStart));
        }
    }
}

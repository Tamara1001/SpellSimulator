using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Learning;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>bolos21b: la pista del Orbe junto a los bolos sale al llegar y solo si no se sabe el glifo.</summary>
    public class Bolos21bTests
    {
        [Test]
        public void ShouldShow_SoloAlLlegarYSinSaberlo()
        {
            Assert.IsTrue(GlyphHintMath.ShouldShow(true, false, false));
            Assert.IsFalse(GlyphHintMath.ShouldShow(true, true, false), "ya estaba: no se repite por cuadro");
            Assert.IsFalse(GlyphHintMath.ShouldShow(true, false, true), "ya sabe el Orbe");
            Assert.IsFalse(GlyphHintMath.ShouldShow(false, false, false));
        }

        [Test]
        public void Inside_RadioHorizontalYAltura()
        {
            var spot = new Vector3(10f, 1.5f, 4f);
            Assert.IsTrue(GlyphHintMath.Inside(new Vector3(12f, 3.1f, 5f), spot, 3.5f));
            Assert.IsFalse(GlyphHintMath.Inside(new Vector3(14f, 3.1f, 4f), spot, 3.5f), "lejos en el plano");
            Assert.IsFalse(GlyphHintMath.Inside(new Vector3(10f, 5.6f, 4f), spot, 3.5f), "mas de 3 m de alto");
        }

        [Test]
        public void Topic_PorGlifo()
        {
            Assert.AreEqual("glifo.orb", GlyphHintMath.Topic("orb"));
        }

        [Test]
        public void Spot_ConfigureCambiaElTema()
        {
            var go = new GameObject("Bolos21b_Spot");
            try
            {
                var spot = go.AddComponent<GlyphHintSpot>();
                spot.Configure("orb", "pista", 3f);
                Assert.AreEqual("orb", spot.Glyph);
                Assert.AreEqual("glifo.orb", spot.Topic);
                spot.Configure("pull", "otra", 3f);
                Assert.AreEqual("glifo.pull", spot.Topic);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}

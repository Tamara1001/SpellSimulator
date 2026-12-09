using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>puente25: el puente del arroyo cuelga poco, nunca toca el agua y se mueve suave y amortiguado.</summary>
    public class Puente25Tests
    {
        private const float Dt = 0.02f;

        [Test]
        public void LoadShape_CeroEnLosAnclajesYUnoBajoLaCarga()
        {
            Assert.AreEqual(0f, BridgeSwayMath.LoadShape(0f, 0.3f), 1e-6f);
            Assert.AreEqual(0f, BridgeSwayMath.LoadShape(1f, 0.3f), 1e-6f);
            Assert.AreEqual(1f, BridgeSwayMath.LoadShape(0.3f, 0.3f), 1e-6f);
            Assert.AreEqual(0.5f, BridgeSwayMath.LoadShape(0.15f, 0.3f), 1e-5f);
        }

        [Test]
        public void Hundimiento_LlegaSuaveYCasiSinRebote()
        {
            float x = 0f, v = 0f, peak = 0f;
            for (int i = 0; i < 150; i++)
            {
                BridgeSwayMath.Spring(ref x, ref v, BridgeSwayMath.LoadDip, BridgeSwayMath.DipOmega, BridgeSwayMath.DipZeta, Dt);
                BridgeSwayMath.ClampDip(ref x, ref v);
                peak = Mathf.Max(peak, x);
            }
            Assert.AreEqual(BridgeSwayMath.LoadDip, x, 0.002f, "a los 3 s ya se asento");
            Assert.That(peak, Is.LessThanOrEqualTo(BridgeSwayMath.LoadDip * 1.25f), "rebota poco");
            Assert.That(peak, Is.LessThanOrEqualTo(BridgeSwayMath.MaxDip));
        }

        [Test]
        public void Vaiven_SeApagaSolo()
        {
            float x = BridgeSwayMath.MaxSway, v = 0f;
            for (int i = 0; i < 150; i++)
            {
                BridgeSwayMath.Spring(ref x, ref v, 0f, BridgeSwayMath.SwayOmega, BridgeSwayMath.SwayZeta, Dt);
                BridgeSwayMath.ClampSway(ref x, ref v);
            }
            Assert.That(Mathf.Abs(x), Is.LessThan(0.01f), "a los 3 s el vaiven del tope quedo en menos de 1 cm");
        }

        [Test]
        public void Golpes_NoPasanLosTopes()
        {
            float x = 0f, v = 0f;
            for (int i = 0; i < 100; i++)
            {
                v += BridgeSwayMath.ImpactKick(5000f);
                BridgeSwayMath.Spring(ref x, ref v, BridgeSwayMath.LoadDip, BridgeSwayMath.DipOmega, BridgeSwayMath.DipZeta, Dt);
                BridgeSwayMath.ClampDip(ref x, ref v);
                Assert.That(x, Is.InRange(-BridgeSwayMath.MaxRise, BridgeSwayMath.MaxDip));
            }
            Assert.AreEqual(BridgeSwayMath.MaxImpactSpeed, BridgeSwayMath.ImpactKick(1e6f), 1e-6f);
            Assert.AreEqual(0f, BridgeSwayMath.ImpactKick(-3f), 1e-6f);
        }

        [Test]
        public void DeckPoint_AnclajesFijosYCaidaAlMedio()
        {
            Vector3 a = new Vector3(0f, 1f, -5f), b = new Vector3(0f, 1f, 5f);
            Assert.That((BridgeSwayMath.DeckPoint(a, b, Vector3.right, 0.15f, 0f, 0.1f, 0.4f, 0.05f) - a).magnitude, Is.LessThan(1e-5f));
            Assert.That((BridgeSwayMath.DeckPoint(a, b, Vector3.right, 0.15f, 1f, 0.1f, 0.4f, 0.05f) - b).magnitude, Is.LessThan(1e-5f));
            Assert.AreEqual(1f - 0.15f, BridgeSwayMath.DeckPoint(a, b, Vector3.right, 0.15f, 0.5f, 0f, 0.5f, 0f).y, 1e-5f);
        }

        [Test]
        public void Tablero_NuncaBajaDeLoMasBajo()
        {
            Vector3 a = new Vector3(0f, 0.31f, -5.2f), b = new Vector3(0f, 0.31f, 5.2f);
            float lowest = BridgeSwayMath.LowestDeck(0.31f, BridgeSwayMath.RestSag);
            for (float t = 0f; t <= 1f; t += 0.05f)
                for (float load = 0f; load <= 1f; load += 0.1f)
                    foreach (float dip in new[] { -BridgeSwayMath.MaxRise, 0f, BridgeSwayMath.LoadDip, BridgeSwayMath.MaxDip })
                        Assert.That(BridgeSwayMath.DeckPoint(a, b, Vector3.right, BridgeSwayMath.RestSag, t, dip, load, 0f).y, Is.GreaterThanOrEqualTo(lowest - 1e-5f));
        }

        [Test]
        public void DeckHeight_SobreLaOrillaYLejosDelAgua()
        {
            // Orillas del puente de ahora (arriba de la barranca): manda la orilla.
            float deck = BridgeSwayMath.DeckHeight(0.16f, 0.12f, -1.3f, BridgeSwayMath.RestSag);
            Assert.AreEqual(0.31f, deck, 1e-5f);
            Assert.That(BridgeSwayMath.LowestDeck(deck, BridgeSwayMath.RestSag) - -1.3f, Is.GreaterThanOrEqualTo(BridgeSwayMath.MinClearance));
            // Orillas bajas como las de antes (−0,8 m): manda el agua y lo mas hundido queda justo a la distancia minima.
            float low = BridgeSwayMath.DeckHeight(-0.8f, -0.79f, -1.3f, BridgeSwayMath.RestSag);
            Assert.AreEqual(BridgeSwayMath.MinClearance, BridgeSwayMath.LowestDeck(low, BridgeSwayMath.RestSag) - -1.3f, 1e-5f);
        }

        [Test]
        public void SwayTarget_Acotado()
        {
            Assert.AreEqual(0f, BridgeSwayMath.SwayTarget(0f), 1e-6f);
            Assert.AreEqual(BridgeSwayMath.MaxSway, BridgeSwayMath.SwayTarget(10f), 1e-6f);
            Assert.AreEqual(-BridgeSwayMath.MaxSway, BridgeSwayMath.SwayTarget(-10f), 1e-6f);
        }
    }
}

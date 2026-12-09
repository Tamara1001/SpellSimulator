using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.Output;

namespace SpellSimulator.Tests
{
    /// <summary>cueva-tierra18: roca del interior de la cueva (sigue a los colliders, piso plano junto a los objetos) y peso de las rocas de tierra.</summary>
    public class CuevaTierra18Tests
    {
        [Test]
        public void ParedDeLaCueva_NuncaEntraMasDe8cmEnElHueco()
        {
            for (int i = 0; i <= 20; i++)
            {
                float n = i / 20f;
                Assert.That(CaveInterior.WallOffset(n, false), Is.InRange(-CaveInterior.MaxInward, CaveInterior.MaxOutward));
                Assert.That(CaveInterior.WallOffset(n, true), Is.GreaterThanOrEqualTo(0f), "el pie de la pared no pisa el piso");
            }
            Assert.AreEqual(3.2f, CaveInterior.HalfWidth(-3f), 1e-4f, "camara: cara interior de las cajas de los costados (3,8 - 0,6)");
            Assert.AreEqual(1.2f, CaveInterior.HalfWidth(1.5f), 1e-4f, "pasillo (1,8 - 0,6)");
        }

        [Test]
        public void PisoDeLaCueva_PocosCentimetros_YPlanoJuntoALosObjetos()
        {
            var portal = new[] { new Vector2(0f, -4.9f) };
            for (float x = -3f; x <= 3f; x += 0.37f)
                for (float z = -5.6f; z <= 2.9f; z += 0.41f)
                    Assert.That(CaveInterior.FloorBump(x, z, 5300, portal), Is.InRange(0.01f, 0.17f));
            Assert.AreEqual(0.015f, CaveInterior.FloorBump(0f, -4.9f, 5300, portal), 1e-4f, "el portal apoya en piso plano");
        }

        [Test]
        public void LuzPintada_NoSaturaLaPiedra()
        {
            var lantern = new Vector3(0f, 2.62f, -2.8f);
            foreach (var tone in new[] { new Color(0.43f, 0.41f, 0.39f), new Color(0.45f, 0.42f, 0.39f) })
                for (float z = -5.8f; z <= 3f; z += 0.5f)
                    for (float y = 0f; y <= 3.3f; y += 0.5f)
                    {
                        Color c = CaveInterior.Lit(tone, new Vector3(1.5f, y, z), lantern, 0f);
                        float sat = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) - Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                        Assert.That(sat, Is.LessThan(0.12f), "el shader solo pone piedra en caras grises");
                    }
            Color near = CaveInterior.Lit(Color.gray, lantern + Vector3.down, lantern, 0f), far = CaveInterior.Lit(Color.gray, new Vector3(3f, 0f, -5.8f), lantern, 0f);
            Assert.That(near.grayscale, Is.GreaterThan(far.grayscale), "mas claro junto a la linterna");
        }

        [Test]
        public void RocaDeTierra_TamañoVariable_PolvoYPeso()
        {
            Assert.AreEqual(RockMath.SizeJitterMin, RockMath.SizeJitter(0f), 1e-5f);
            Assert.AreEqual(RockMath.SizeJitterMax, RockMath.SizeJitter(1f), 1e-5f);
            Assert.AreEqual(0, RockMath.LandingDustCount(RockMath.LandingMinSpeed - 0.01f, 0.5f), "apoyarse no levanta polvo");
            Assert.That(RockMath.LandingDustCount(3f, 0.5f), Is.InRange(2, 7));
            Assert.That(RockMath.LandingDustCount(12f, 2f), Is.EqualTo(7), "tope: el sistema de Puffs es chico");
            Assert.That(RockMath.DustSize(0.05f), Is.EqualTo(0.35f));
            Assert.IsTrue(RockMath.PullsDown(-1f));
            Assert.IsFalse(RockMath.PullsDown(2f), "subiendo no: la roca lanzada llega igual de alto");
        }
    }
}

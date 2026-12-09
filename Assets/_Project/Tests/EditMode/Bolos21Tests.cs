using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Output;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>bolos21: tierra + el signo Orbe = una pelota de piedra redonda que rueda.</summary>
    public class Bolos21Tests
    {
        [Test]
        public void IsBall_SoloConOrbe()
        {
            Assert.IsFalse(RockMath.IsBall(0f));
            Assert.IsTrue(RockMath.IsBall(0.17f));
        }

        [Test]
        public void Pelota_RuedaMasQueLaRoca()
        {
            Assert.That(RockMath.BallAngularDamping, Is.LessThan(RockMath.AngularDamping));
        }

        [Test]
        public void Pelota_MallaRedondaDeRadioUno()
        {
            var mesh = RockSpell.BuildRock(4242, true);
            try
            {
                Assert.AreEqual(320, mesh.triangles.Length / 3, "dos subdivisiones del icosaedro");
                foreach (var v in mesh.vertices)
                    Assert.That(Mathf.Abs(v.magnitude - 1f), Is.LessThanOrEqualTo(RockSpell.BallGrain + 1e-4f), "radio 1 con apenas grano (el collider es una esfera de radio 1)");
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void Roca_SigueFacetada()
        {
            var mesh = RockSpell.BuildRock(1000);
            try
            {
                Assert.AreEqual(80, mesh.triangles.Length / 3);
                float min = float.MaxValue, max = 0f;
                foreach (var v in mesh.vertices) { min = Mathf.Min(min, v.magnitude); max = Mathf.Max(max, v.magnitude); }
                Assert.That(max - min, Is.GreaterThan(0.1f), "lomos y cortes: no es una esfera");
            }
            finally { Object.DestroyImmediate(mesh); }
        }

        [Test]
        public void VarianteDeLaPelota_DespuesDeLasRocas()
        {
            Assert.AreEqual(RockSpell.VariantCount, RockSpell.BallVariant, "EarthShapes elige entre 0 y VariantCount-1: nunca la pelota");
        }
    }
}

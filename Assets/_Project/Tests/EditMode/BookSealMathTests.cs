using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Learning;

namespace SpellSimulator.Tests
{
    /// <summary>Sellos de hechizos y portales en las paginas de los libros (KI-208).</summary>
    public class BookSealMathTests
    {
        [Test]
        public void ToUnitSquare_MapsTheRingInsideTheSquare()
        {
            var ring = new List<List<Vector2>> { SpellStrokeBuilder.Ring(34f) };
            List<List<Vector2>> unit = BookSealMath.ToUnitSquare(ring);
            foreach (Vector2 p in unit[0])
            {
                Assert.That(p.x, Is.InRange(-1e-5f, 1f + 1e-5f));
                Assert.That(p.y, Is.InRange(-1e-5f, 1f + 1e-5f));
                Assert.AreEqual(0.5f, Vector2.Distance(p, new Vector2(0.5f, 0.5f)), 1e-4f);
            }
            Assert.AreNotSame(ring[0], unit[0], "copia, no cambia los trazos del hechizo");
            Assert.IsNull(BookSealMath.ToUnitSquare(null));
        }

        [Test]
        public void SignAngles_StartAtTheBottomAndSpreadEvenly()
        {
            Assert.AreEqual(270f, BookSealMath.SignAngle(0, 2), 1e-4f);
            Assert.AreEqual(90f, BookSealMath.SignAngle(1, 2), 1e-4f);
            Assert.AreEqual(30f, BookSealMath.SignAngle(1, 3), 1e-4f);
            Assert.AreEqual(150f, BookSealMath.SignAngle(2, 3), 1e-4f);
        }

        [Test]
        public void PortalSeal_HasSigilSignsAndRing()
        {
            // Plantilla de prueba: una linea; sigilo y dos signos dan 3 trazos, mas el anillo.
            var line = new List<List<Vector2>> { new List<Vector2> { new Vector2(0.2f, 0.5f), new Vector2(0.8f, 0.5f) } };
            var def = new SpellDef { Sigil = "a" };
            def.Signs.Add(new SpellSign("b", BookSealMath.SignAngle(0, 2), 0f));
            def.Signs.Add(new SpellSign("c", BookSealMath.SignAngle(1, 2), 0f));
            List<List<Vector2>> unit = BookSealMath.ToUnitSquare(SpellStrokeBuilder.Build(def, _ => line));
            Assert.AreEqual(4, unit.Count);
        }
    }
}

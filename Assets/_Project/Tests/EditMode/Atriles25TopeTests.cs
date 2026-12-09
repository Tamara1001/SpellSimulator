using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Canvas;

namespace SpellSimulator.Tests
{
    /// <summary>
    /// atriles25b: el caballete chico (el de tutorial exterior suelto) acepta las hojas S y M de la tienda, pero no la L, que va solo en los
    /// caballetes de la familia y en el grande y ancho. Un slot sin tope acepta todo.
    /// </summary>
    public class Atriles25TopeTests
    {
        private static Vector2 Sheet(CanvasSize size, CanvasShape shape) =>
            CanvasRules.Dimensions(CanvasRules.Sanitize(new CanvasSpec(CanvasKind.Sheet, size, shape, 1)));

        [Test]
        public void CaballeteChico_AceptaSyM_NoLaL()
        {
            foreach (CanvasShape shape in new[] { CanvasShape.Square, CanvasShape.Rect })
            {
                Assert.IsTrue(CanvasRules.FitsSlot(Sheet(CanvasSize.S, shape), CanvasRules.SmallSlotMaxSide), $"S {shape}");
                Assert.IsTrue(CanvasRules.FitsSlot(Sheet(CanvasSize.M, shape), CanvasRules.SmallSlotMaxSide), $"M {shape}");
                Assert.IsFalse(CanvasRules.FitsSlot(Sheet(CanvasSize.L, shape), CanvasRules.SmallSlotMaxSide), $"L {shape}");
            }
        }

        [Test]
        public void SinTope_AceptaLaL()
        {
            Assert.IsTrue(CanvasRules.FitsSlot(Sheet(CanvasSize.L, CanvasShape.Rect), 0f));
        }

        [Test]
        public void NearestSlot_SalteaLosQueNoEntran()
        {
            var slots = new[] { new Vector3(0.1f, 0f, 0f), new Vector3(0.5f, 0f, 0f) };
            var occupied = new[] { false, false };
            Assert.AreEqual(0, CanvasRules.NearestSlot(Vector3.zero, slots, occupied, new[] { true, true }, 2, true));
            Assert.AreEqual(1, CanvasRules.NearestSlot(Vector3.zero, slots, occupied, new[] { false, true }, 2, true), "el mas cercano no la acepta");
            Assert.AreEqual(-1, CanvasRules.NearestSlot(Vector3.zero, slots, occupied, new[] { false, false }, 2, true));
        }
    }
}

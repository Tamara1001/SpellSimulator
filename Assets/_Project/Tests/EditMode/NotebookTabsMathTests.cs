using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Tests.EditMode
{
    public class NotebookTabsMathTests
    {
        private const float W = 0.24f, HalfH = 0.16f; // libreta M

        [Test]
        public void Pestanas_EscalonadasDeIzquierdaADerechaDentroDelBorde()
        {
            float previous = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                NotebookTabsMath.Layout(i, 8, W, HalfH, false, out float x, out float baseY, out float w);
                Assert.Greater(x, previous, "cada una a la derecha de la anterior");
                Assert.LessOrEqual(Mathf.Abs(x) + w / 2f, W / 2f, "no salen del ancho de la hoja");
                Assert.AreEqual(HalfH, baseY, 1e-5f, "nacen del borde de arriba");
                previous = x;
            }
        }

        [Test]
        public void Pestanas_NoSeEncimanYTienenTope()
        {
            NotebookTabsMath.Layout(0, 8, W, HalfH, false, out float x0, out _, out float w);
            NotebookTabsMath.Layout(1, 8, W, HalfH, false, out float x1, out _, out _);
            Assert.Greater(x1 - x0, w, "queda aire entre una y otra");
            NotebookTabsMath.Layout(0, 2, 1f, 0.7f, false, out _, out _, out float wide);
            Assert.AreEqual(NotebookTabsMath.MaxWidth, wide, 1e-5f, "en una hoja grande no se estiran");
        }

        [Test]
        public void Pestanas_EnElCuadernoRedondoSiguenElCanto()
        {
            NotebookTabsMath.Layout(0, 8, 0.18f, 0.09f, true, out float xSide, out float ySide, out _);
            NotebookTabsMath.Layout(3, 8, 0.18f, 0.09f, true, out float xMid, out float yMid, out _);
            Assert.Greater(Mathf.Abs(xSide), Mathf.Abs(xMid));
            Assert.Less(ySide, yMid, "a los costados el canto esta mas abajo");
            Assert.AreEqual(0.09f, Mathf.Sqrt(xSide * xSide + ySide * ySide), 1e-4f, "nace sobre el circulo");
        }

        [Test]
        public void Tocar_DevuelveLaPestanaOMenosUno()
        {
            for (int i = 0; i < 8; i++)
            {
                NotebookTabsMath.Layout(i, 8, W, HalfH, false, out float x, out float baseY, out _);
                Assert.AreEqual(i, NotebookTabsMath.Pick(new Vector2(x, baseY + 0.008f), 8, 0, W, HalfH, false));
            }
            Assert.AreEqual(-1, NotebookTabsMath.Pick(new Vector2(0f, 0f), 8, 0, W, HalfH, false), "el medio de la hoja no es pestaña");
            Assert.AreEqual(-1, NotebookTabsMath.Pick(new Vector2(0f, HalfH + 0.05f), 8, 0, W, HalfH, false), "por encima de las pestañas");
        }

        [Test]
        public void Tocar_LaActualSobresaleMas()
        {
            NotebookTabsMath.Layout(2, 8, W, HalfH, false, out float x, out float baseY, out _);
            float y = baseY + (NotebookTabsMath.Height + NotebookTabsMath.CurrentHeight) / 2f;
            Assert.AreEqual(2, NotebookTabsMath.Pick(new Vector2(x, y), 8, 2, W, HalfH, false), "la actual llega mas alto");
            Assert.AreEqual(-1, NotebookTabsMath.Pick(new Vector2(x, y), 8, 0, W, HalfH, false), "si no es la actual, ahi no llega");
        }
    }
}

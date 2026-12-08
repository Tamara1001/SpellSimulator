using NUnit.Framework;
using UnityEngine;
using SpellSimulator.UI;

namespace SpellSimulator.Tests
{
    /// <summary>Efectos del menu principal (plan estetico 5 y 7): pulso y parallax del logo, mancha de tinta al pasar a jugar.</summary>
    public class MenuFxMathTests
    {
        [Test]
        public void LogoPulse_StaysWithinAmount_AndBreathes()
        {
            float min = float.MaxValue, max = float.MinValue;
            for (float t = 0f; t < MenuFxMath.LogoPulsePeriod; t += 0.05f)
            {
                float s = MenuFxMath.LogoPulse(t);
                min = Mathf.Min(min, s);
                max = Mathf.Max(max, s);
            }
            Assert.GreaterOrEqual(min, 1f - MenuFxMath.LogoPulseAmount - 1e-4f);
            Assert.LessOrEqual(max, 1f + MenuFxMath.LogoPulseAmount + 1e-4f);
            Assert.Greater(max - min, MenuFxMath.LogoPulseAmount, "late de verdad (no queda quieto)");
        }

        [Test]
        public void Parallax_OpposesMouse_AndIsOffInVr()
        {
            Assert.AreEqual(Vector2.zero, MenuFxMath.Parallax(new Vector2(0.5f, 0.5f), true), "mouse al centro: logo en su lugar");
            Vector2 right = MenuFxMath.Parallax(new Vector2(1f, 0.5f), true);
            Assert.AreEqual(-1f, right.x, 1e-5f, "mouse a la derecha: el logo va a la izquierda, al tope");
            Assert.AreEqual(Vector2.zero, MenuFxMath.Parallax(new Vector2(1f, 0f), false), "VR: sin parallax");
            Assert.AreEqual(1f, MenuFxMath.Parallax(new Vector2(-3f, 0.5f), true).x, 1e-5f, "fuera de pantalla se recorta");
        }

        [Test]
        public void Follow_ConvergesWithoutOvershoot()
        {
            Vector2 p = Vector2.zero;
            for (int i = 0; i < 120; i++) p = MenuFxMath.Follow(p, Vector2.one, 1f / 60f);
            Assert.Greater(p.x, 0.99f);
            Assert.LessOrEqual(p.x, 1f);
            Assert.AreEqual(Vector2.zero, MenuFxMath.Follow(Vector2.zero, Vector2.one, 0f), "sin tiempo no se mueve");
        }

        [Test]
        public void InkProgress_CoversThenRecedes()
        {
            Assert.AreEqual(0f, MenuFxMath.InkProgress(10f, 10f, -1f));
            Assert.AreEqual(1f, MenuFxMath.InkProgress(10f + MenuFxMath.InkCoverSeconds, 10f, -1f), 1e-5f);
            Assert.AreEqual(1f, MenuFxMath.InkProgress(11f, 10f, 11f), "al empezar a retirarse sigue tapando");
            Assert.AreEqual(0f, MenuFxMath.InkProgress(11f + MenuFxMath.InkRecedeSeconds, 10f, 11f), 1e-5f);
        }

        [Test]
        public void InkRadius_GrowsFromDelayToMax()
        {
            var blob = new Vector4(0.5f, 0.5f, 0.4f, 0.25f);
            Assert.AreEqual(0f, MenuFxMath.InkRadius(0.2f, blob), "antes de su retardo no aparece");
            Assert.AreEqual(0.4f, MenuFxMath.InkRadius(1f, blob), 1e-5f);
            float prev = 0f;
            for (float p = 0f; p <= 1f; p += 0.05f)
            {
                float r = MenuFxMath.InkRadius(p, blob);
                Assert.GreaterOrEqual(r, prev - 1e-6f, "solo crece");
                prev = r;
            }
        }

        [Test]
        public void InkWobble_NeverBelowMin()
        {
            for (int i = 0; i < MenuFxMath.InkBlobs.Length; i++)
                for (float a = -Mathf.PI; a <= Mathf.PI; a += 0.01f)
                    Assert.GreaterOrEqual(MenuFxMath.InkWobble(a, MenuFxMath.InkPhase(i)), MenuFxMath.InkWobbleMin);
        }

        [TestCase(16f / 9f)]
        [TestCase(4f / 3f)]
        [TestCase(21f / 9f)]
        public void Ink_FullyCoversScreen_AtEnd_AndNothingAtStart(float aspect)
        {
            for (int ix = 0; ix <= 24; ix++)
                for (int iy = 0; iy <= 14; iy++)
                {
                    var pt = new Vector2(ix / 24f, iy / 14f);
                    Assert.IsTrue(MenuFxMath.InkCovers(pt, aspect, 1f), $"tapado al final: {pt}");
                    Assert.IsFalse(MenuFxMath.InkCovers(pt, aspect, 0f), $"nada al principio: {pt}");
                }
        }

        [Test]
        public void Ink_StartsOnTheButtonsSide()
        {
            Assert.IsTrue(MenuFxMath.InkCovers(new Vector2(0.18f, 0.45f), 16f / 9f, 0.15f), "la columna se tapa primero");
            Assert.IsFalse(MenuFxMath.InkCovers(new Vector2(0.95f, 0.1f), 16f / 9f, 0.15f), "la esquina opuesta todavia no");
        }
    }
}

using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Rendering;

namespace SpellSimulator.Tests
{
    /// <summary>Contorno de punteria (agarre-vr3): crema que late suave, ancho segun el tamaño, y cuando se muestra.</summary>
    public class AimOutlineMathTests
    {
        [Test]
        public void Latido_EntreCeroYUno()
        {
            for (float t = 0f; t < 2f; t += 0.07f)
            {
                float p = AimOutlineMath.Pulse(t);
                Assert.That(p, Is.InRange(0f, 1f));
            }
        }

        [Test]
        public void Ancho_ConTopes()
        {
            Assert.AreEqual(AimOutlineMath.MinWidth, AimOutlineMath.BaseWidth(0.01f), 1e-6f, "un frasco chico");
            Assert.AreEqual(AimOutlineMath.MaxWidth, AimOutlineMath.BaseWidth(5f), 1e-6f, "un caballete grande");
            float w = AimOutlineMath.BaseWidth(0.3f);
            Assert.Greater(AimOutlineMath.Width(w, 1f), AimOutlineMath.Width(w, 0f), "late");
        }

        [Test]
        public void Color_CremaNoDorado()
        {
            Color low = AimOutlineMath.Tint(0f), high = AimOutlineMath.Tint(1f);
            Assert.Greater(low.b, 0.8f, "crema, no dorado (el dorado es del tutorial)");
            Assert.GreaterOrEqual(low.r, low.b, "calido");
            Assert.GreaterOrEqual(high.b, low.b, "late apenas");
        }

        [Test]
        public void SeMuestra_SoloSiHayAlgoLibre()
        {
            Assert.IsTrue(AimOutlineMath.Shows(true, false, false));
            Assert.IsFalse(AimOutlineMath.Shows(false, false, false), "nada apuntado");
            Assert.IsFalse(AimOutlineMath.Shows(true, true, false), "vista completa o leyendo");
            Assert.IsFalse(AimOutlineMath.Shows(true, false, true), "ya lo llevo");
        }
    }
}

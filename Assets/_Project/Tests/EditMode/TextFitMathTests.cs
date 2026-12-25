using NUnit.Framework;
using SpellSimulator.Lab;
using SpellSimulator.World;
using UnityEngine;

namespace SpellSimulator.Tests
{
    /// <summary>Ajuste de los textos del mundo a su cartel o botón (TextFitMath). Medidas de la escena, de Tools/medir_textos.mjs.</summary>
    public class TextFitMathTests
    {
        [Test]
        public void SiEntraQuedaLaLetraDeDiseno()
        {
            Assert.AreEqual(0.24f, TextFitMath.FitSize(0.24f, new Vector2(0.1f, 0.033f), new Vector2(0.18f, 0.04f)), 1e-6f);
        }

        [Test]
        public void SiSobraDeAnchoSeAchicaConMargen()
        {
            // Lectura «100 % del papel»: 20 cm en 18.
            float size = TextFitMath.FitSize(0.24f, new Vector2(0.2f, 0.033f), new Vector2(0.18f, 0.04f));
            Assert.AreEqual(0.24f * 0.18f * (1f - TextFitMath.Margin) / 0.2f, size, 1e-5f);
            Assert.Greater(size, TextFitMath.MinReadable);
        }

        [Test]
        public void SiSobraDeAltoSeAchicaHastaQueEntraElRenglon()
        {
            // «Vas a lanzar»: renglón de 3,3 cm en 3,0 (TMP con Truncate lo borraba entero).
            float size = TextFitMath.FitSize(0.24f, new Vector2(0.16f, 0.033f), new Vector2(0.34f, 0.03f));
            Assert.Less(size, 0.24f);
            Assert.IsTrue(TextFitMath.Fits(new Vector2(0.16f, 0.033f) * (size / 0.24f), new Vector2(0.34f, 0.03f) * 1.0001f, false));
        }

        [Test]
        public void NoBajaDeLoLegible()
        {
            Assert.AreEqual(TextFitMath.MinReadable, TextFitMath.FitSize(0.2f, new Vector2(2f, 0.03f), new Vector2(0.1f, 0.04f)), 1e-6f);
            Assert.AreEqual(0.1f, TextFitMath.FitSize(0.1f, new Vector2(2f, 0.03f), new Vector2(0.1f, 0.04f)), 1e-6f, "el que ya era más chico queda igual");
        }

        [Test]
        public void SinMedidasNoCambia()
        {
            Assert.AreEqual(0.3f, TextFitMath.FitSize(0.3f, Vector2.zero, new Vector2(0.1f, 0.04f)), 1e-6f);
            Assert.AreEqual(0.3f, TextFitMath.FitSize(0.3f, new Vector2(1f, 1f), Vector2.zero), 1e-6f);
        }

        [Test]
        public void ConRenglonesPartidosMandaElAlto()
        {
            var box = new Vector2(0.36f, 0.15f);
            Assert.IsTrue(TextFitMath.Fits(new Vector2(2f, 0.14f), box, true));
            Assert.IsFalse(TextFitMath.Fits(new Vector2(0.3f, 0.161f), box, true));
            Assert.IsFalse(TextFitMath.Fits(new Vector2(0.35f, 0.1f), box, false), "sin cortes el ancho lleva margen");
        }

        [Test]
        public void ElTextoDelCartelNoPisaElIcono()
        {
            // Note_Tutorial_Skip: ícono de 32 cm hasta x = −0,28; texto de 85 cm guardado en x = 0 (su gemelo Restart está en 0,185).
            Assert.AreEqual(0.185f, TextFitMath.LabelX(0f, 0.85f, -0.28f), 1e-4f);
            Assert.AreEqual(0.185f, TextFitMath.LabelX(0.185f, 0.85f, -0.28f), 1e-6f, "el que ya está bien no se mueve");
        }

        [Test]
        public void LaTarjetaDeLanzarEntraEntreElPergaminoYElBordeDeLaMesa()
        {
            // En la mesa (66 cm): LANZAR en x = 0,24; el marco del pergamino termina en 0,16 y la mesa en 0,33.
            float center = 0.24f + LabCaptionCard.Center.x;
            Assert.Greater(center - LabCaptionCard.Width * 0.5f, 0.16f);
            Assert.Less(center + LabCaptionCard.Width * 0.5f, 0.33f);
            // Dos renglones de Nunito (1,364 de cuerpo cada uno) a la letra de la tarjeta.
            Assert.LessOrEqual(2f * 1.364f * LabCaptionCard.FontSize * 0.1f, LabCaptionCard.TextBox.y);
        }
    }
}

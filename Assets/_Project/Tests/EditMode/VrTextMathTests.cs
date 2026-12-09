using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>Texto legible en VR (tanda avisos25): la altura de la x llega a 0,9° en cada cartel a su distancia de lectura.</summary>
    public class VrTextMathTests
    {
        private const float Min = VrTextMath.MinXHeightDegrees;

        [Test]
        public void AvisosDelHud_LleganAlMinimoEnElPeorRenglon()
        {
            float deg = VrTextMath.PanelXHeightDegrees(VrTextMath.VrNoticeFontPx, VrTextMath.VrNoticeTextPx);
            Assert.GreaterOrEqual(deg, Min, $"avisos de VR: {deg:0.000}°");
        }

        [Test]
        public void AvisosDePc_EnElPanelDeVr_EranIlegibles()
        {
            // El bug: el mismo aviso de PC (16 px) en el panel de VR medía ~0,22°.
            float deg = VrTextMath.PanelXHeightDegrees(16f, new Vector2(1920f - 32f - 170f, 96f));
            Assert.Less(deg, 0.3f);
        }

        [Test]
        public void CartelesTmp_LleganAlMinimoASuDistanciaDeLectura()
        {
            Assert.GreaterOrEqual(VrTextMath.TmpXHeightDegrees(VrTextMath.HintFont, VrWorldHudMath.DesignDistance), Min, "pista");
            Assert.GreaterOrEqual(VrTextMath.TmpXHeightDegrees(VrTextMath.HandCardFont, VrTextMath.HandReadDistance), Min, "cartel de mano");
            Assert.GreaterOrEqual(VrTextMath.TmpXHeightDegrees(VrTextMath.ToastFont, VrTextMath.ToastReadDistance), Min, "botón apretado");
            Assert.GreaterOrEqual(VrTextMath.TmpXHeightDegrees(VrTextMath.GestureFont, VrTextMath.HandReadDistance), Min, "gestos");
        }

        [Test]
        public void TamanoMinimo_EsElInversoDelAngulo()
        {
            float f = VrTextMath.MinTmpFontSize(0.6f);
            Assert.AreEqual(Min, VrTextMath.TmpXHeightDegrees(f, 0.6f), 1e-3f);
            Assert.Greater(VrTextMath.MinTmpFontSize(1f), f, "más lejos hace falta más letra");
        }

        [Test]
        public void LejosDelCentro_LaLetraSeVeMasChica()
        {
            float center = VrTextMath.PanelXHeightDegrees(40f, new Vector2(960f, 540f));
            float corner = VrTextMath.PanelXHeightDegrees(40f, new Vector2(1800f, 60f));
            Assert.Less(corner, center);
        }

        [Test]
        public void HojaDeEstilos_UsaElMismoTamanoParaLosAvisosDeVr()
        {
            string path = Path.Combine(Application.dataPath, "_Project/UI/SpellUI.uss");
            Assume.That(File.Exists(path), "falta SpellUI.uss");
            string uss = File.ReadAllText(path);
            Match m = Regex.Match(uss, @"\.hud--vr \.notice-text\s*\{[^}]*font-size:\s*([0-9.]+)px", RegexOptions.Singleline);
            Assert.IsTrue(m.Success, "no está la regla .hud--vr .notice-text con font-size");
            Assert.AreEqual(VrTextMath.VrNoticeFontPx, float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}

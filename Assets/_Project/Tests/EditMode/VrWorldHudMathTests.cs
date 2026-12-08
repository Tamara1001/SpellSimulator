using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    public class VrWorldHudMathTests
    {
        [Test]
        public void PistaDeAgarrarConIconoDelMando()
        {
            Assert.AreEqual("<sprite name=\"vr_grip\"> Agarrar", VrWorldHudMath.ToGlyphs("E: Agarrar", true));
        }

        [Test]
        public void VariasPistasUnaPorLineaYSinLoQueNoExisteEnVr()
        {
            string s = VrWorldHudMath.ToGlyphs("E: Agarrar | Tab: Vista completa | Q: arrojar", true);
            Assert.AreEqual("<sprite name=\"vr_grip\"> Agarrar\n<sprite name=\"vr_b\"> Arrojar (mantener)", s);
        }

        [Test]
        public void ConManosRastreadasSinIconos()
        {
            string s = VrWorldHudMath.ToGlyphs("E: Agarrar", false);
            StringAssert.DoesNotContain("sprite", s);
            StringAssert.Contains("Agarrar", s);
        }

        [Test]
        public void VacioSiNoHayPistas()
        {
            Assert.AreEqual("", VrWorldHudMath.ToGlyphs("", true));
            Assert.AreEqual("", VrWorldHudMath.ToGlyphs("Tab: Vista completa", true));
        }

        [Test]
        public void TamanoConstanteConLaDistancia()
        {
            Assert.AreEqual(1f, VrWorldHudMath.ScaleFor(0.3f));
            Assert.AreEqual(2f, VrWorldHudMath.ScaleFor(VrWorldHudMath.DesignDistance * 2f), 1e-4f);
            Assert.AreEqual(VrWorldHudMath.MaxScale, VrWorldHudMath.ScaleFor(50f));
        }

        [Test]
        public void CartelDeLaManoConHerramientaYChuleta()
        {
            var rows = new List<SheetRow> { new SheetRow { Action = PlayerAction.Draw, Text = ControlHintMath.RowDraw } };
            string s = VrWorldHudMath.CardText("Pincel", VrWorldHudMath.InkLine("Tinta", 73, false), null, rows, new StringBuilder());
            StringAssert.StartsWith("<b>Pincel</b>\n", s);
            StringAssert.Contains("73 %", s);
            StringAssert.Contains("vr_trigger", s);
            Assert.AreEqual("", VrWorldHudMath.CardText(null, null, null, new List<SheetRow>(), new StringBuilder()));
            Assert.AreSame(VrWorldHudMath.InkLine("Tinta", 10, true), VrWorldHudMath.InkLine("Tinta", 10, true), "cacheado");
        }
    }
}

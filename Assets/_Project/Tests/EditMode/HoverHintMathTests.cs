using NUnit.Framework;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    public class HoverHintMathTests
    {
        private const int Grab = HoverHintMath.Grab, View = HoverHintMath.FullView, Reload = HoverHintMath.Reload;

        [Test]
        public void ConPlumaSobreUnLienzoNoSaleAgarrar()
        {
            var pen = new HoverHintContext { MarkingTool = true, OnCanvas = true, InkTool = true, AimFromToolHand = true };
            Assert.AreEqual(View, HoverHintMath.FilterMask(Grab | View, pen), "queda solo la vista completa");
            Assert.AreEqual(0, HoverHintMath.FilterMask(Grab, pen), "sin vista completa, nada");
        }

        [Test]
        public void ConLaManoLibreElLienzoSeAgarra()
        {
            var free = new HoverHintContext { OnCanvas = true };
            Assert.AreEqual(Grab | View, HoverHintMath.FilterMask(Grab | View, free));
        }

        [Test]
        public void ConPlumaSobreAlgoQueNoEsLienzoSeAgarra()
        {
            var pen = new HoverHintContext { MarkingTool = true, InkTool = true };
            Assert.AreEqual(Grab, HoverHintMath.FilterMask(Grab, pen), "una caja o una herramienta se siguen agarrando");
        }

        [Test]
        public void EnVrElLienzoSeAgarraConLaOtraMano()
        {
            var vr = new HoverHintContext { MarkingTool = true, OnCanvas = true, InkTool = true, Vr = true };
            Assert.AreEqual(Grab, HoverHintMath.FilterMask(Grab, vr), "rayo de la mano libre: agarrar la hoja tiene sentido");
        }

        [Test]
        public void EnVrConElRayoDeLaManoDeLaPlumaNoSaleAgarrar()
        {
            // Dibujar a distancia con el Agarre: el rayo pasa a la mano de la pluma (tooltips18).
            var vr = new HoverHintContext { MarkingTool = true, OnCanvas = true, InkTool = true, Vr = true, AimFromToolHand = true };
            Assert.AreEqual(0, HoverHintMath.FilterMask(Grab, vr));
        }

        [Test]
        public void ConUnTrazoEnCursoNuncaSaleAgarrar()
        {
            var crate = new HoverHintContext { MarkingTool = true, InkTool = true, Stroking = true };
            Assert.AreEqual(0, HoverHintMath.FilterMask(Grab, crate), "dibujando un sello en una caja");
            var vrFree = new HoverHintContext { MarkingTool = true, OnCanvas = true, Vr = true, Stroking = true };
            Assert.AreEqual(0, HoverHintMath.FilterMask(Grab, vrFree), "en VR, aunque apunte la mano libre");
            Assert.AreEqual(View, HoverHintMath.FilterMask(Grab | View, crate), "la vista completa se queda");
        }

        [Test]
        public void ConAlgoEnLaManoSecundariaLaENoAgarraNiAprieta()
        {
            var carrying = new HoverHintContext { ReleasesWithE = true };
            Assert.AreEqual(View, HoverHintMath.FilterMask(Grab | View, carrying));
            Assert.IsFalse(HoverHintMath.ShowPressHint(carrying), "«E: Abrir» no: esa E suelta");
            Assert.IsFalse(HoverHintMath.ShowInkwellHint(true, carrying), "«E: Guardar tintero» tampoco");
            Assert.IsTrue(HoverHintMath.ShowPressHint(new HoverHintContext()));
        }

        [Test]
        public void RecargarSoloConUnaHerramientaConTinta()
        {
            var eraser = new HoverHintContext { MarkingTool = true };
            var pen = new HoverHintContext { MarkingTool = true, InkTool = true };
            Assert.AreEqual(0, HoverHintMath.FilterMask(Reload, eraser));
            Assert.AreEqual(Reload, HoverHintMath.FilterMask(Reload, pen));
            Assert.IsFalse(HoverHintMath.ShowInkwellHint(false, eraser), "tintero fijo con la goma: nada");
            Assert.IsTrue(HoverHintMath.ShowInkwellHint(false, pen));
            Assert.IsTrue(HoverHintMath.ShowInkwellHint(true, eraser), "el portátil se guarda con cualquier mano");
        }
    }
}

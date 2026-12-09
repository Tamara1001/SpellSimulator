using NUnit.Framework;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>lienzos20: cuando una hoja agarrada sale de la mano a distancia y cuando vuelve.</summary>
    public class CanvasReachTests
    {
        [Test]
        public void Vr_StickAdelanteLaAleja_StickQuietoNo()
        {
            Assert.IsTrue(CanvasReachMath.GoOut(true, 0.8f, 0f, true, false));
            Assert.IsFalse(CanvasReachMath.GoOut(true, 0.3f, 0f, true, false), "un roce del stick no la saca");
            Assert.IsFalse(CanvasReachMath.GoOut(true, -0.9f, 0f, true, false));
            Assert.IsFalse(CanvasReachMath.GoOut(true, 0f, 1f, true, true), "en VR la rueda y el clic derecho no cuentan");
        }

        [Test]
        public void Pc_RuedaAdelanteOClicDerecho_LaAlejan()
        {
            Assert.IsTrue(CanvasReachMath.GoOut(false, 0f, 1f, true, false));
            Assert.IsTrue(CanvasReachMath.GoOut(false, 0f, 0f, true, true), "clic derecho: rotar");
            Assert.IsFalse(CanvasReachMath.GoOut(false, 0f, -1f, true, false), "rueda atras: ya esta en la mano");
            Assert.IsFalse(CanvasReachMath.GoOut(false, 0f, 1f, false, false), "rueda de una perilla, Shift o vista completa");
            Assert.IsFalse(CanvasReachMath.GoOut(false, 1f, 0f, true, false), "en PC el stick no cuenta");
        }

        [Test]
        public void Vuelve_SoloAlAcercarlaDelTodo()
        {
            Assert.IsTrue(CanvasReachMath.GoBack(true, -0.8f, 0f, true, 0.3f, 0.3f));
            Assert.IsFalse(CanvasReachMath.GoBack(true, -0.8f, 0f, true, 0.8f, 0.3f), "todavia se puede acercar");
            Assert.IsFalse(CanvasReachMath.GoBack(true, 0.8f, 0f, true, 0.3f, 0.3f));
            Assert.IsTrue(CanvasReachMath.GoBack(false, 0f, -1f, true, 0.6f, 0.6f));
            Assert.IsFalse(CanvasReachMath.GoBack(false, 0f, -1f, false, 0.6f, 0.6f));
            Assert.IsFalse(CanvasReachMath.GoBack(false, 0f, 1f, true, 0.6f, 0.6f));
        }

        [Test]
        public void Histeresis_NoSaleYVuelveConElMismoStick()
        {
            // Con el stick quieto en el medio no pasa nada en ninguno de los dos sentidos.
            Assert.IsFalse(CanvasReachMath.GoOut(true, 0f, 0f, true, false));
            Assert.IsFalse(CanvasReachMath.GoBack(true, 0f, 0f, true, 0.3f, 0.3f));
            Assert.Greater(CanvasReachMath.StickOut, 0f);
            Assert.Less(CanvasReachMath.StickIn, 0f);
        }
    }
}

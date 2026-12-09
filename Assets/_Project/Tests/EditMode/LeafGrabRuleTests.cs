using NUnit.Framework;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>
    /// Qué botón agarra qué cerca de una hoja (libros24): el Gatillo de abajo, el libro; el de arriba, la hoja (mano libre, sobre el
    /// borde). Medidas del libro en la mano: hoja de 0,17 m de ancho y 0,23 m de alto.
    /// </summary>
    public class LeafGrabRuleTests
    {
        private const float W = 0.17f, HalfH = 0.115f;

        [Test]
        public void GatilloDeAbajo_SiempreAgarraElLibro()
        {
            // Sobre el borde, en el medio de la hoja o lejos: nunca la hoja.
            Assert.AreEqual(LeafGrabTarget.Book, LeafGrabRule.Resolve(true, false, true, W, 0f, 0f, W, HalfH));
            Assert.AreEqual(LeafGrabTarget.Book, LeafGrabRule.Resolve(true, false, true, W * 0.5f, 0f, 0f, W, HalfH));
            Assert.AreEqual(LeafGrabTarget.Book, LeafGrabRule.Resolve(true, false, true, W, 0f, 0.4f, W, HalfH));
            // Los dos a la vez: gana el libro.
            Assert.AreEqual(LeafGrabTarget.Book, LeafGrabRule.Resolve(true, true, true, W, 0f, 0f, W, HalfH));
        }

        [Test]
        public void GatilloDeArriba_SobreElBorde_AgarraLaHoja()
        {
            Assert.AreEqual(LeafGrabTarget.Leaf, LeafGrabRule.Resolve(false, true, true, W, 0f, 0f, W, HalfH));
            // Justo afuera del borde y en la esquina de abajo, a 3 cm del papel, también.
            Assert.AreEqual(LeafGrabTarget.Leaf, LeafGrabRule.Resolve(false, true, true, W + 0.02f, -HalfH, 0.03f, W, HalfH));
            Assert.AreEqual(LeafGrabTarget.Leaf, LeafGrabRule.Resolve(false, true, true, W - 0.04f, HalfH, -0.03f, W, HalfH));
        }

        [Test]
        public void GatilloDeArriba_LejosDelBorde_NoAgarraNada()
        {
            // En el medio de la hoja, cerca del lomo, muy afuera, muy arriba o lejos del papel: queda para botones y rayo.
            Assert.AreEqual(LeafGrabTarget.None, LeafGrabRule.Resolve(false, true, true, W * 0.5f, 0f, 0f, W, HalfH));
            Assert.AreEqual(LeafGrabTarget.None, LeafGrabRule.Resolve(false, true, true, 0.01f, 0f, 0f, W, HalfH));
            Assert.AreEqual(LeafGrabTarget.None, LeafGrabRule.Resolve(false, true, true, W + 0.06f, 0f, 0f, W, HalfH));
            Assert.AreEqual(LeafGrabTarget.None, LeafGrabRule.Resolve(false, true, true, W, HalfH + 0.06f, 0f, W, HalfH));
            Assert.AreEqual(LeafGrabTarget.None, LeafGrabRule.Resolve(false, true, true, W, 0f, 0.08f, W, HalfH));
        }

        [Test]
        public void GatilloDeArriba_ConHerramienta_Dibuja()
        {
            // La mano con la pluma usa el gatillo para dibujar aunque esté sobre el borde.
            Assert.AreEqual(LeafGrabTarget.None, LeafGrabRule.Resolve(false, true, false, W, 0f, 0f, W, HalfH));
            Assert.IsFalse(LeafGrabRule.TakesLeaf(true, false, true));
        }

        [Test]
        public void SinApretar_NoAgarraNada()
        {
            Assert.AreEqual(LeafGrabTarget.None, LeafGrabRule.Resolve(false, false, true, W, 0f, 0f, W, HalfH));
            Assert.IsFalse(LeafGrabRule.TakesLeaf(false, true, true));
            Assert.IsTrue(LeafGrabRule.TakesLeaf(true, true, true));
        }
    }
}

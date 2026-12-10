using NUnit.Framework;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>plumas26: la bandeja del portaplumas sostiene la pluma acostada sin que se escurra ni gire de costado.</summary>
    public class Plumas26Tests
    {
        /// <summary>Largo y diametro de la pluma (ToolModels.Pen: capsula de 0,205 × 0,022 m, centrada en el pivote).</summary>
        private const float PenLength = 0.205f, PenDiameter = 0.022f;

        [Test]
        public void Bandeja_LaPlumaEntraAcostada()
        {
            Assert.Greater(PenRests.InnerLength, PenLength + 0.03f, "entra a lo largo con margen");
            Assert.Greater(PenRests.InnerWidth, PenDiameter * 2f, "entra a lo ancho");
            Assert.Less(PenRests.InnerWidth, PenLength * 0.5f, "no puede quedar cruzada");
            Assert.Greater(PenRests.RimHeight, PenDiameter, "el borde es mas alto que la pluma: no rueda afuera");
        }

        [Test]
        public void Poste_ALaManoYChequeoDe2m()
        {
            Assert.That(PenRests.PostHeight, Is.InRange(0.7f, 1.1f));
            Assert.AreEqual(2f, PenRests.MaxCanvasDistance, 1e-5f);
        }
    }
}

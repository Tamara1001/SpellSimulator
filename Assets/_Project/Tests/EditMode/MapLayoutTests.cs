using NUnit.Framework;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>
    /// KI-216: la línea base del mapa se versiona con la escena, y un Build que encuentra demasiados "ajustes manuales" (señal de
    /// que la escena y la línea base no son del mismo Build, como las 199 entradas falsas de la PC1) no los guarda.
    /// </summary>
    public class MapLayoutTests
    {
        [Test]
        public void LaLineaBaseSeVersionaJuntoALosOverrides()
        {
            StringAssert.StartsWith("Assets/_Project/Data/", MapLayout.BaselinePath);
        }

        [Test]
        public void PocosCambiosSonAjustesAMano_MuchosNo()
        {
            Assert.IsTrue(MapLayout.IsPlausibleManualEdit(0));
            Assert.IsTrue(MapLayout.IsPlausibleManualEdit(11));   // la primera captura real fueron 11 objetos
            Assert.IsTrue(MapLayout.IsPlausibleManualEdit(MapLayout.MaxManualEdits));
            Assert.IsFalse(MapLayout.IsPlausibleManualEdit(MapLayout.MaxManualEdits + 1));
            Assert.IsFalse(MapLayout.IsPlausibleManualEdit(199));  // KI-216
        }
    }
}

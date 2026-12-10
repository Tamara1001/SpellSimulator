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

        [Test]
        public void LosTextosGeneradosDeLosCartelesNoSonOverrides()
        {
            // mapa28: «Label» de un cartel lo mueve un paso posterior del Build; no cuenta como ajuste a mano.
            Assert.IsTrue(MapLayout.IsGeneratedLabelPath("Map/TowerTutorial/TutorialActive/Note_Tutorial_Skip/Label"));
            Assert.IsTrue(MapLayout.IsGeneratedLabelPath("Map/TowerTutorial/Note_Tutorial_Skip_3/LabelBack"));
            Assert.IsFalse(MapLayout.IsGeneratedLabelPath("Map/Tower/Stations/WindTable"));
            Assert.IsFalse(MapLayout.IsGeneratedLabelPath("Label"));   // una raiz con ese nombre no es el texto de un cartel
        }
    }
}

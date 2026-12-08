using NUnit.Framework;
using SpellSimulator.UI;

namespace SpellSimulator.Tests
{
    public class MainMenuRoomTextTests
    {
        [Test]
        public void ElAnfitrionSaleDelNombreDeLaSala()
        {
            Assert.AreEqual("Al", MainMenuRoomText.HostOf("Sala de Al"));
            Assert.AreEqual("Tami", MainMenuRoomText.HostOf("  sala de Tami "));
            Assert.AreEqual("Torre norte", MainMenuRoomText.HostOf("Torre norte"));
            Assert.AreEqual("Sala de", MainMenuRoomText.HostOf("Sala de"));
            Assert.AreEqual(MainMenuRoomText.Unnamed, MainMenuRoomText.HostOf(null));
            Assert.AreEqual(MainMenuRoomText.Unnamed, MainMenuRoomText.HostOf("   "));
        }

        [Test]
        public void InicialEnMayusculaOSignoSiNoHayNombre()
        {
            Assert.AreEqual("A", MainMenuRoomText.Initial("al"));
            Assert.AreEqual("?", MainMenuRoomText.Initial(""));
            Assert.AreEqual("?", MainMenuRoomText.Initial(MainMenuRoomText.Unnamed));
        }

        [Test]
        public void CuentaAcotadaYRotulo()
        {
            Assert.AreEqual("1/4", MainMenuRoomText.Count(1, 4));
            Assert.AreEqual("0/1", MainMenuRoomText.Count(-2, 0));
            Assert.AreEqual("4/4", MainMenuRoomText.Count(9, 4));
            Assert.AreEqual("mago", MainMenuRoomText.CountNoun(1));
            Assert.AreEqual("magos", MainMenuRoomText.CountNoun(3));
        }

        [Test]
        public void TituloDeLaListaNuncaMuestraCodigos()
        {
            Assert.AreEqual("Buscando salas…", MainMenuRoomText.ListTitle(0, true, null));
            Assert.AreEqual("No hay salas abiertas por ahora.", MainMenuRoomText.ListTitle(0, false, null));
            Assert.AreEqual("Hay 1 sala abierta", MainMenuRoomText.ListTitle(1, false, null));
            Assert.AreEqual("Hay 3 salas abiertas", MainMenuRoomText.ListTitle(3, false, null));
            StringAssert.StartsWith("No se pudo", MainMenuRoomText.ListTitle(0, false, "sin red"));
        }
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using SpellSimulator.Core;

namespace SpellSimulator.Tests
{
    public class KeyBindingTableTests
    {
        [Test]
        public void ResolveUsaLaDeFabricaYLaReasignada()
        {
            Assert.AreEqual("<b>E</b> agarra", KeyBindingTable.Resolve("<b>{k:interact}</b> agarra"));
            Assert.AreEqual("<b>Espacio</b> y Shift izq.", KeyBindingTable.Resolve("<b>{k:jump}</b> y {k:run}"));
            Assert.AreEqual("G agarra", KeyBindingTable.Resolve("{k:interact} agarra", id => id == "interact" ? "g" : "x"));
            Assert.AreEqual("sin marcas {k:nada}", KeyBindingTable.Resolve("sin marcas {k:nada}"));
        }

        [Test]
        public void NombresEnPantalla()
        {
            Assert.AreEqual("Retroceso", KeyBindingTable.Display("backspace"));
            Assert.AreEqual("F3", KeyBindingTable.Display("f3"));
            Assert.AreEqual("1", KeyBindingTable.Display("digit1"));
            Assert.AreEqual("leftShift", KeyBindingTable.KeyOfPath("<Keyboard>/leftShift"));
        }

        [Test]
        public void GuardarSoloLoDistintoDeFabrica()
        {
            var changes = new Dictionary<string, string> { { "interact", "g" }, { "jump", "space" }, { "falso", "x" } };
            string saved = KeyBindingTable.Serialize(changes);
            Assert.AreEqual("interact=g", saved);
            var back = KeyBindingTable.Deserialize(saved + ";roto;jump=;nada=z");
            Assert.AreEqual(1, back.Count);
            Assert.AreEqual("g", back["interact"]);
        }

        [Test]
        public void SinTeclasRepetidasDeFabrica()
        {
            var seen = new HashSet<string>();
            foreach (var info in KeyBindingTable.All) Assert.IsTrue(seen.Add(info.DefaultKey), info.Id);
        }
    }
}

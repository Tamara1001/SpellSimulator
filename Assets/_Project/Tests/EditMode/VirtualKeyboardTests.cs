using NUnit.Framework;
using SpellSimulator.Learning;

namespace SpellSimulator.Tests
{
    public class VirtualKeyboardTests
    {
        private static int IndexOf(string key)
        {
            for (int i = 0; i < VirtualKeyboard.KeyCount; i++) if (VirtualKeyboard.KeyAt(i) == key) return i;
            return -1;
        }

        private static string Type(string text, string keys)
        {
            foreach (char c in keys) text = VirtualKeyboard.Press(text, IndexOf(c.ToString()));
            return text;
        }

        [Test]
        public void LaGrillaCubreTodasLasCeldas()
        {
            Assert.AreEqual(VirtualKeyboard.Columns * VirtualKeyboard.Rows, VirtualKeyboard.KeyCount);
            for (int i = 0; i < VirtualKeyboard.KeyCount; i++) Assert.IsNotNull(VirtualKeyboard.KeyAt(i), "tecla " + i);
            Assert.IsTrue(IndexOf("a") >= 0 && IndexOf("ñ") >= 0 && IndexOf(VirtualKeyboard.Space) >= 0 && IndexOf(VirtualKeyboard.Backspace) >= 0);
        }

        [Test]
        public void MayusculaAlPrincipioYDespuesDeEspacio()
        {
            Assert.AreEqual("Mi Ola", Type("", "mi ola"));
        }

        [Test]
        public void BorrarYEspaciosSeCuidan()
        {
            Assert.AreEqual("Ab", Type("", "ab"));
            string t = VirtualKeyboard.Press("Ab", IndexOf(VirtualKeyboard.Backspace));
            Assert.AreEqual("A", t);
            Assert.AreEqual("", VirtualKeyboard.Press("", IndexOf(VirtualKeyboard.Backspace)));
            Assert.AreEqual("", VirtualKeyboard.Press("", IndexOf(VirtualKeyboard.Space)), "sin espacio al principio");
            Assert.AreEqual("A ", VirtualKeyboard.Press("A ", IndexOf(VirtualKeyboard.Space)), "sin espacios dobles");
        }

        [Test]
        public void RespetaElLargoMaximoYTeclasInvalidas()
        {
            string full = new string('x', SpellLibrary.MaxNameLength);
            Assert.AreEqual(full, VirtualKeyboard.Press(full, IndexOf("a")));
            Assert.AreEqual(full.Substring(1), VirtualKeyboard.Press(full, IndexOf(VirtualKeyboard.Backspace)));
            Assert.AreEqual("Hi", VirtualKeyboard.Press("Hi", 999));
            Assert.AreEqual("Ñ", VirtualKeyboard.Press("", IndexOf("ñ")));
        }
    }
}

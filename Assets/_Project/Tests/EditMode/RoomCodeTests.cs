using NUnit.Framework;
using SpellSimulator.Net;

namespace SpellSimulator.Tests
{
    /// <summary>salas26: formato del código de sala (limpiar lo escrito, mostrarlo para dictar, frenar lo que seguro está mal).</summary>
    public class RoomCodeTests
    {
        [Test]
        public void Normalize_KeepsOnlyUppercaseLettersAndDigits()
        {
            Assert.AreEqual("K7M4QX", RoomCodeMath.Normalize(" k7m-4qx "));
            Assert.AreEqual("K7M4QX", RoomCodeMath.Normalize("K7M 4QX"));
            Assert.AreEqual("K7M4QX", RoomCodeMath.Normalize("k7m​4qx"), "carácter invisible de algún teclado");
            Assert.AreEqual("", RoomCodeMath.Normalize(null));
            Assert.AreEqual("B", RoomCodeMath.Normalize("áb!"), "solo letras ASCII: los códigos no llevan tildes ni signos");
        }

        [Test]
        public void Display_GroupsSixInTwoGroupsOfThree()
        {
            Assert.AreEqual("K7M 4QX", RoomCodeMath.Display("k7m4qx"));
            Assert.AreEqual("K7M 4QX", RoomCodeMath.Display("K7M-4QX"));
            Assert.AreEqual("ABCD", RoomCodeMath.Display("abcd"), "otro largo, tal cual");
            Assert.AreEqual("", RoomCodeMath.Display(""));
            Assert.AreEqual("127.0.0.1:7777", RoomCodeMath.Display("127.0.0.1:7777"), "IP directa de pruebas");
        }

        [Test]
        public void Problem_OnlyStopsEmptyOrTooShort()
        {
            StringAssert.Contains("Escribí", RoomCodeMath.Problem("  - "));
            StringAssert.Contains("faltan", RoomCodeMath.Problem("K7"));
            Assert.IsNull(RoomCodeMath.Problem("k7m 4qx"));
            Assert.IsNull(RoomCodeMath.Problem("K7M4QXZ"), "el largo exacto lo valida el servicio");
        }

        [Test]
        public void HostLine_SaysIfPrivateAndShowsTheCode()
        {
            string line = RoomCodeMath.HostLine("k7m4qx", true);
            StringAssert.Contains("privada", line);
            StringAssert.Contains("K7M 4QX", line);
            StringAssert.Contains("lista", RoomCodeMath.HostLine("k7m4qx", false));
            Assert.AreEqual("Sala privada.", RoomCodeMath.HostLine("", true));
        }
    }
}

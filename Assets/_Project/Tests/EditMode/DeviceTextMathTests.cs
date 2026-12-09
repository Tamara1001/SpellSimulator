using NUnit.Framework;
using SpellSimulator.Player;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>textos24: texto de cartel por dispositivo, con caída manos → mandos → PC.</summary>
    public class DeviceTextMathTests
    {
        [Test]
        public void CadaDispositivoSuTexto()
        {
            Assert.AreEqual("pc", DeviceTextMath.For(HintDevice.Pc, "pc", "vr", "manos"));
            Assert.AreEqual("vr", DeviceTextMath.For(HintDevice.Controllers, "pc", "vr", "manos"));
            Assert.AreEqual("manos", DeviceTextMath.For(HintDevice.Hands, "pc", "vr", "manos"));
        }

        [Test]
        public void LoQueFaltaCaeAlAnterior()
        {
            Assert.AreEqual("vr", DeviceTextMath.For(HintDevice.Hands, "pc", "vr", null));
            Assert.AreEqual("pc", DeviceTextMath.For(HintDevice.Hands, "pc", null, ""));
            Assert.AreEqual("pc", DeviceTextMath.For(HintDevice.Controllers, "pc", "", "manos"));
            Assert.AreEqual("", DeviceTextMath.For(HintDevice.Pc, null, "vr", "manos"));
        }
    }
}

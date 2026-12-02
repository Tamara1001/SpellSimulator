using NUnit.Framework;
using SpellSimulator.UI;

namespace SpellSimulator.Tests
{
    /// <summary>Ayuda de la mano en VR: solo con el gesto de mirar la palma, y solo lo disponible en ese momento.</summary>
    public class VrHandHelpTests
    {
        [Test]
        public void SoloConElGestoYSinEstarOcupado()
        {
            Assert.IsTrue(VrHandHelpText.Wants(false, 0.8f, 0.95f, 0.4f, false));
            Assert.IsFalse(VrHandHelpText.Wants(false, 0.2f, 0.95f, 0.4f, false), "mano de costado");
            Assert.IsFalse(VrHandHelpText.Wants(false, 0.8f, 0.5f, 0.4f, false), "sin mirarla");
            Assert.IsFalse(VrHandHelpText.Wants(false, 0.8f, 0.95f, 0.9f, false), "lejos");
            Assert.IsFalse(VrHandHelpText.Wants(true, 0.8f, 0.95f, 0.4f, true), "ocupado");
        }

        [Test]
        public void Histeresis_UnaVezVisibleAguantaMas()
        {
            Assert.IsFalse(VrHandHelpText.Wants(false, 0.45f, 0.85f, 0.4f, false));
            Assert.IsTrue(VrHandHelpText.Wants(true, 0.45f, 0.85f, 0.4f, false));
        }

        [Test]
        public void ManoVacia_NoMuestraNada()
        {
            Assert.IsEmpty(VrHandHelpText.Compose(null, false, false, false, false));
        }

        [Test]
        public void Pluma_EmpiezaPorLaRecargaYNoPasaElMaximo()
        {
            var rows = VrHandHelpText.Compose("Clic: a | Clic der.: b | E: c | Q: d | V: e | T: f", true, true, false, false);
            Assert.AreEqual("Tintero", rows[0].Key);
            Assert.AreEqual(VrHandHelpText.MaxRows, rows.Count);
        }
    }
}

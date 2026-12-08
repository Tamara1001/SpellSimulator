using NUnit.Framework;
using SpellSimulator.Learning;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>La lampara de la luz del Archivo queda prendida para siempre: marca en el progreso (pedido de Tamara, 2026-12-07).</summary>
    public class LampProgressTests
    {
        [Test]
        public void Marca_SeGuardaYVuelveDelJson()
        {
            var state = new DiscoveryState();
            string key = LampProgress.Key("TutLamp_archive_light");
            Assert.IsFalse(state.HasMark(key));
            Assert.IsTrue(state.Mark(key), "nueva");
            Assert.IsFalse(state.Mark(key), "ya estaba");
            var back = DiscoveryState.FromJson(state.ToJson());
            Assert.IsTrue(back.HasMark(key), "sobrevive al guardado");
        }

        [Test]
        public void ProgresoViejo_SinMarcas_CargaSinLampara()
        {
            var state = DiscoveryState.FromJson("{ \"version\": 2, \"glyphs\": [\"fire\"], \"books\": [], \"spells\": [] }");
            Assert.IsTrue(state.Knows("fire"));
            Assert.IsFalse(state.HasMark(LampProgress.Key("TutLamp_archive_light")));
        }

        [Test]
        public void Reinicio_BorraLaMarca()
        {
            var state = DiscoveryState.Starting(new[] { "fire" });
            Assert.IsFalse(state.HasMark(LampProgress.Key("TutLamp_archive_light")), "el estado inicial no trae la lampara prendida");
            Assert.AreNotEqual(LampProgress.Key("a"), LampProgress.Key("b"), "cada lampara tiene su marca");
        }
    }
}

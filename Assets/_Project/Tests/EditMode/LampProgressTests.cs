using NUnit.Framework;
using SpellSimulator.Learning;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>
    /// La lampara de la luz del Archivo deja una marca en el progreso (pedido de Tamara, 2026-12-07). archivo26: ya no queda prendida para
    /// siempre; dura <see cref="LampGlowMath.LitSeconds"/> s y se apaga suave (LampGlowMath, abajo).
    /// </summary>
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

    /// <summary>archivo26 (Tamara 2026-12-09): la lampara de la luz queda prendida 2 a 3 minutos y se apaga suave.</summary>
    public class LampGlowMathTests
    {
        [Test]
        public void Prendida_DosMinutosYMedioYApagadoSuave()
        {
            Assert.AreEqual(0f, LampGlowMath.Level(-1f), "sin prender");
            Assert.AreEqual(1f, LampGlowMath.Level(0f));
            Assert.AreEqual(1f, LampGlowMath.Level(LampGlowMath.LitSeconds));
            Assert.That(LampGlowMath.LitSeconds, Is.InRange(120f, 180f), "«2 o 3 minutos»");
            float mid = LampGlowMath.Level(LampGlowMath.LitSeconds + LampGlowMath.FadeSeconds * 0.5f);
            Assert.That(mid, Is.InRange(0.2f, 0.8f), "a mitad del apagado");
            Assert.Greater(LampGlowMath.Level(LampGlowMath.LitSeconds + 1f), LampGlowMath.Level(LampGlowMath.LitSeconds + 2f), "baja de a poco");
            Assert.AreEqual(0f, LampGlowMath.Level(LampGlowMath.LitSeconds + LampGlowMath.FadeSeconds + 0.01f));
        }

        [Test]
        public void LaPrende_SoloLuzValidaQueSalio()
        {
            var ir = new SpellSimulator.Compiler.SpellIR { valid = true, active = true, element = SpellSimulator.Compiler.ElementType.Light };
            Assert.IsTrue(LampGlowMath.Lights(ir));
            ir.active = false;
            Assert.IsFalse(LampGlowMath.Lights(ir), "anillo abierto: no sale");
            ir.active = true; ir.element = SpellSimulator.Compiler.ElementType.Fire;
            Assert.IsFalse(LampGlowMath.Lights(ir), "fuego");
        }

        [Test]
        public void Foco_AsomaDebajoDeLaPantalla()
        {
            // La pantalla de la lampara de pie del Archivo empieza 6 a 9 cm debajo del punto de la lampara (1,30 contra 1,36 del catalogo y 1,39 en la escena)
            // y el foco del mapa es una caja de 0,2 m: con la bajada, su borde de arriba queda debajo del borde de la pantalla.
            float top = LampGlowMath.BulbDrop + 0.1f * LampGlowMath.BulbScale;
            Assert.LessOrEqual(top, -0.06f + 0.01f);
            Assert.Less(LampGlowMath.Range(true), LampGlowMath.Range(false), "en VR, menos alcance");
        }
    }
}

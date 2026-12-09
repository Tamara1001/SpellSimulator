using NUnit.Framework;
using SpellSimulator.UI;

namespace SpellSimulator.Tests
{
    /// <summary>Traduccion de pistas de controles por dispositivo (PC / VR / gamepad).</summary>
    public class ControlSchemeTests
    {
        [Test]
        public void Pc_DevuelveElMismoTexto()
        {
            const string h = "Clic: dibujar | R: tinta | Q: arrojar";
            Assert.AreSame(h, ControlScheme.ConvertHints(h, ControlDevice.Pc));
        }

        [Test]
        public void Vr_TraduceTeclasYNoDiceGrip()
        {
            string r = ControlScheme.ConvertHints("Clic: dibujar | E: Agarrar | Q: arrojar | V: cambiar tinta", ControlDevice.Vr);
            // controles21: agarrar es el gatillo de abajo; el de arriba (índice) usa. controles23: se nombran así.
            Assert.AreEqual("Gatillo de arriba: dibujar | Gatillo de abajo: Agarrar | A mantenida: cambiar tinta", r);
            StringAssert.DoesNotContain("rip", r);
        }

        [Test]
        public void Vr_OmiteTeclasSinEquivalenteYExplicaLaTinta()
        {
            string r = ControlScheme.ConvertHints("Tab: Vista completa | R: Recargar tinta | F: dar vuelta", ControlDevice.Vr);
            Assert.AreEqual("Stick der. clic: Vista de frente | A: Recargar tinta", r);
        }

        [Test]
        public void Vr_DejaIntactasLasPistasYaEscritasParaVr()
        {
            const string h = "Gatillo de arriba o apoyar la punta: dibujar | B: otro objeto | Y: tinta";
            Assert.AreEqual(h, ControlScheme.ConvertHints(h, ControlDevice.Vr));
            // Deshacer es siempre X (A recarga).
            Assert.AreEqual("X: deshacer | X: deshacer", ControlScheme.ConvertHints("A/X: deshacer | Clic der.: deshacer", ControlDevice.Vr));
        }

        [Test]
        public void Gamepad_TraduceYOmite()
        {
            string r = ControlScheme.ConvertHints("Clic: dibujar | Ctrl+Z: deshacer | Rueda: tamaño | E: agarrar", ControlDevice.Gamepad);
            Assert.AreEqual("LT: dibujar | B: deshacer | Cruceta ▲▼: tamaño | RT: agarrar", r);
            Assert.AreEqual("Cruceta ▲▼: tamaño", ControlScheme.ConvertHints("Rueda: tamaño | 5-0: grosor", ControlDevice.Gamepad));
        }

        [Test]
        public void Gamepad_MapaCompleto_SinHuecosDePc()
        {
            // tanda gamepad21: lo que antes se omitia en el mando ahora tiene boton.
            string r = ControlScheme.ConvertHints("V: tinta | Tab: vista | Esc: pausa | Retroceso: reiniciar | Clic der.+mouse: girar | 1-0: objeto", ControlDevice.Gamepad);
            Assert.AreEqual("X mantenida: tinta | Select: vista | Start: pausa | Select mantenido: reiniciar | B mantenido + stick der.: girar | Cruceta ◀▶: objeto", r);
            Assert.AreEqual(KeyShape.Pill, ControlScheme.ShapeOf("Select mantenido"));
            Assert.AreEqual(KeyShape.Pill, ControlScheme.ShapeOf("Cruceta ▲▼"));
        }

        [Test]
        public void Cache_DevuelveLaMismaCadena()
        {
            const string h = "E: Agarrar | Tab: Vista completa";
            Assert.AreSame(ControlScheme.ConvertHints(h, ControlDevice.Vr), ControlScheme.ConvertHints(h, ControlDevice.Vr));
        }

        [Test]
        public void Formas()
        {
            Assert.AreEqual(KeyShape.Round, ControlScheme.ShapeOf("A"));
            Assert.AreEqual(KeyShape.Pill, ControlScheme.ShapeOf("Gatillo de arriba"));
            Assert.AreEqual(KeyShape.Pill, ControlScheme.ShapeOf("Gatillo de abajo"));
            Assert.AreEqual(KeyShape.Pill, ControlScheme.ShapeOf("Stick arriba/abajo"));
            Assert.AreEqual(KeyShape.Key, ControlScheme.ShapeOf("E"));
        }

        [Test]
        public void ToRich_ColoreBotones()
        {
            Assert.AreEqual("<b><color=#B83D47>A</color></b> · Saltear", ControlScheme.ToRich("[A] · Saltear"));
            Assert.AreEqual("<b>1</b> x", ControlScheme.ToRich("[1] x"));
            Assert.AreEqual("sin corchetes", ControlScheme.ToRich("sin corchetes"));
        }

        [Test]
        public void ToRich_GatillosPorPosicionConIconoYTeclasEnRojo()
        {
            // textos23: «Gatillo de abajo» agarra (vr_grip), «Gatillo de arriba» usa (vr_trigger); las teclas de PC también en rojo.
            Assert.AreEqual("<sprite name=\"vr_grip\"> <b><color=#B83D47>Gatillo de abajo</color></b>: agarrá",
                ControlScheme.ToRich("[Gatillo de abajo]: agarrá"));
            Assert.AreEqual("<sprite name=\"vr_trigger\"> <b><color=#B83D47>Gatillo de arriba</color></b>",
                ControlScheme.ToRich("[Gatillo de arriba]"));
            Assert.AreEqual("<b><color=#B83D47>E</color></b>: leé", ControlScheme.ToRich("[E]: leé"));
            Assert.AreEqual("<b><color=#B83D47>Espacio</color></b>", ControlScheme.ToRich("[Espacio]"));
        }
    }
}

using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>Resplandor de lo que hay que tocar en la torre-tutorial (INFORMACION_PLAN §E7, estilo A).</summary>
    public class InteractHintRulesTests
    {
        private static int[] Counts() => new int[InteractHintRules.KindCount];

        [Test]
        public void Piso1_TorreVieja_PlumaYTintero_LibroCalcosYCaballete()
        {
            int[] total = Counts(), used = Counts();
            total[(int)HintKind.Tool] = 2;
            total[(int)HintKind.Inkwell] = 1;
            total[(int)HintKind.Trace] = 3;
            total[(int)HintKind.Book] = 1;
            total[(int)HintKind.Easel] = 1;
            Assert.AreEqual(0, InteractHintRules.CurrentStep(1, total, used), "arranca por la pluma y el tintero");
            Assert.IsTrue(InteractHintRules.Visible(true, 1, 1, 0, HintKind.Tool, false));
            Assert.IsTrue(InteractHintRules.Visible(true, 1, 1, 0, HintKind.Inkwell, false));
            Assert.IsFalse(InteractHintRules.Visible(true, 1, 1, 0, HintKind.Trace, false), "los calcos esperan su turno");
            used[(int)HintKind.Tool] = 1;
            Assert.AreEqual(0, InteractHintRules.CurrentStep(1, total, used), "agarrar la pluma vacia no alcanza: falta cargarla");
            used[(int)HintKind.Inkwell] = 1;
            Assert.AreEqual(2, InteractHintRules.CurrentStep(1, total, used), "con la pluma cargada, el libro (sin RECARGAR, ese paso se saltea)");
            used[(int)HintKind.Book] = 1;
            Assert.AreEqual(3, InteractHintRules.CurrentStep(1, total, used), "los calcos");
            used[(int)HintKind.Trace] = 2;
            Assert.AreEqual(3, InteractHintRules.CurrentStep(1, total, used), "faltan calcos: brillan los que quedan");
            used[(int)HintKind.Trace] = 3;
            Assert.AreEqual(5, InteractHintRules.CurrentStep(1, total, used), "sin BORRAR, el caballete de la tierra");
            used[(int)HintKind.Easel] = 1;
            Assert.AreEqual(-1, InteractHintRules.CurrentStep(1, total, used), "piso cumplido: no brilla nada");
        }

        [Test]
        public void Piso1_PisoDeDibujo_SigueElCamino1a6()
        {
            // piso-dibujo20: 1 la mesa larga (pluma, tintero RECARGAR y el libro básico), 2-4 calcos, 5 borrar, 6 el atril de la tierra.
            int[] total = Counts(), used = Counts();
            total[(int)HintKind.Tool] = 1;
            total[(int)HintKind.Refill] = 1;
            total[(int)HintKind.Trace] = 3;
            total[(int)HintKind.Erase] = 1;
            total[(int)HintKind.Book] = 2;
            total[(int)HintKind.Easel] = 1;
            Assert.AreEqual(1, InteractHintRules.CurrentStep(1, total, used), "mesa 1: pluma y tinta");
            Assert.IsTrue(InteractHintRules.Visible(true, 1, 1, 1, HintKind.Refill, false));
            Assert.IsTrue(InteractHintRules.Visible(true, 1, 1, 1, HintKind.Tool, false), "la pluma de la mesa brilla junto al tintero");
            Assert.IsFalse(InteractHintRules.Visible(true, 1, 1, 1, HintKind.Trace, false));
            used[(int)HintKind.Refill] = 1;
            Assert.AreEqual(2, InteractHintRules.CurrentStep(1, total, used), "mesa 1: el libro");
            Assert.IsTrue(InteractHintRules.Visible(true, 1, 1, 2, HintKind.Book, false));
            used[(int)HintKind.Book] = 1;
            Assert.AreEqual(3, InteractHintRules.CurrentStep(1, total, used), "con un libro alcanza: atriles 2 a 4, calcos");
            Assert.IsTrue(InteractHintRules.Visible(true, 1, 1, 3, HintKind.Trace, false));
            used[(int)HintKind.Trace] = 3;
            Assert.AreEqual(4, InteractHintRules.CurrentStep(1, total, used), "atril 5: borrar");
            Assert.IsTrue(InteractHintRules.Visible(true, 1, 1, 4, HintKind.Erase, false));
            used[(int)HintKind.Erase] = 1;
            Assert.AreEqual(5, InteractHintRules.CurrentStep(1, total, used), "atril 6: la tierra");
            Assert.IsTrue(InteractHintRules.Visible(true, 1, 1, 5, HintKind.Easel, false));
        }

        [Test]
        public void SinObjetosDeLaClave_ElPasoSeSaltea()
        {
            int[] total = Counts(), used = Counts();
            total[(int)HintKind.Book] = 1;   // sin plumas, tinteros, calcos ni borrar en el piso
            Assert.AreEqual(2, InteractHintRules.CurrentStep(1, total, used));
        }

        [Test]
        public void CajasDeTiroYDeLaPila_SonCajas()
        {
            foreach (string box in TowerTutorialNames.ThrowBoxes) Assert.IsTrue(InteractHint.IsCrateName(box), box);
            Assert.IsTrue(InteractHint.IsCrateName("TutorialCrate_A"));
            Assert.IsTrue(InteractHint.IsCrateName("TutorialBox_B"));
            Assert.IsFalse(InteractHint.IsCrateName("Exercise_Pin_Frame"));
            Assert.AreEqual("_Paper", TowerTutorialNames.PaperSuffix);
            Assert.AreEqual("_Frame", TowerTutorialNames.FrameSuffix);
        }

        [Test]
        public void Piso2_LaPilaPideTodasLasCajas()
        {
            int[] total = Counts(), used = Counts();
            total[(int)HintKind.Crate] = 3;
            used[(int)HintKind.Crate] = 2;
            Assert.AreEqual(0, InteractHintRules.CurrentStep(2, total, used));
            used[(int)HintKind.Crate] = 3;
            Assert.AreEqual(-1, InteractHintRules.CurrentStep(2, total, used));
        }

        [Test]
        public void SoloBrilla_ConTutorialActivo_YEnElPisoDelJugador()
        {
            Assert.IsFalse(InteractHintRules.Visible(false, 1, 1, 0, HintKind.Tool, false), "sin tutorial");
            Assert.IsFalse(InteractHintRules.Visible(true, 0, 1, 0, HintKind.Tool, false), "otro piso");
            Assert.IsFalse(InteractHintRules.Visible(true, -1, 1, 0, HintKind.Tool, false), "afuera de la torre");
            Assert.IsFalse(InteractHintRules.Visible(true, 1, 1, -1, HintKind.Tool, false), "piso cumplido");
            Assert.IsTrue(InteractHintRules.Visible(true, 0, 0, 0, HintKind.Easel, false));
        }

        [Test]
        public void Latido_YAncho_EnRango()
        {
            for (float t = 0f; t < 3f; t += 0.07f)
            {
                float p = InteractHintRules.Pulse(t);
                Assert.That(p, Is.InRange(0f, 1f));
                float w = InteractHintRules.Width(0.01f, p);
                Assert.That(w, Is.InRange(0.01f * InteractHintRules.PulseMin - 1e-6f, 0.01f * InteractHintRules.PulseMax + 1e-6f));
            }
            Assert.AreEqual(InteractHintRules.MinWidth, InteractHintRules.BaseWidth(0.05f), 1e-6f, "una pluma no queda con un hilo invisible");
            Assert.AreEqual(InteractHintRules.MaxWidth, InteractHintRules.BaseWidth(3f), 1e-6f, "un caballete no queda con un borde grueso");
            Assert.AreEqual(InteractHintRules.GoldLow, InteractHintRules.Tint(0f));
        }

        [Test]
        public void Apuntado_CedeElLugarAlContornoCrema()
        {
            var parent = new GameObject("Pluma");
            var child = new GameObject("Punta");
            var other = new GameObject("Libro");
            try
            {
                child.transform.SetParent(parent.transform);
                Assert.IsTrue(InteractHintRules.SameObject(parent.transform, parent.transform));
                Assert.IsTrue(InteractHintRules.SameObject(child.transform, parent.transform), "la entrada cuelga del apuntado");
                Assert.IsTrue(InteractHintRules.SameObject(parent.transform, child.transform), "el apuntado cuelga de la entrada");
                Assert.IsFalse(InteractHintRules.SameObject(other.transform, parent.transform));
                Assert.IsFalse(InteractHintRules.SameObject(parent.transform, null), "sin apuntado");
            }
            finally
            {
                Object.DestroyImmediate(parent);
                Object.DestroyImmediate(other);
            }
        }

        [Test]
        public void NombresDeLaTorre_CoincidenConElGenerador()
        {
            Assert.AreEqual(MapTutorial.PropsName, TowerTutorialNames.Props);
            Assert.AreEqual(MapTutorial.StoneDoorName, TowerTutorialNames.StoneDoor);
            Assert.AreEqual(MapTutorial.EaselEarthName, TowerTutorialNames.EaselEarth);
            Assert.AreEqual(MapTutorial.EaselDoorName, TowerTutorialNames.EaselDoor);
        }
    }
}

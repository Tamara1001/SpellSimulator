using NUnit.Framework;
using SpellSimulator.Learning;
using SpellSimulator.Player;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>ui25-textos: con las manos no se nombran gatillos, sticks ni botones; un solo juego de gestos en todas las ayudas.</summary>
    public class Ui25TextosTests
    {
        private static readonly string[] ControllerWords = { "Gatillo", "gatillo", "Stick", "stick", "[A]", "[B]", "[X]", "[Y]", "A/X" };

        private static void NoControllerWords(string text, string where)
        {
            Assert.IsNotNull(text, where);
            foreach (string w in ControllerWords) StringAssert.DoesNotContain(w, text, where + " nombra «" + w + "» con las manos");
        }

        [Test]
        public void CartelesDelTutorial_ConManosSinControlesDeMandos()
        {
            foreach (string note in new[] { "Note_Tutorial_Skip", "Note_Tutorial_Move", "Note_Tutorial_Crouch", "Note_Tutorial_Jump", "Note_Tutorial_Practice",
                         "Note_Tutorial_Grab", "Note_Tutorial_Pin", "Note_Tutorial_Upright", "Note_Tutorial_Target", "Note_Tutorial_Pile",
                         "Note_Tutorial_Refill", "Note_Tutorial_Book", "Note_Tutorial_Erase", "Note_Tutorial_Stone" })
            {
                NoControllerWords(VrTutorialTexts.TextFor(note, true), note);
                Assert.IsNotNull(VrTutorialTexts.TextFor(note, false), note + " (mandos)");
            }
            Assert.IsNull(VrTutorialTexts.TextFor("Note_Tutorial_TraceEarth", true), "los carteles sin controles no cambian");
        }

        [Test]
        public void AvisosDeArranque_PorDispositivo()
        {
            NoControllerWords(VrStartHints.Controls(true), "aviso de controles");
            NoControllerWords(VrStartHints.Menu(true), "aviso de menú");
            StringAssert.Contains("stick", VrStartHints.Controls(false));
        }

        [Test]
        public void ChuletaConManos_UsaElReloj()
        {
            foreach (string row in new[] { ControlHintMath.HandRowUndo, ControlHintMath.HandRowReload, ControlHintMath.HandRowSwitch })
            {
                StringAssert.Contains("reloj", row.ToLowerInvariant(), row);
                StringAssert.DoesNotContain("dorso", row, row);
            }
        }

        [Test]
        public void UnSoloJuegoDeGestos_EnGrimorioYCartel()
        {
            string grimoire = GrimoireTexts.Hands;
            foreach (string gesture in new[] { "mirar la hora", "Girar", "Saltar", "Agacharse", "Teletransporte", "Pintar" })
            {
                StringAssert.Contains(gesture, grimoire, "el grimorio explica «" + gesture + "»");
                StringAssert.Contains(gesture.ToLowerInvariant(), VrControlsPanel.HandsText.ToLowerInvariant(), "el cartel explica «" + gesture + "»");
            }
            StringAssert.DoesNotContain("la muñeca es A/X", grimoire, "los toques en muñeca y dorso ya no se enseñan");
            StringAssert.Contains("tocarla con el dedo", GrimoireTexts.Magic[2].LeftBody + GrimoireTexts.Magic[2].RightBody, "el toque en los botones anda (ui25-vr C4)");
        }
    }
}

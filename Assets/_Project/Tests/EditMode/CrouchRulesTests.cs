using NUnit.Framework;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>terraza18: C alterna agacharse; bajo un techo no se para (y avisa) hasta tener lugar.</summary>
    public class CrouchRulesTests
    {
        [Test]
        public void C_UnToqueAgacha_OtroLevanta()
        {
            bool latched = CrouchRules.Toggle(false, true);
            Assert.IsTrue(latched, "un toque agacha");
            Assert.IsTrue(CrouchRules.Toggle(latched, false), "soltar no cambia nada (no es mantener)");
            Assert.IsFalse(CrouchRules.Toggle(latched, true), "otro toque levanta");
        }

        [Test]
        public void SinLugarArriba_SigueAgachado_YAvisa()
        {
            Assert.IsTrue(CrouchRules.StaysLow(true, false, false), "bajo la viga no se para");
            Assert.IsTrue(CrouchRules.StandBlocked(true, false, false), "y avisa");
            Assert.IsFalse(CrouchRules.StaysLow(true, false, true), "al salir de abajo se para solo");
            Assert.IsFalse(CrouchRules.StandBlocked(true, false, true));
        }

        // ctrlz25: Ctrl como modificador de un atajo no agacha.
        private static bool Run(ref CrouchRules.CtrlCrouchState s, bool ctrl, bool shortcut, float seconds, float dt = 0.02f)
        {
            bool low = false;
            for (float t = 0f; t < seconds - 1e-4f; t += dt) low = CrouchRules.CtrlCrouchStep(ref s, ctrl, shortcut, dt);
            return low;
        }

        [Test]
        public void CtrlSolo_Agacha_TrasLaGracia()
        {
            var s = new CrouchRules.CtrlCrouchState();
            Assert.IsFalse(Run(ref s, true, false, CrouchRules.CtrlGrace * 0.5f), "recien apretado todavia no baja");
            Assert.IsTrue(Run(ref s, true, false, CrouchRules.CtrlGrace), "mantenido solo, agacha");
            Assert.IsFalse(Run(ref s, false, false, 0.02f), "al soltar se para");
        }

        [Test]
        public void CtrlZ_NoAgacha()
        {
            var s = new CrouchRules.CtrlCrouchState();
            Assert.IsFalse(Run(ref s, true, false, 0.1f), "Ctrl primero (la Z llega despues)");
            Assert.IsFalse(Run(ref s, true, true, 0.1f), "Ctrl+Z");
            Assert.IsFalse(Run(ref s, true, false, 1f), "suelta la Z y sigue con Ctrl: no baja (era el salto de los brazos)");
            Assert.IsFalse(Run(ref s, false, false, 0.02f));
            Assert.IsTrue(Run(ref s, true, false, 0.5f), "un Ctrl nuevo, solo, vuelve a agachar");
        }

        [Test]
        public void CtrlConTabMantenida_NoAgacha()
        {
            // Dibujando con Tab mantenida: Tab ya esta apretada cuando llega el Ctrl.
            var s = new CrouchRules.CtrlCrouchState();
            Assert.IsFalse(Run(ref s, true, true, 1f));
        }

        [Test]
        public void YaAgachado_UnAtajoNoLoPara()
        {
            var s = new CrouchRules.CtrlCrouchState();
            Assert.IsTrue(Run(ref s, true, false, 0.5f));
            Assert.IsTrue(Run(ref s, true, true, 0.1f), "Ctrl+Z agachado: deshace y sigue abajo");
            Assert.IsTrue(Run(ref s, true, false, 0.1f));
        }

        [Test]
        public void TeclasDeMoverse_NoSonAtajo()
        {
            foreach (string k in new[] { "w", "a", "s", "d", "upArrow", "leftShift", "space", "leftCtrl", "c" })
                Assert.IsTrue(CrouchRules.CrouchCompatibleKey(k), k);
            foreach (string k in new[] { "z", "y", "tab", "g", "e", "r", "1" })
                Assert.IsFalse(CrouchRules.CrouchCompatibleKey(k), k);
        }

        [Test]
        public void PedirAgacharse_SiemprePuede_YNoAvisa()
        {
            Assert.IsTrue(CrouchRules.StaysLow(false, true, true));
            Assert.IsTrue(CrouchRules.StaysLow(false, true, false));
            Assert.IsFalse(CrouchRules.StandBlocked(true, true, false), "agachado a proposito no es «trabado»");
            Assert.IsFalse(CrouchRules.StaysLow(false, false, false), "de pie y sin pedir nada, queda de pie");
        }
    }
}

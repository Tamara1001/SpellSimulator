using System.Collections.Generic;
using NUnit.Framework;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    public class ControlHintMathTests
    {
        private static readonly HashSet<PlayerAction> learnedSet = new HashSet<PlayerAction>();
        private static bool Learned(PlayerAction a) => learnedSet.Contains(a);

        [SetUp]
        public void Clear() => learnedSet.Clear();

        [Test]
        public void DosUsosApaganElRenglon()
        {
            Assert.IsFalse(ControlHintMath.IsLearned(0));
            Assert.IsFalse(ControlHintMath.IsLearned(1));
            Assert.IsTrue(ControlHintMath.IsLearned(2));
        }

        [Test]
        public void GuardarYLeerContadores()
        {
            var counts = new Dictionary<string, int>
            {
                [ControlHintMath.Key(HintDevice.Controllers, PlayerAction.Undo)] = 2,
                [ControlHintMath.Key(HintDevice.Pc, PlayerAction.Draw)] = 1,
                ["vacío"] = 0,
            };
            string text = ControlHintMath.Serialize(counts);
            Assert.AreEqual("0.Draw=1;1.Undo=2", text);
            var back = new Dictionary<string, int> { ["viejo"] = 5 };
            ControlHintMath.Parse(text + ";roto;x=abc", back);
            Assert.AreEqual(2, back.Count);
            Assert.AreEqual(2, back["1.Undo"]);
            Assert.AreEqual(1, back["0.Draw"]);
        }

        [Test]
        public void CadaManoConSusBotones()
        {
            var rows = new List<SheetRow>();
            var ctx = new SheetContext { MainRight = true, HasTool = true, DrewOnce = true, CanSwitchOrThrow = true };
            ControlHintMath.BuildRows(true, ctx, Learned, rows);
            // Con herramienta en la mano principal no hay «Agarrar» (tooltips18): su gatillo la sostiene o dibuja.
            CollectionAssert.AreEqual(new[] { PlayerAction.Draw, PlayerAction.NextSlot, PlayerAction.Jump }, Actions(rows));
            ControlHintMath.BuildRows(false, ctx, Learned, rows);
            CollectionAssert.AreEqual(new[] { PlayerAction.Undo, PlayerAction.Grimoire }, Actions(rows));
        }

        [Test]
        public void SoloLoQueSirveAhora()
        {
            var rows = new List<SheetRow>();
            // Sin herramienta y sin haber dibujado: ni dibujar ni deshacer; sin nada que cambiar, sin B.
            var ctx = new SheetContext { MainRight = true };
            ControlHintMath.BuildRows(true, ctx, Learned, rows);
            CollectionAssert.AreEqual(new[] { PlayerAction.Grab, PlayerAction.Jump }, Actions(rows));
            ControlHintMath.BuildRows(false, ctx, Learned, rows);
            CollectionAssert.AreEqual(new[] { PlayerAction.Grimoire }, Actions(rows));
            // Pluma sin tinta: recargar (A) va primero, en la mano derecha aunque la principal sea la zurda.
            ctx = new SheetContext { MainRight = false, HasTool = true, InkEmpty = true };
            ControlHintMath.BuildRows(true, ctx, Learned, rows);
            Assert.AreEqual(PlayerAction.Reload, rows[0].Action);
            ControlHintMath.BuildRows(false, ctx, Learned, rows);
            Assert.AreEqual(PlayerAction.Draw, rows[0].Action);
        }

        [Test]
        public void LoAprendidoNoAparece()
        {
            var rows = new List<SheetRow>();
            learnedSet.Add(PlayerAction.Grab);
            learnedSet.Add(PlayerAction.Grimoire);
            learnedSet.Add(PlayerAction.Jump);
            var ctx = new SheetContext { MainRight = true };
            ControlHintMath.BuildRows(true, ctx, Learned, rows);
            Assert.AreEqual(0, rows.Count);
            ControlHintMath.BuildRows(false, ctx, Learned, rows);
            Assert.AreEqual(0, rows.Count);
        }

        [Test]
        public void PistasDePcQueSeApagan()
        {
            const string pen = "Clic: dibujar | Clic der.: deshacer | R: tinta | Q: arrojar";
            Assert.AreSame(pen, ControlHintMath.FilterPcHints(pen, Learned), "sin nada aprendido devuelve la misma cadena");
            learnedSet.Add(PlayerAction.Draw);
            Assert.AreEqual("Clic der.: deshacer | R: tinta | Q: arrojar", ControlHintMath.FilterPcHints(pen, Learned));
            learnedSet.Add(PlayerAction.Undo);
            learnedSet.Add(PlayerAction.Width);
            Assert.AreEqual("R: tinta | Q: arrojar", ControlHintMath.FilterPcHints(pen, Learned));
            Assert.AreEqual("Q: arrojar", ControlHintMath.FilterPcHints("Clic: borrar | Clic der.: deshacer | Rueda: tamaño | Q: arrojar", Learned));
            // Primeras veces (tooltips-primeras18): R, Q y V también se apagan; Tab se queda.
            Assert.AreEqual(PlayerAction.Reload, ControlHintMath.PcFadingAction("R"));
            Assert.AreEqual(PlayerAction.Throw, ControlHintMath.PcFadingAction("Q"));
            Assert.AreEqual(PlayerAction.InkCycle, ControlHintMath.PcFadingAction("V"));
            Assert.IsNull(ControlHintMath.PcFadingAction("Tab"));
            learnedSet.Add(PlayerAction.Throw);
            Assert.AreEqual("R: tinta", ControlHintMath.FilterPcHints(pen, Learned));
        }

        [Test]
        public void ModoManosConLosGestosEnLaManoDeSuReloj()
        {
            // ui25-textos (B7): reloj derecho = Recargar y Deshacer; reloj izquierdo = herramientas; palmas = grimorio.
            var rows = new List<SheetRow>();
            var ctx = new SheetContext { MainRight = true, HasTool = true, DrewOnce = true, CanSwitchOrThrow = true, InkEmpty = true };
            ControlHintMath.BuildHandRows(true, ctx, Learned, rows);
            CollectionAssert.AreEqual(new[] { PlayerAction.Reload, PlayerAction.Undo }, Actions(rows));
            ControlHintMath.BuildHandRows(false, ctx, Learned, rows);
            CollectionAssert.AreEqual(new[] { PlayerAction.NextSlot, PlayerAction.Grimoire }, Actions(rows));
            StringAssert.Contains("hand_palm", rows[1].Text);
        }

        private static PlayerAction[] Actions(List<SheetRow> rows)
        {
            var a = new PlayerAction[rows.Count];
            for (int i = 0; i < rows.Count; i++) a[i] = rows[i].Action;
            return a;
        }
    }
}

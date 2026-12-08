using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using SpellSimulator.Player;
using SpellSimulator.UI;

// Tanda hud-ui2: chequeo en Play (PC, modo Libre, sin menú), después del smoke. Instantáneo. No cambia la escena.
// 1) VrWorldHud + ControlHintTracker se crearon solos. 2) El contador apaga con 2 usos y separa PC de mandos.
// 3) Nombres de TODOS los slots de la barra (bug B: tienen que estar en español, no «Quill_Pen»).
// 4) Pistas del panel de contexto antes y después de «aprender» Clic (tiene que desaparecer «Clic»; si no hay herramienta equipada, vacío).
// Al final deja las ayudas en cero (ResetAll). Log: "[HudChuleta] ...".
internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        if (!Application.isPlaying) { result.LogError("Correr en Play."); return; }
        var log = new StringBuilder("[HudChuleta]");
        bool ok = true;

        var hudGo = GameObject.Find("VrWorldHud");
        bool tracker = hudGo != null && hudGo.GetComponent<ControlHintTracker>() != null;
        log.Append(" vrWorldHud=").Append(hudGo != null).Append(" tracker=").Append(tracker);
        ok &= tracker;

        ControlHintProgress.ResetAll();
        ControlHintProgress.Record(PlayerAction.Undo, HintDevice.Pc);
        bool oneUse = !ControlHintProgress.IsLearned(PlayerAction.Undo, HintDevice.Pc);
        ControlHintProgress.Record(PlayerAction.Undo, HintDevice.Pc);
        bool learned = ControlHintProgress.IsLearned(PlayerAction.Undo, HintDevice.Pc);
        bool other = !ControlHintProgress.IsLearned(PlayerAction.Undo, HintDevice.Controllers);
        log.Append(" contador=").Append(oneUse && learned && other ? "OK" : "FALLA");
        ok &= oneUse && learned && other;

        var hud = Object.FindFirstObjectByType<HudController>();
        VisualElement root = hud != null ? hud.GetComponent<UIDocument>().rootVisualElement : null;
        if (root != null)
        {
            log.Append(" etiquetasDeLaBarra=[");
            root.Q("main-slots")?.Query<Label>().ForEach(l => log.Append(l.text).Append('|'));
            log.Append(']');
            log.Append(" pistasAntes=[").Append(Hints(root)).Append(']');
            ControlHintProgress.Record(PlayerAction.Draw, HintDevice.Pc);
            ControlHintProgress.Record(PlayerAction.Draw, HintDevice.Pc);
            hud.SendMessage("Update"); // rearma el panel (Changed marcó el inventario)
            string after = Hints(root);
            log.Append(" pistasDespues=[").Append(after).Append(']');
            ok &= !after.Contains("Clic|") && !after.StartsWith("Clic");
        }
        else log.Append(" hud=NO");

        log.Append(" glifos=").Append(VrWorldHudMath.ToGlyphs("E: Agarrar", true));
        ControlHintProgress.ResetAll();
        log.Append(ok ? " listo" : " FALLA");
        if (ok) result.Log(log.ToString()); else result.LogError(log.ToString());
    }

    private static string Hints(VisualElement root)
    {
        var sb = new StringBuilder();
        root.Q("ctx-main-hints")?.Query<Label>().ForEach(l => { if (l.parent.style.display.value != DisplayStyle.None) sb.Append(l.text).Append('|'); });
        return sb.ToString();
    }
}

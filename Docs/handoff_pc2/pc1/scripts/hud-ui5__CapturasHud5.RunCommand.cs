using UnityEditor;
using UnityEngine;
using SpellSimulator.Interfaces;
using SpellSimulator.Player;
using SpellSimulator.UI;

// Tanda hud-ui5: captura de los carteles 3D de VR, para la PC1 (~1,5 s, termina solo). Correr EN PLAY de PC (modo Libre).
// Se corre DOS veces: antes de aplicar la tanda y después (el nombre lo elige solo: después = existe VrPanelStyle).
// Pone delante de la cámara, a 45 cm, los tres carteles de VR que en PC no salen solos:
//   izquierda  pista junto a lo apuntado (VrWorldLabel): «[agarre] Agarrar»
//   derecha    cartel de la mano (VrWorldLabel): «Pluma / Tinta 73 % / [gatillo] Dibujar»
//   centro     cartelito de «no se puede» (VrActionToast): «[X tachada] Sin herramienta»
// Deja Docs/Capturas/hud/hud5_{antes|despues}_carteles_vr.png y después borra los carteles. No guarda nada (es Play).
internal class CommandScript : IRunCommand
{
    const string Dir = "Docs/Capturas/hud/";

    public void Execute(ExecutionResult result)
    {
        if (!Application.isPlaying) { result.LogError("Correr en Play."); return; }
        if (MainMenu.IsActive && MainMenu.Instance != null) MainMenu.Instance.EnterSandbox();
        var cam = Camera.main;
        if (cam == null) { result.LogError("Falta la cámara."); return; }
        bool after = System.Type.GetType("SpellSimulator.Player.VrPanelStyle, SpellSimulator.Runtime") != null;
        string phase = after ? "despues" : "antes";
        System.IO.Directory.CreateDirectory(Dir);

        Transform c = cam.transform;
        Vector3 eye = c.position;
        Vector3 at = eye + c.forward * 0.45f;
        var hint = new VrWorldLabel("Hud5Hint", 0.16f, TMPro.TextAlignmentOptions.Center, new Vector2(0.5f, 0f));
        hint.SetText(VrWorldHudMath.ToGlyphs("E: Agarrar", true));
        hint.SetVisible(true);
        hint.SetAlpha(1f);
        hint.Place(at - c.right * 0.14f + c.up * 0.03f, eye, c.forward, 1f);
        var card = new VrWorldLabel("Hud5Card", 0.14f, TMPro.TextAlignmentOptions.TopLeft, new Vector2(0f, 1f));
        card.SetText("<b>Pluma</b>\n" + VrWorldHudMath.InkLine("Tinta", 73, false) + "\n" + VrWorldHudMath.ToGlyphs("Clic: Dibujar", true));
        card.SetVisible(true);
        card.SetAlpha(1f);
        card.Place(at + c.right * 0.08f + c.up * 0.06f, eye, c.forward, 1f);
        VrActionToast.Present(ActionFeedbackMath.Format(PlayerAction.Undo, false, "Sin herramienta", true), HandType.Right, false);
        GameObject toast = GameObject.Find("VrActionToast");
        Vector3 toastAt = at - c.up * 0.07f;
        // En PC no hay mano: el cartelito no se mueve solo, se lo pone delante de la cámara.
        if (toast != null) toast.transform.SetPositionAndRotation(toastAt, Quaternion.LookRotation(toastAt - eye, Vector3.up));

        double t0 = EditorApplication.timeSinceStartup;
        int step = 0;
        EditorApplication.CallbackFunction tick = null;
        tick = () =>
        {
            if (!Application.isPlaying) { EditorApplication.update -= tick; return; }
            double t = EditorApplication.timeSinceStartup - t0;
            if (step == 0 && t > 0.4)
            {
                ScreenCapture.CaptureScreenshot(Dir + "hud5_" + phase + "_carteles_vr.png");
                step = 1;
            }
            else if (step == 1 && t > 1.2)
            {
                hint.Destroy();
                card.Destroy();
                Debug.Log("[CapturasHud5] fase=" + phase + " cartelito=" + (toast != null));
                EditorApplication.update -= tick;
            }
        };
        EditorApplication.update += tick;
        result.Log("Captura de los carteles de VR (" + phase + ") en marcha (~1,5 s); sale en la consola como [CapturasHud5].");
    }
}

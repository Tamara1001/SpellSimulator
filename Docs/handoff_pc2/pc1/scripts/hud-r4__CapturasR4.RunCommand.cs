using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using SpellSimulator.Player;
using SpellSimulator.UI;
using SpellSimulator.World;

// Tanda hud-r4: capturas del HUD de PC (~3 s, termina solo). Correr EN PLAY (PC, modo Libre), después del smoke. Se corre DOS veces:
// antes de aplicar la tanda y después; el nombre lo elige solo (después = el HUD tiene la clase «hud--pc»).
//   r4_{antes|despues}_vacio.png    sin nada en la mano y sin cartuchos: antes se ve el frasco vacío con «x0», después nada.
//   r4_{antes|despues}_pluma.png    con la pluma en la mano y una caja delante: panel de contexto (nombre, tinta, pistas) y las
//                                   pistas de la mira (antes sin fondo, después en pergamino).
// No guarda nada (es Play). Log: "[CapturasR4] fase=… pluma=… hover=…".
internal class CommandScript : IRunCommand
{
    const string Dir = "Docs/Capturas/hud/";

    public void Execute(ExecutionResult result)
    {
        if (!Application.isPlaying) { result.LogError("Correr en Play."); return; }
        if (PlatformDetector.IsVR) { result.LogError("R4 es del HUD de PC."); return; }
        if (MainMenu.IsActive && MainMenu.Instance != null) MainMenu.Instance.EnterSandbox();
        var interactor = Object.FindFirstObjectByType<PlayerInteractor>();
        var hud = Object.FindFirstObjectByType<HudController>();
        var cam = Camera.main;
        if (interactor == null || hud == null || cam == null) { result.LogError("Falta el jugador, el HUD o la cámara."); return; }
        var doc = hud.GetComponent<UIDocument>();
        var hudRoot = doc != null && doc.rootVisualElement != null ? doc.rootVisualElement.Q("hud") : null;
        string phase = hudRoot != null && hudRoot.ClassListContains("hud--pc") ? "despues" : "antes";
        System.IO.Directory.CreateDirectory(Dir);

        PhysicalTool pen = null;
        foreach (var t in Object.FindObjectsByType<PhysicalTool>(FindObjectsSortMode.None))
            if (t.Kind == PhysicalTool.ToolKind.Pen) { pen = t; break; }
        Movable source = null;
        foreach (var m in Object.FindObjectsByType<Movable>(FindObjectsSortMode.None))
            if (m.name.Contains("Crate")) { source = m; break; }

        var report = new StringBuilder("[CapturasR4] fase=").Append(phase);
        GameObject probe = null;
        double t0 = EditorApplication.timeSinceStartup;
        int step = 0;
        EditorApplication.CallbackFunction tick = null;
        tick = () =>
        {
            if (!Application.isPlaying) { EditorApplication.update -= tick; return; }
            double t = EditorApplication.timeSinceStartup - t0;
            if (step == 0 && t > 0.6)
            {
                ScreenCapture.CaptureScreenshot(Dir + "r4_" + phase + "_vacio.png");
                if (pen != null) interactor.GrabItem(pen.gameObject);
                report.Append(" pluma=").Append(pen != null ? pen.name : "NO HAY");
                step = 1;
            }
            else if (step == 1 && t > 1.2)
            {
                if (source != null)
                {
                    Vector3 at = cam.transform.position + cam.transform.forward * 1.2f;
                    probe = Object.Instantiate(source.gameObject, at, Quaternion.LookRotation(Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up), Vector3.up));
                    probe.name = "CapturasR4Probe";
                    var body = probe.GetComponent<Rigidbody>();
                    if (body != null) body.isKinematic = true;
                    Physics.SyncTransforms();
                }
                step = 2;
            }
            else if (step == 2 && t > 2.0)
            {
                report.Append(" hover=").Append(interactor.HoverInteractable || interactor.HoveredObject != null);
                ScreenCapture.CaptureScreenshot(Dir + "r4_" + phase + "_pluma.png");
                step = 3;
            }
            else if (step == 3 && t > 2.6)
            {
                if (probe != null) Object.Destroy(probe);
                Debug.Log(report.ToString());
                EditorApplication.update -= tick;
            }
        };
        EditorApplication.update += tick;
        result.Log("Capturas de R4 (" + phase + ") en marcha (~3 s); el resultado sale en la consola como [CapturasR4].");
    }
}

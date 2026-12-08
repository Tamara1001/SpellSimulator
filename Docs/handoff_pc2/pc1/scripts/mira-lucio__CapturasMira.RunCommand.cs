using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using SpellSimulator.Player;
using SpellSimulator.UI;
using SpellSimulator.World;

// Tanda mira-lucio: capturas de la mira en PC (~2,5 s, termina solo). Correr EN PLAY (PC, modo Libre), después del smoke.
// Se corre DOS veces: antes de aplicar la tanda (mira del Canvas viejo) y después (mira de Lucio en el HUD); el nombre lo elige solo
// según haya o no un elemento «crosshair» en el HUD. Deja Docs/Capturas/hud/mira_{antes|despues}_{idle,caja}.png:
//   idle  la vista tal cual (si justo se apunta a algo agarrable, lo anota en el log)
//   caja  una copia de una caja del mapa (Movable, quieta) a 1,2 m delante de la cámara; al final se borra.
// Log: "[CapturasMira] fase=… hoverIdle=… hoverCaja=… estadoIdle=… estadoCaja=…" (estado: 1 idle, 2 selected; solo «despues»).
internal class CommandScript : IRunCommand
{
    const string Dir = "Docs/Capturas/hud/";

    public void Execute(ExecutionResult result)
    {
        if (!Application.isPlaying) { result.LogError("Correr en Play."); return; }
        if (PlatformDetector.IsVR) { result.LogError("La mira es solo de PC."); return; }
        if (MainMenu.IsActive && MainMenu.Instance != null) MainMenu.Instance.EnterSandbox();
        var interactor = Object.FindFirstObjectByType<PlayerInteractor>();
        var hud = Object.FindFirstObjectByType<HudController>();
        var cam = Camera.main;
        if (interactor == null || hud == null || cam == null) { result.LogError("Falta el jugador, el HUD o la cámara."); return; }
        var doc = hud.GetComponent<UIDocument>();
        bool after = doc != null && doc.rootVisualElement != null && doc.rootVisualElement.Q("crosshair") != null;
        string phase = after ? "despues" : "antes";
        System.IO.Directory.CreateDirectory(Dir);

        Movable source = null;
        foreach (var m in Object.FindObjectsByType<Movable>(FindObjectsSortMode.None))
            if (m.name.Contains("Crate")) { source = m; break; }
        if (source == null) source = Object.FindFirstObjectByType<Movable>();

        var report = new StringBuilder("[CapturasMira] fase=").Append(phase);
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
                report.Append(" hoverIdle=").Append(Hover(interactor)).Append(State(doc));
                ScreenCapture.CaptureScreenshot(Dir + "mira_" + phase + "_idle.png");
                step = 1;
            }
            else if (step == 1 && t > 1.2)
            {
                // Una caja quieta delante de la cámara: el hover y la mira se actualizan solos en los próximos frames.
                Vector3 at = cam.transform.position + cam.transform.forward * 1.2f;
                if (source != null)
                {
                    probe = Object.Instantiate(source.gameObject, at, Quaternion.LookRotation(Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up), Vector3.up));
                    report.Append(" caja=").Append(source.name);
                }
                else
                {
                    probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    probe.transform.position = at;
                    probe.transform.localScale = Vector3.one * 0.4f;
                    probe.AddComponent<Movable>();
                    report.Append(" caja=(cubo, no hay Movable en el mapa)");
                }
                probe.name = "CapturasMiraProbe";
                var body = probe.GetComponent<Rigidbody>();
                if (body != null) { body.isKinematic = true; body.linearVelocity = Vector3.zero; }
                Physics.SyncTransforms();
                step = 2;
            }
            else if (step == 2 && t > 1.8)
            {
                report.Append(" hoverCaja=").Append(Hover(interactor)).Append(State(doc).Replace("estadoIdle", "estadoCaja"));
                ScreenCapture.CaptureScreenshot(Dir + "mira_" + phase + "_caja.png");
                step = 3;
            }
            else if (step == 3 && t > 2.4)
            {
                if (probe != null) Object.Destroy(probe);
                Debug.Log(report.ToString());
                EditorApplication.update -= tick;
            }
        };
        EditorApplication.update += tick;
        result.Log("Capturas de la mira (" + phase + ") en marcha (~2,5 s); el resultado sale en la consola como [CapturasMira].");
    }

    static bool Hover(PlayerInteractor i) => i.HoverInteractable || i.HoveredObject != null;

    // Estado de la mira leído de las clases (compila también antes de la tanda, sin las propiedades nuevas de HudController).
    static string State(UIDocument doc)
    {
        var c = doc != null && doc.rootVisualElement != null ? doc.rootVisualElement.Q("crosshair") : null;
        if (c == null) return "";
        int s = c.ClassListContains("crosshair--off") ? 0 : c.ClassListContains("crosshair--selected") ? 2 : 1;
        return " estadoIdle=" + s;
    }
}

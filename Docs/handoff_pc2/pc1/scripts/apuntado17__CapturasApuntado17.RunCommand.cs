using UnityEngine;
using SpellSimulator.EditorTools;

// Tanda apuntado17, capturas para la PC1. Correr en EDIT con Pradera abierta, sin Play: una vez ANTES de aplicar la tanda («antes») y
// otra DESPUÉS: antes de esa segunda corrida, cambiar Phase a "despues" (en Edit no corre el Awake de OutlineHighlight y la fase no se puede deducir). Marca con el contorno de apuntado una caja
// de la torre, un libro de la biblioteca y una palanca, y saca un primer plano de cada una:
// Docs/Capturas/hud/apuntado17_{antes|despues}_{caja,libro,palanca}.png. Antes: tiras sueltas con huecos en las esquinas. Después: un
// borde crema cerrado alrededor de todo el objeto. Sin reflexión de miembros privados y con rutas relativas.
internal class CommandScript : IRunCommand
{
    const string Dir = "Docs/Capturas/hud/";
    // "antes" sin la tanda; "despues" con la tanda aplicada.
    const string Phase = "antes";

    public void Execute(ExecutionResult result)
    {
        System.IO.Directory.CreateDirectory(Dir);
        var outline = SpellSimulator.Rendering.AimOutline.Create("AimOutlineCapturas17");
        if (outline == null) { result.LogError("[Apuntado17] no está el shader SpellSimulator/OutlineHighlight"); return; }
        string phase = Phase;

        GameObject crate = null, book = null, lever = null;
        foreach (var m in Object.FindObjectsByType<SpellSimulator.World.Movable>(FindObjectsSortMode.None))
            if (m.name.StartsWith("Crate_")) { crate = m.gameObject; break; }
        var lb = Object.FindFirstObjectByType<SpellSimulator.Learning.LibraryBook>();
        if (lb != null) book = lb.gameObject;
        var lv = Object.FindFirstObjectByType<SpellSimulator.World.NoDamageLever>();
        if (lv != null) lever = lv.gameObject;
        else
        {
            var skip = Object.FindFirstObjectByType<SpellSimulator.World.TutorialSkipLever>();
            if (skip != null) lever = skip.gameObject;
        }

        string log = "[Apuntado17] fase=" + phase;
        log += Shot(outline, crate, "caja", phase);
        log += Shot(outline, book, "libro", phase);
        log += Shot(outline, lever, "palanca", phase);
        outline.Show(null);
        Object.DestroyImmediate(outline.gameObject);
        result.Log(log);
    }

    static string Shot(SpellSimulator.Rendering.AimOutline outline, GameObject go, string label, string phase)
    {
        if (go == null) return " | sin " + label;
        outline.Show(go);
        Bounds b = new Bounds(go.transform.position, Vector3.zero);
        foreach (var r in go.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        float d = Mathf.Max(0.6f, b.size.magnitude * 1.6f);
        // De costado y un poco de arriba, para que se vean dos caras y una esquina.
        Vector3 from = b.center + new Vector3(0.6f, 0.45f, -0.65f).normalized * d;
        string path = Dir + "apuntado17_" + phase + "_" + label + ".png";
        HarnessCapture.Capture(path, from, b.center, 960, 720, 40f);
        outline.Show(null);
        return " | " + label + "=" + go.name + " -> " + path;
    }
}

using System;
using UnityEngine;

// arte-mapa6 (espejo de cuerpo entero), después del Build: un chequeo y 1 captura. En edición, sin guardar nada. Pegar como `Code` de Unity_RunCommand.
// Registra la medida de la luna (tiene que dar ~0,76 × 1,76 m), la altura de su borde de abajo sobre el piso (~0,15 m) y el lugar
// libre delante (rayos desde la luna hacia adelante a 0,3 / 1,0 / 1,6 m de alto: tiene que dar ≥ 2 m).
// Captura: Docs/Capturas/arte_mapa6/espejo_cuerpo_entero.png, desde 2 m delante a 1,65 m de alto (ojos).
internal class CommandScript : IRunCommand
{
    const string Dir = "Docs/Capturas/arte_mapa6/";

    public void Execute(ExecutionResult result)
    {
        System.IO.Directory.CreateDirectory(Dir);
        var mirror = GameObject.Find("WhaMirror");
        var pane = mirror != null ? mirror.transform.Find("Marco/Luna") : null;
        if (pane == null) { result.LogError("sin WhaMirror/Marco/Luna"); return; }
        var r = pane.GetComponent<Renderer>();
        Vector3 size = pane.GetComponent<MeshFilter>().sharedMesh.bounds.size;
        float floor = mirror.transform.position.y;
        result.Log($"(1) luna {size.x:F2} × {size.y:F2} m, borde de abajo a {r.bounds.min.y - floor:F2} m del piso, arriba a {r.bounds.max.y - floor:F2} m");

        Vector3 fwd = mirror.transform.forward;
        foreach (float h in new[] { 0.3f, 1.0f, 1.6f })
        {
            Vector3 from = new Vector3(pane.position.x, floor + h, pane.position.z) + fwd * 0.25f;   // fuera de la caja del propio espejo
            bool hit = Physics.Raycast(from, fwd, out RaycastHit info, 6f, ~0, QueryTriggerInteraction.Ignore);
            result.Log($"(2) libre delante a {h:F1} m: {(hit ? $"{info.distance + 0.25f:F2} m (choca con {info.collider.name})" : "más de 6 m")}");
        }

        var capture = Type.GetType("SpellSimulator.EditorTools.HarnessCapture, SpellSimulator.Editor").GetMethod("Capture");
        Vector3 eye = new Vector3(pane.position.x, floor + 1.65f, pane.position.z) + fwd * 2f;
        Vector3 at = new Vector3(pane.position.x, floor + 1.0f, pane.position.z);
        result.Log("captura: " + capture.Invoke(null, new object[] { $"{Dir}espejo_cuerpo_entero.png", eye, at, 1280, 720, 60f, -1 }));
    }
}

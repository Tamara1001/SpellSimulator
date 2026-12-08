using System;
using UnityEngine;

// arte-mapa4b, después del Build (un solo chequeo por arreglo y 2 capturas). En edición, sin guardar nada. Pegar como `Code` de Unity_RunCommand.
// Chequeos: (1) no existe TutorialDoorStone; (2) el marco del espejo no tiene nada por delante de la luna (sin los brillos modelados).
// Capturas en Docs/Capturas/arte_mapa4b/: el espejo de frente y el muro de 234° donde estaba la piedra.
internal class CommandScript : IRunCommand
{
    const string Dir = "Docs/Capturas/arte_mapa4b/";

    public void Execute(ExecutionResult result)
    {
        System.IO.Directory.CreateDirectory(Dir);
        var capture = Type.GetType("SpellSimulator.EditorTools.HarnessCapture, SpellSimulator.Editor").GetMethod("Capture");
        void Shot(string name, Vector3 from, Vector3 at, float fov) =>
            result.Log("captura: " + capture.Invoke(null, new object[] { $"{Dir}{name}.png", from, at, 1280, 720, fov, -1 }));

        result.Log($"(1) piedra de la puerta: {(GameObject.Find("TutorialDoorStone") == null ? "no está (OK)" : "SIGUE (mal)")}");

        var mirror = GameObject.Find("WhaMirror");
        if (mirror == null) { result.LogError("sin WhaMirror"); return; }
        var frame = mirror.transform.Find("Marco");
        var pane = frame != null ? frame.Find("Luna") : null;
        var mesh = frame != null ? frame.GetComponent<MeshFilter>().sharedMesh : null;
        if (mesh == null || pane == null) { result.LogError("sin Marco/Luna"); return; }
        // Vértices del marco por delante de la luna (dentro del óvalo, a más de 3 mm hacia afuera): tiene que dar 0.
        Vector3 c = pane.localPosition;
        Vector3 pr = pane.GetComponent<MeshFilter>().sharedMesh.bounds.extents;
        float front = pane.localRotation == Quaternion.identity ? 1f : -1f;
        int ahead = 0;
        foreach (var v in mesh.vertices)
        {
            float dx = (v.x - c.x) / Mathf.Max(0.01f, pr.x), dy = (v.y - c.y) / Mathf.Max(0.01f, pr.y);
            if (dx * dx + dy * dy < 0.8f && (v.z - c.z) * front > 0.003f) ahead++;
        }
        result.Log($"(2) espejo: {mesh.triangles.Length / 3} tris en el marco, vértices delante de la luna: {ahead} (tiene que dar 0)");

        Transform m = mirror.transform;
        Vector3 face = m.TransformPoint(new Vector3(0f, 1.2f, 0f));
        Shot("espejo_frente", m.TransformPoint(new Vector3(0.25f, 1.55f, 2.1f)), face, 55f);
        var tower = GameObject.Find("Tower");
        if (tower == null) return;
        Transform tr = tower.transform;
        Vector3 L(float r, float deg, float y) => tr.TransformPoint(new Vector3(r * Mathf.Cos(deg * Mathf.Deg2Rad), y, r * Mathf.Sin(deg * Mathf.Deg2Rad)));
        Shot("muro_234_sin_piedra", L(1.5f, 60f, 1.6f), L(5.5f, 234f, 0.6f), 65f);
    }
}

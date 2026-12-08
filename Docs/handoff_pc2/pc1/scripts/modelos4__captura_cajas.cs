// Unity_RunCommand, en modo edición (sin Play): fotos de las cajas y baúles de la torre (biblioteca de la planta baja y piso 2).
// Correrlo con «cual = "antes"» antes del Build y con «cual = "despues"» después. Imprime cuáles de las 7 existen.
using UnityEngine;
using UnityEditor;
using SpellSimulator.EditorTools.Map;
internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        string cual = "antes";   // "antes" o "despues"
        string[] names = { "Chest_Library_A", "Crate_Library_A", "Crate_Library_B", "Chest_Tower2_A", "Chest_Tower2_B", "Crate_Tower2_A", "Crate_Tower2_B" };
        int found = 0;
        foreach (var n in names)
        {
            var go = GameObject.Find(n);
            if (go == null) { result.Log("{0}: no está", n); continue; }
            found++;
            var mf = go.GetComponent<MeshFilter>();
            result.Log("{0}: malla {1}, escala {2}, rb {3}, collider {4}", n, mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "-",
                go.transform.localScale.ToString("F2"), go.GetComponent<Rigidbody>() != null, go.GetComponent<BoxCollider>() != null);
        }
        result.Log("cajas de la torre: {0}/7", found);
        Vector3 o = MapBuilder.TowerOrigin();
        float y2 = TowerBuilder.FloorHeight * 2f;
        var shots = new (string name, Vector3 pos, Vector3 aim)[]
        {
            // biblioteca: las cajas van contra el muro entre 108° y 126°; cámara desde el centro de la planta
            ("biblioteca", o + TowerBuilder.Polar(0.8f, 290f, 1.6f), o + TowerBuilder.Polar(3.6f, 116f, 0.4f)),
            ("piso2", o + new Vector3(-1.4f, y2 + 1.7f, 1.6f), o + new Vector3(0.6f, y2 + 0.3f, -1.0f)),
        };
        var camGo = new GameObject("CapturaCajas");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false; cam.fieldOfView = 60f; cam.nearClipPlane = 0.05f;
        foreach (var s in shots)
        {
            cam.transform.position = s.pos;
            cam.transform.LookAt(s.aim);
            string path = $"Docs/Capturas/cajas_torre_{cual}_{s.name}.png";
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
            result.Log("guardada {0}", path);
        }
        Object.DestroyImmediate(camGo);
    }
}

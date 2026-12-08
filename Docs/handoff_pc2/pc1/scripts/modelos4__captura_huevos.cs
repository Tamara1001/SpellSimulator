// Unity_RunCommand, en modo edición (sin Play), DESPUÉS del Build: foto de los easter eggs sobre la mesa de la Cabaña del norte y
// estado de cada uno (Movable, Respawnable, collider). Antes del Build no existen.
using UnityEngine;
using UnityEditor;
internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        string[] names = { "EasterEgg_CocoPen", "EasterEgg_InkWand", "EasterEgg_SpellBook", "EasterEgg_Lamp" };
        GameObject anchor = null;
        foreach (var n in names)
        {
            var go = GameObject.Find(n);
            if (go == null) { result.Log("{0}: no está", n); continue; }
            if (anchor == null) anchor = go;
            var mf = go.GetComponent<MeshFilter>();
            result.Log("{0}: {1} tris, Movable {2}, Respawnable {3}, collider {4}, en {5}", n,
                mf != null && mf.sharedMesh != null ? mf.sharedMesh.triangles.Length / 3 : 0,
                go.GetComponent<SpellSimulator.World.Movable>() != null, go.GetComponent<SpellSimulator.World.Respawnable>() != null,
                go.GetComponent<BoxCollider>() != null, go.transform.position.ToString("F2"));
        }
        if (anchor == null) { result.LogError("no hay easter eggs (¿falta el Build?)"); return; }
        Transform cabin = anchor.transform.parent;
        Vector3 aim = cabin.TransformPoint(new Vector3(-1.2f, 0f, -1.35f)) + Vector3.up * 0.85f;
        var camGo = new GameObject("CapturaHuevos");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false; cam.fieldOfView = 50f; cam.nearClipPlane = 0.03f;
        cam.transform.position = cabin.TransformPoint(new Vector3(-1.2f, 0f, -0.45f)) + Vector3.up * 1.55f;
        cam.transform.LookAt(aim);
        const string path = "Docs/Capturas/easter_eggs_cabana_norte.png";
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(camGo);
        result.Log("guardada {0}", path);
    }
}

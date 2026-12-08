// Unity_RunCommand, en modo edición (sin Play): fotos de los atriles de zona, el gigante, el del lago, los dos caballetes de la torre
// (Easel_Door y Easel_Earth) y una mesa de dibujo.
// Correrlo con «cual = "antes"» antes del Build y con «cual = "despues"» después. Imprime la malla y los tris de cada uno.
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        string cual = "antes";   // "antes" o "despues"
        var picks = new List<GameObject>();
        void Add(GameObject g) { if (g != null && !picks.Contains(g)) picks.Add(g); }
        Add(GameObject.Find("Easel_Field"));
        Add(GameObject.Find("Easel_GiantCanvas_Field"));
        Add(GameObject.Find("Easel_WaterLab"));
        Add(GameObject.Find("Easel_Door"));    // caballete de la puerta de la torre (0,9 x 1,2)
        Add(GameObject.Find("Easel_Earth"));   // atril de la tierra de la torre (KI-198): el soporte es el hijo Easel_Earth_Support
        GameObject big = null, small = null, drafting = null;
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (mf.sharedMesh == null) continue;
            string m = mf.sharedMesh.name, n = mf.gameObject.name;
            if (drafting == null && m.StartsWith("Drafting_")) drafting = mf.gameObject;
            else if (m.StartsWith("Easel_") && n.EndsWith("_Big") && big == null) big = mf.gameObject;
            else if (m.StartsWith("Easel_") && small == null && n != "Easel_Field" && n != "Easel_WaterLab" && n != "Easel_GiantCanvas_Field"
                     && !n.EndsWith("_Big") && mf.GetComponentInParent<SpellSimulator.World.CanvasEasel>() != null) small = mf.gameObject;
        }
        Add(big); Add(small); Add(drafting);
        var camGo = new GameObject("CapturaAtriles");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false; cam.fieldOfView = 45f; cam.nearClipPlane = 0.05f;
        foreach (var g in picks)
        {
            var mf = g.GetComponent<MeshFilter>();
            if (mf == null) { var sup = g.transform.Find(g.name + "_Support"); if (sup != null) mf = sup.GetComponent<MeshFilter>(); }
            Bounds bb = new Bounds(g.transform.position + Vector3.up, Vector3.one * 2f);
            bool any = false;
            foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (!any) { bb = r.bounds; any = true; } else bb.Encapsulate(r.bounds); }
            float size = Mathf.Max(bb.size.x, bb.size.y);
            Transform t = g.transform;
            // El lienzo mira a +Z del atril: la cámara va adelante y un poco de costado, a la altura de los ojos.
            Vector3 front = g.name == "Easel_Earth" ? -t.forward : t.forward;   // en el de KI-198 quien dibuja está en -Z
            cam.transform.position = bb.center + front * (size * 1.3f + 0.8f) + t.right * (size * 0.45f) + Vector3.up * 0.3f;
            cam.transform.LookAt(bb.center);
            string path = $"Docs/Capturas/atriles_{cual}_{g.name}.png";
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex); rt.Release(); Object.DestroyImmediate(rt);
            bool icon = g.transform.Find("ReverseButton/Icon") != null;
            result.Log("{0}: malla {1}, {2} tris, ícono quad {3} → {4}", g.name, mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "-",
                mf != null && mf.sharedMesh != null ? mf.sharedMesh.triangles.Length / 3 : 0, icon, path);
        }
        Object.DestroyImmediate(camGo);
        result.Log("fotos: {0}", picks.Count);
    }
}

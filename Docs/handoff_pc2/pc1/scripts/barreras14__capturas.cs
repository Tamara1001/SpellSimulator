using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering.Universal;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.World;

// barreras14, en modo edicion (despues del Build del mapa, que arma las cortinas): prende un momento las rejas del tutorial y saca 6 capturas en
// Logs/barreras14/: tres lugares (terraza desde adentro, puerta, paso al centro de cristal) x dos modos:
//   pc_    camara con HDR y post-proceso (tonemapping), _GlowLdr = 0: como el PC.
//   quest_ camara sin post-proceso, _GlowLdr = 1 (lo que pone LdrGlow en el visor y en WebGL en Media).
// Despues deja todo como estaba (rejas apagadas y _GlowLdr como venia). Sin reflexion, rutas relativas.
internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        if (EditorApplication.isPlaying) { result.LogError("salir de Play primero"); return; }
        var tutorial = Object.FindFirstObjectByType<TowerTutorial>(FindObjectsInactive.Include);
        if (tutorial == null) { result.LogError("no hay TowerTutorial"); return; }
        Transform root = tutorial.transform;
        Transform active = root.Find("TutorialActive");
        Transform gate = active != null ? active.Find("TerraceGate") : null;
        Transform bars = active != null ? active.Find("TerraceCenterGate/Bars") : null;
        if (active == null) { result.LogError("no hay TutorialActive"); return; }
        int curtains = 0;
        foreach (var t in active.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith(MapBarrierCurtains.CurtainName)) curtains++;

        bool wasActive = active.gameObject.activeSelf, wasGate = gate != null && gate.gameObject.activeSelf, wasBars = bars != null && bars.gameObject.activeSelf;
        float glowBefore = Shader.GetGlobalFloat("_GlowLdr");
        const string dir = "Logs/barreras14/";
        System.IO.Directory.CreateDirectory(dir);
        float ty = TowerBuilder.TerraceY, front = -(TowerBuilder.BaseRadius + 0.1f);
        var shots = new (string name, Vector3 from, Vector3 to)[]
        {
            ("terraza", TowerBuilder.Polar(5.2f, 20f, ty + 1.6f), TowerBuilder.Polar(7.95f, 335f, ty + 2.0f)),
            ("puerta", new Vector3(1.6f, 1.7f, front - 4.7f), new Vector3(0f, 1.6f, front)),
            ("centro", TowerBuilder.Polar(6.3f, 290f, ty + 1.6f), TowerBuilder.Polar(4.05f, 270f, ty + 1.0f)),
        };
        try
        {
            active.gameObject.SetActive(true);
            if (gate != null) gate.gameObject.SetActive(true);
            if (bars != null) bars.gameObject.SetActive(true);
            foreach (var s in shots)
                foreach (bool pc in new[] { true, false })
                {
                    Shader.SetGlobalFloat("_GlowLdr", pc ? 0f : 1f);
                    Shot($"{dir}{(pc ? "pc_" : "quest_")}{s.name}.png", root.TransformPoint(s.from), root.TransformPoint(s.to), pc);
                }
        }
        finally
        {
            if (bars != null) bars.gameObject.SetActive(wasBars);
            if (gate != null) gate.gameObject.SetActive(wasGate);
            active.gameObject.SetActive(wasActive);
            Shader.SetGlobalFloat("_GlowLdr", glowBefore);
        }
        result.Log($"6 capturas en {dir} | cortinas en la escena: {curtains} (tienen que ser 4)");
        if (curtains != 4) result.LogError("faltan cortinas: ¿se corrio el Build del mapa con barreras14 instalada?");
    }

    static void Shot(string path, Vector3 from, Vector3 to, bool post)
    {
        var go = new GameObject("Barreras14Cam");
        var rt = new RenderTexture(1280, 960, 24);
        try
        {
            var cam = go.AddComponent<Camera>();
            go.transform.position = from;
            go.transform.LookAt(to);
            cam.fieldOfView = 70f;
            cam.allowHDR = post;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = post;
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
        finally
        {
            var cam = go.GetComponent<Camera>();
            if (cam != null) cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);
        }
    }
}

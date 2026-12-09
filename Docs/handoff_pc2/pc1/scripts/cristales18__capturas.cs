using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering.Universal;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.EditorTools;

// cristales18, en Play (PC), en un lugar abierto con piso (p. ej. la pradera frente a la torre). Se corre DOS veces: la 1ra pone un lienzo
// libre 2,5 m delante de la camara, dibuja el sello de cristal, lo lanza y saca la foto del instante (esfera de alcance); la 2da, ~2 s
// despues, saca la placa y lo cristalizado con la luz encendida en los dos modos:
//   pc_    camara con HDR y post-proceso (tonemapping);  quest_ sin post-proceso (LdrGlow pone _GlowLdr = 1, como el visor y WebGL Media).
// Capturas en Logs/cristales18/. Todo lo que mueve es de Play. Sin reflexion, rutas relativas.
internal class CommandScript : IRunCommand
{
    const string StepKey = "c18_step", CX = "c18_x", CY = "c18_y", CZ = "c18_z", FX = "c18_fx", FY = "c18_fy", FZ = "c18_fz";

    public void Execute(ExecutionResult result)
    {
        if (!EditorApplication.isPlaying) { result.LogError("correr en Play"); return; }
        const string dir = "Logs/cristales18/";
        System.IO.Directory.CreateDirectory(dir);
        int step = SessionState.GetInt(StepKey, 0);
        if (step == 0)
        {
            var cam = Camera.main;
            if (cam == null) { result.LogError("sin Camera.main"); return; }
            Vector3 fwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            DrawingCanvas canvas = null;
            foreach (var c in Object.FindObjectsByType<DrawingCanvas>(FindObjectsSortMode.None))
                if (c != null && !SpellSimulator.Player.PlayerHeld.IsAttachedToAnyPlayer(c.transform)) { canvas = c; break; }
            if (canvas == null) { result.LogError("no hay lienzo libre"); return; }
            if (canvas.TryGetComponent(out Rigidbody crb)) crb.isKinematic = true;
            Vector3 at = cam.transform.position + fwd * 2.5f + Vector3.down * 0.4f;
            canvas.transform.SetPositionAndRotation(at, Quaternion.LookRotation(fwd, Vector3.up));
            HarnessSeals.Draw(canvas, "crystal");
            var spell = Object.FindFirstObjectByType<SpellCaster>().Cast(canvas);
            Vector3 eye = cam.transform.position - fwd * 1.5f + Vector3.up * 0.6f;
            SessionState.SetFloat(CX, eye.x); SessionState.SetFloat(CY, eye.y); SessionState.SetFloat(CZ, eye.z);
            SessionState.SetFloat(FX, at.x); SessionState.SetFloat(FY, at.y); SessionState.SetFloat(FZ, at.z);
            Shot(dir + "pc_1_lanzamiento.png", eye, at + Vector3.down * 0.6f, true);
            SessionState.SetInt(StepKey, 1);
            result.Log($"lanzado: {spell.sigilId} ({spell.element}) en {at}. Correr de nuevo en ~2 s.");
            return;
        }
        Vector3 e = new Vector3(SessionState.GetFloat(CX, 0f), SessionState.GetFloat(CY, 0f), SessionState.GetFloat(CZ, 0f));
        Vector3 f = new Vector3(SessionState.GetFloat(FX, 0f), SessionState.GetFloat(FY, 0f), SessionState.GetFloat(FZ, 0f));
        Shot(dir + "pc_2_placa.png", e, f + Vector3.down * 0.8f, true);
        Shot(dir + "quest_2_placa.png", e, f + Vector3.down * 0.8f, false);
        var lamp = GameObject.Find("CristalLuz");
        var light = lamp != null ? lamp.GetComponent<Light>() : null;
        int plates = 0;
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (t.name == "CristalPlaca") plates++;
        int lights = 0;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.name == "CristalLuz") lights++;
        result.Log($"placas {plates} | luces de cristal {lights} (tiene que ser 1) | luz {(light != null && light.enabled ? $"intensidad {light.intensity:0.00}, rango {light.range:0.0}" : "apagada")} | cristalizados {SpellSimulator.World.Crystallized.ActiveCount}");
        SessionState.EraseInt(StepKey);
    }

    static void Shot(string path, Vector3 from, Vector3 to, bool post)
    {
        var go = new GameObject("Cristales18Cam");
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

using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering.Universal;
using SpellSimulator.Output;
using SpellSimulator.World;

// cristales18b, en Play (PC): tira 3 rafagas de esquirlas de cristal 1,2 m delante de la camara (con el aspecto real, Data/Elements/Crystal)
// y saca la foto en los dos modos: pc_ (HDR y post-proceso) y quest_ (sin post-proceso; LdrGlow pone _GlowLdr = 1). Las particulas se emiten
// en el momento, asi la foto las agarra recien salidas. Capturas en Logs/cristales18b/. Sin reflexion, rutas relativas.
internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        if (!EditorApplication.isPlaying) { result.LogError("correr en Play"); return; }
        var look = AssetDatabase.LoadAssetAtPath<ElementLook>("Assets/_Project/Data/Elements/Crystal.asset");
        var cam = Camera.main;
        if (look == null || cam == null) { result.LogError("falta el aspecto Crystal o Camera.main"); return; }
        const string dir = "Logs/cristales18b/";
        System.IO.Directory.CreateDirectory(dir);
        Vector3 at = cam.transform.position + cam.transform.forward * 1.2f;
        for (int i = 0; i < 3; i++) CrystalShards.Burst(at + Random.insideUnitSphere * 0.15f, look);
        Vector3 eye = cam.transform.position;
        Shot(dir + "pc_esquirlas.png", eye, at, true);
        Shot(dir + "quest_esquirlas.png", eye, at, false);
        var shards = GameObject.Find("CristalEsquirlas");
        var glints = GameObject.Find("CristalDestellos");
        int ns = shards != null ? shards.GetComponent<ParticleSystem>().particleCount : -1;
        int ng = glints != null ? glints.GetComponent<ParticleSystem>().particleCount : -1;
        result.Log($"esquirlas vivas {ns} | destellos vivos {ng} (-1 = no hay sistema; los destellos salen del material de una capa del aspecto)");
    }

    static void Shot(string path, Vector3 from, Vector3 to, bool post)
    {
        var go = new GameObject("Cristales18bCam");
        var rt = new RenderTexture(1280, 960, 24);
        try
        {
            var cam = go.AddComponent<Camera>();
            go.transform.position = from;
            go.transform.LookAt(to);
            cam.fieldOfView = 50f;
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

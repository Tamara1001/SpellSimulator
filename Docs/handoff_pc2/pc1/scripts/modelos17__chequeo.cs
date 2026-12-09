// Unity_RunCommand en la PC1, en Play (Pradera), DESPUÉS de regenerar el mapa. Sin reflection; rutas relativas.
// Chequea modelos17: sombrerito (ancho), Brushbuddy sin chocar con el jugador, y saca 2 capturas del atril de tierra del piso 1
// (Docs/Capturas/modelos17_atril_tierra_frente.png y _costado.png). Línea: «[modelos17] OK …» o «[modelos17] FALLA …».
using UnityEngine;
using SpellSimulator.World.Companion;
internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        var player = SpellSimulator.Core.PlayerRegistry.Local;
        if (player == null || player.Root == null) { result.LogError("no hay jugador local (¿Play en Pradera?)"); return; }
        Brushbuddy buddy = BrushbuddySpawner.Current;
        string hat = "sin Brushbuddy", touch = "sin Brushbuddy";
        bool hatOk = false, touchOk = false;
        if (buddy != null)
        {
            var h = buddy.GetComponent<BrushbuddyHat>();
            Renderer r = h != null && h.Hat != null ? h.Hat.GetComponent<Renderer>() : null;
            if (r != null)
            {
                Vector3 s = r.bounds.size;
                float w = Mathf.Max(s.x, s.z);
                hatOk = w > 0.08f && w < 0.17f;
                hat = $"ancho {w:F3} m (0,08–0,17)";
            }
            else hat = "sin sombrero";
            Collider own = buddy.GetComponent<Collider>();
            int cols = 0, ignored = 0;
            foreach (var c in player.Root.GetComponentsInChildren<Collider>(true))
            {
                if (c.isTrigger) continue;
                cols++;
                if (own != null && Physics.GetIgnoreCollision(own, c)) ignored++;
            }
            touchOk = buddy.gameObject.layer == 2 && cols > 0 && ignored == cols;
            touch = $"capa {LayerMask.LayerToName(buddy.gameObject.layer)}, colliders del jugador ignorados {ignored}/{cols}";
        }
        Debug.Log($"[modelos17] {(hatOk && touchOk ? "OK" : "FALLA")}: sombrero {hat}; Brushbuddy {touch}. Mirar las capturas del atril.");

        var easel = GameObject.Find("Easel_Earth_Canvas");
        if (easel == null) { result.LogWarning("no encuentro Easel_Earth_Canvas: sin capturas del atril"); return; }
        Transform p = easel.transform;
        var camGo = GameObject.Find("CapturaModelos17");
        if (camGo == null) camGo = new GameObject("CapturaModelos17");
        var cam = camGo.GetComponent<Camera>();
        if (cam == null) cam = camGo.AddComponent<Camera>();
        cam.enabled = false; cam.fieldOfView = 45f; cam.nearClipPlane = 0.05f;
        // La cara con tinta del papel mira a −forward del lienzo (StationEasel): de frente desde ahí, y de costado a 50°.
        Vector3 front = -p.forward; front.y = 0f; front.Normalize();
        Shot(cam, p.position + front * 1.6f + Vector3.up * 0.1f, p.position - Vector3.up * 0.2f, "Docs/Capturas/modelos17_atril_tierra_frente.png");
        Vector3 side = Quaternion.Euler(0f, 55f, 0f) * front;
        Shot(cam, p.position + side * 1.5f + Vector3.up * 0.2f, p.position - Vector3.up * 0.2f, "Docs/Capturas/modelos17_atril_tierra_costado.png");
        result.Log("capturas: Docs/Capturas/modelos17_atril_tierra_*.png");
    }

    private static void Shot(Camera cam, Vector3 from, Vector3 at, string path)
    {
        cam.transform.position = from;
        cam.transform.LookAt(at);
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        cam.targetTexture = null;
        System.IO.Directory.CreateDirectory("Docs/Capturas");
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        rt.Release();
    }
}

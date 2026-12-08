// Unity_RunCommand en la PC1, en Play (Pradera, Brushbuddy encendido). Sin reflection; rutas relativas.
// Chequea el sombrerito del Brushbuddy (tanda brushbuddy-sombrero) y saca Docs/Capturas/brushbuddy_sombrero.png.
// Línea en la consola: «[brushbuddy-sombrero] OK …» o «… FALLA …».
using UnityEngine;
using SpellSimulator.World.Companion;
internal class CommandScript : IRunCommand
{
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    public void Execute(ExecutionResult result)
    {
        Brushbuddy buddy = BrushbuddySpawner.Current;
        if (buddy == null) { result.LogError("no hay Brushbuddy (¿Play en Pradera?)"); return; }
        var player = SpellSimulator.Core.PlayerRegistry.Local;
        if (player == null || player.Root == null) { result.LogError("no hay jugador local"); return; }
        var hat = buddy.GetComponent<BrushbuddyHat>();
        Transform t = hat != null ? hat.Hat : null;
        if (t == null) { Debug.Log("[brushbuddy-sombrero] FALLA: el Brushbuddy no tiene sombrero (ver avisos «[Brushbuddy] Sin sombrero»)"); return; }

        // Frente al jugador a 1,4 m, mirándolo.
        Vector3 f = player.Head != null ? player.Head.forward : player.Root.forward; f.y = 0f; f.Normalize();
        var body = buddy.GetComponent<Rigidbody>();
        body.position = player.Root.position + f * 1.4f;
        body.linearVelocity = Vector3.zero;
        buddy.transform.SetPositionAndRotation(body.position, Quaternion.LookRotation(-f, Vector3.up));

        string Color(Renderer r)
        {
            if (r == null) return "?";
            Material[] mats = r.sharedMaterials;
            var block = new MaterialPropertyBlock();
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null && mats[i].name.EndsWith("_Hat"))
                {
                    r.GetPropertyBlock(block, i);
                    Color c = block.isEmpty ? mats[i].GetColor(BaseColor) : block.GetColor(BaseColor);
                    return ColorUtility.ToHtmlStringRGB(c);
                }
            return "sin _Hat";
        }
        // Sombrero del cuerpo del jugador (en PC; en VR el cuerpo local puede no estar).
        Renderer playerHat = null;
        var local = GameObject.Find("AvatarLocal");
        if (local != null)
            foreach (var r in local.GetComponentsInChildren<MeshRenderer>(true))
                if (SpellSimulator.Player.PlayerAvatar.RigNodeName(r.name) == "Hat") { playerHat = r; break; }

        string buddyColor = Color(t.GetComponent<Renderer>()), playerColor = playerHat != null ? Color(playerHat) : "(sin cuerpo local)";
        bool onHead = t.parent != null && t.parent.name == "Head";
        float width = t.GetComponent<Renderer>().bounds.size.x;
        bool sameColor = playerHat == null || buddyColor == playerColor;
        bool ok = onHead && sameColor && width > 0.1f && width < 0.4f;
        Debug.Log($"[brushbuddy-sombrero] {(ok ? "OK" : "FALLA")}: en la cabeza {onHead}, color gusano {buddyColor} / jugador {playerColor}, " +
                  $"ancho {width:F2} m (0,1–0,4), capa PlayerPrefs {PlayerPrefs.GetInt("Avatar.Cape", 0)}");

        var camGo = GameObject.Find("CapturaSombrero");
        if (camGo == null) camGo = new GameObject("CapturaSombrero");
        var cam = camGo.GetComponent<Camera>();
        if (cam == null) cam = camGo.AddComponent<Camera>();
        cam.enabled = false; cam.fieldOfView = 35f; cam.nearClipPlane = 0.02f;
        Transform b = buddy.transform;
        Vector3 head = t.position;
        cam.transform.position = head + b.forward * 0.7f + b.right * 0.45f + Vector3.up * 0.18f;
        cam.transform.LookAt(head - Vector3.up * 0.04f);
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
        System.IO.File.WriteAllBytes("Docs/Capturas/brushbuddy_sombrero.png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        rt.Release();
        result.Log("captura: Docs/Capturas/brushbuddy_sombrero.png");
    }
}

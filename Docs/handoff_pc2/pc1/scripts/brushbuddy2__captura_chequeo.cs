// Unity_RunCommand, en Play (Pradera, Brushbuddy encendido): UNA corrida hace las 2 capturas y el chequeo puntual de brushbuddy2.
//   t = 0      festeja (Rig.Celebrate) frente a la cámara  → a 0,26 s (pico del primer salto) Docs/Capturas/brushbuddy_festejo.png
//   t = 2,0 s  susto con un «hechizo» a 0,5 m (StartleAt)  → a 0,12 s (respingo y cabeza gacha) Docs/Capturas/brushbuddy_susto.png
// Después de ~2,5 s leer la consola: una línea «[brushbuddy2] OK …» o «[brushbuddy2] FALLA …».
using UnityEngine;
using UnityEditor;
using SpellSimulator.World.Companion;
internal class CommandScript : IRunCommand
{
    private static double start;
    private static int step;
    private static Brushbuddy buddy;
    private static BrushbuddyRig rig;
    private static Camera cam;
    private static float happyAtShot, frightAtShot, backAtShot;
    private static Vector3 spell, before;

    public void Execute(ExecutionResult result)
    {
        buddy = BrushbuddySpawner.Current;
        if (buddy == null) { result.LogError("no hay Brushbuddy (¿Play en Pradera?)"); return; }
        rig = buddy.GetComponent<BrushbuddyRig>();
        var player = SpellSimulator.Core.PlayerRegistry.Local;
        if (player == null || player.Root == null) { result.LogError("no hay jugador local"); return; }

        // Frente al jugador a 1,8 m, quieto y mirándolo (como las capturas de modelos2).
        Vector3 f = player.Head != null ? player.Head.forward : player.Root.forward; f.y = 0f; f.Normalize();
        var body = buddy.GetComponent<Rigidbody>();
        body.position = player.Root.position + f * 1.8f;
        body.linearVelocity = Vector3.zero;
        buddy.transform.position = body.position;
        buddy.transform.rotation = Quaternion.LookRotation(-f, Vector3.up);

        var camGo = GameObject.Find("CapturaBrushbuddy");
        if (camGo == null) camGo = new GameObject("CapturaBrushbuddy");
        cam = camGo.GetComponent<Camera>();
        if (cam == null) cam = camGo.AddComponent<Camera>();
        cam.enabled = false; cam.fieldOfView = 40f; cam.nearClipPlane = 0.03f;
        Transform b = buddy.transform;
        cam.transform.position = b.position + b.right * 1.6f + Vector3.up * 0.35f;
        cam.transform.LookAt(b.position + b.forward * 0.25f + Vector3.up * 0.15f);

        rig.Celebrate();
        start = EditorApplication.timeSinceStartup;
        step = 0;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        result.Log("en curso: festejo y susto; leer la consola en ~2,5 s (estado {0})", buddy.State);
    }

    private static void Tick()
    {
        if (buddy == null || !EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
        double t = EditorApplication.timeSinceStartup - start;
        if (step == 0 && t >= 0.26)
        {
            happyAtShot = rig.Happiness;
            Shot("Docs/Capturas/brushbuddy_festejo.png");
            step = 1;
        }
        else if (step == 1 && t >= 2.0)
        {
            // «Hechizo» a 0,5 m delante de él (entre él y el jugador): tiene que recular hacia atrás.
            Transform b = buddy.transform;
            spell = b.position + b.forward * 0.5f;
            before = b.position;
            buddy.StartleAt(spell);
            step = 2;
        }
        else if (step == 2 && t >= 2.12)
        {
            frightAtShot = rig.Fright;
            Vector3 moved = buddy.transform.position - before; moved.y = 0f;
            Vector3 away = before - spell; away.y = 0f;
            backAtShot = Vector3.Dot(moved, away.normalized);
            Shot("Docs/Capturas/brushbuddy_susto.png");
            var casterField = typeof(Brushbuddy).GetField("caster", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            bool subscribed = casterField != null && casterField.GetValue(buddy) as Object != null;
            bool ok = happyAtShot > 0.3f && frightAtShot > 0.8f && backAtShot > 0.05f && subscribed;
            Debug.Log($"[brushbuddy2] {(ok ? "OK" : "FALLA")}: festejo alegría {happyAtShot:F2} (>0,3), susto {frightAtShot:F2} (>0,8), " +
                      $"reculó {backAtShot:F2} m (>0,05), escucha SpellCompiled {subscribed}, quieto hace {buddy.PlayerStillTime:F1} s, estado {buddy.State}");
            EditorApplication.update -= Tick;
        }
    }

    private static void Shot(string path)
    {
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.Destroy(tex); rt.Release(); Object.Destroy(rt);
    }
}

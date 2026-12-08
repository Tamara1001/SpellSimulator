using System.Text;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.UI;
using SpellSimulator.World;

// Tanda espejo: chequeo en Play + 3 capturas (~4 s, termina solo). Correr EN PLAY, después del smoke.
// Para al jugador frente al espejo de la torre a 1 m y a 3 m (y de costado), y anota el nivel y el tamaño de la textura.
// Log: "[Espejo] cerca=Near 1:1 lejos=Far 1:1 costado=… espaldas=False". Deja Docs/Capturas/espejo_{cerca,lejos,costado}.png.
// Al final devuelve al jugador a donde estaba.
internal class CommandScript : IRunCommand
{
    const string Dir = "Docs/Capturas/";

    static void Move(Transform root, Vector3 position, Quaternion rotation)
    {
        var body = root.GetComponent<Rigidbody>();
        if (body != null)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = position;
            body.rotation = rotation;
        }
        root.SetPositionAndRotation(position, rotation);
        Physics.SyncTransforms();
    }

    static string State(PlanarMirror m)
    {
        RenderTexture t = m.Texture;
        return m.Tier + (t != null ? $"({t.width}x{t.height})" : "(sin textura)");
    }

    public void Execute(ExecutionResult result)
    {
        if (!Application.isPlaying) { result.LogError("Correr en Play."); return; }
        GameObject root = GameObject.Find("WhaMirror");
        PlanarMirror mirror = root != null ? root.GetComponentInChildren<PlanarMirror>() : null;
        IPlayerContext player = PlayerRegistry.Local;
        if (mirror == null || player == null || player.Root == null)
        {
            Debug.Log("[Espejo] falta el espejo de la torre (WhaMirror) o el jugador local");
            return;
        }
        if (MainMenu.IsActive && MainMenu.Instance != null) MainMenu.Instance.EnterSandbox();

        Transform body = player.Root;
        Vector3 homePos = body.position;
        Quaternion homeRot = body.rotation;
        Vector3 front = Vector3.ProjectOnPlane(mirror.transform.forward, Vector3.up).normalized;
        Vector3 side = Vector3.Cross(Vector3.up, front);
        Vector3 basePos = root.transform.position;
        Vector3 At(float distance, float aside)
        {
            Vector3 p = basePos + front * distance + side * aside;
            p.y = homePos.y;
            return p;
        }
        Quaternion Facing(Vector3 from) => Quaternion.LookRotation(Vector3.ProjectOnPlane(basePos - from, Vector3.up), Vector3.up);

        var report = new StringBuilder("[Espejo]");
        double t0 = EditorApplication.timeSinceStartup;
        int step = 0;
        Vector3 p0 = At(1f, 0f);
        Move(body, p0, Facing(p0));
        EditorApplication.CallbackFunction tick = null;
        tick = () =>
        {
            double t = EditorApplication.timeSinceStartup - t0;
            if (step == 0 && t > 1.0)
            {
                report.Append(" cerca=").Append(State(mirror));
                ScreenCapture.CaptureScreenshot(Dir + "espejo_cerca.png");
                Vector3 p = At(3f, 0f);
                Move(body, p, Facing(p));
                step = 1;
            }
            else if (step == 1 && t > 2.0)
            {
                report.Append(" lejos=").Append(State(mirror));
                ScreenCapture.CaptureScreenshot(Dir + "espejo_lejos.png");
                Vector3 p = At(1.4f, 0.9f);
                Move(body, p, Facing(p));
                step = 2;
            }
            else if (step == 2 && t > 3.0)
            {
                report.Append(" costado=").Append(State(mirror));
                ScreenCapture.CaptureScreenshot(Dir + "espejo_costado.png");
                Vector3 p = basePos - front * 1.2f;   // detrás: no tiene que dibujar
                p.y = homePos.y;
                Move(body, p, Facing(p));
                step = 3;
            }
            else if (step == 3 && t > 3.6)
            {
                report.Append(" espaldas=").Append(mirror.IsRendering);
                Move(body, homePos, homeRot);
                Debug.Log(report.ToString());
                EditorApplication.update -= tick;
            }
        };
        EditorApplication.update += tick;
        result.Log("Chequeo del espejo en marcha (~4 s); el resultado sale en la consola como [Espejo].");
    }
}

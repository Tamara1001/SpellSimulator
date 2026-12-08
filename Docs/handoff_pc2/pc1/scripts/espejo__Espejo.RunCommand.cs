using System.Text;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Player;
using SpellSimulator.UI;
using SpellSimulator.World;
using SpellSimulator.World.Map;

// Tanda espejo11: rehace el chequeo del espejo de la torre (reemplaza a espejo__Espejo.RunCommand.cs). Correr EN PLAY (~4 s, termina solo).
// Arreglos respecto del anterior:
// - Antes el jugador quedaba a la altura de donde estaba (homePos.y), no en el piso de la torre: quedaba metido en la loma o
//   volando y la física lo corría (en espejo_cerca.png el espejo ni entra en la vista).
//   Ahora queda en el piso del espejo + SpawnRules.BodyLift.
// - Ahora también endereza la mirada (PlayerLook.ResetPitch) y frena el cuerpo en cada paso.
// - Además de nivel y textura, anota por qué: en la vista, distancia al centro y a la luna, y dónde quedó la cámara.
// Esperado (PC): "cerca=Near", "lejos=Mid", "costado=Near o Mid", "espaldas=False".
// Log: "[Espejo11] ...". 1 captura: Docs/Capturas/espejo11_cerca.png. Al final devuelve al jugador a donde estaba.
// Sin System.Reflection y con rutas relativas.
internal class CommandScript : IRunCommand
{
    const string Shot = "Docs/Capturas/espejo11_cerca.png";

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
        var look = root.GetComponent<PlayerLook>();
        if (look != null) look.ResetPitch();
        Physics.SyncTransforms();
    }

    static string State(PlanarMirror m, Transform pane, Transform body)
    {
        RenderTexture t = m.Texture;
        Camera cam = Camera.main;
        string why = "sin Camera.main";
        if (cam != null)
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(cam);
            bool inView = GeometryUtility.TestPlanesAABB(planes, pane.GetComponent<Renderer>().bounds);
            Bounds b = pane.GetComponent<MeshFilter>().sharedMesh.bounds;
            Vector3 center = pane.TransformPoint(new Vector3(b.center.x, b.center.y, 0f));
            Vector3 p = cam.transform.position;
            float front = Vector3.Dot(p - center, pane.forward);
            why = $"vista {inView}, centro {Vector3.Distance(p, center):F2} m, delante {front:F2} m, cámara {p.y - pane.root.position.y:F2} m sobre el piso, cuerpo {body.position}";
        }
        return m.Tier + (t != null ? $"({t.width}x{t.height})" : "(sin textura)") + " [" + why + "]";
    }

    public void Execute(ExecutionResult result)
    {
        if (!Application.isPlaying) { result.LogError("Correr en Play."); return; }
        GameObject root = GameObject.Find("WhaMirror");
        PlanarMirror mirror = root != null ? root.GetComponentInChildren<PlanarMirror>() : null;
        IPlayerContext player = PlayerRegistry.Local;
        if (mirror == null || player == null || player.Root == null)
        {
            Debug.Log("[Espejo11] falta el espejo de la torre (WhaMirror) o el jugador local");
            return;
        }
        if (MainMenu.IsActive && MainMenu.Instance != null) MainMenu.Instance.EnterSandbox();

        Transform body = player.Root;
        Transform pane = mirror.transform;
        Vector3 homePos = body.position;
        Quaternion homeRot = body.rotation;
        Vector3 front = Vector3.ProjectOnPlane(root.transform.forward, Vector3.up).normalized;
        Vector3 side = Vector3.Cross(Vector3.up, front);
        Vector3 basePos = root.transform.position;
        float floorY = basePos.y + SpawnRules.BodyLift;   // el piso de la planta baja es el pie del espejo
        Vector3 At(float distance, float aside)
        {
            Vector3 p = basePos + front * distance + side * aside;
            p.y = floorY;
            return p;
        }
        Quaternion Facing(Vector3 from) => Quaternion.LookRotation(Vector3.ProjectOnPlane(basePos - from, Vector3.up), Vector3.up);

        var report = new StringBuilder("[Espejo11]");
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
                report.Append(" cerca=").Append(State(mirror, pane, body));
                ScreenCapture.CaptureScreenshot(Shot);
                Vector3 p = At(3f, 0f);
                Move(body, p, Facing(p));
                step = 1;
            }
            else if (step == 1 && t > 2.0)
            {
                report.Append(" lejos=").Append(State(mirror, pane, body));
                Vector3 p = At(1.4f, 0.9f);
                Move(body, p, Facing(p));
                step = 2;
            }
            else if (step == 2 && t > 3.0)
            {
                report.Append(" costado=").Append(State(mirror, pane, body));
                Vector3 p = basePos - front * 1.2f;   // detrás (del otro lado del muro): no tiene que dibujar
                p.y = floorY;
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
        result.Log("Chequeo del espejo en marcha (~4 s); el resultado sale en la consola como [Espejo11].");
    }
}

// Unity_RunCommand en la PC1, en Play (Pradera), con el Brushbuddy cerca. Sin reflection; rutas relativas. Dos pasos:
//   Paso = 1: lo agarra con el mismo pedido que E / el gatillo (PlayerInteractor.TryGrab) y lo deja agarrado.
//   (esperar ~1 s: el rig lo cuelga en LateUpdate)
//   Paso = 2: saca Docs/Capturas/brushbuddy_agarrado.png, lo suelta y chequea que vuelva a ignorar al jugador.
// Línea: «[brushbuddy-agarrar] paso N OK …» o «… FALLA …». Después, a ojo: cae, se alegra (dejado) y vuelve a seguir.
using UnityEngine;
using SpellSimulator.Player;
using SpellSimulator.World;
using SpellSimulator.World.Companion;
internal class CommandScript : IRunCommand
{
    private const int Paso = 1;

    public void Execute(ExecutionResult result)
    {
        var player = SpellSimulator.Core.PlayerRegistry.Local;
        Brushbuddy buddy = BrushbuddySpawner.Current;
        var interactor = Object.FindFirstObjectByType<PlayerInteractor>();
        if (player == null || player.Root == null || buddy == null || interactor == null) { result.LogError("falta jugador, Brushbuddy o PlayerInteractor (¿Play en Pradera?)"); return; }
        int me = Holdable.LocalOwnerId;
        Rigidbody body = buddy.GetComponent<Rigidbody>();
        Collider own = buddy.GetComponent<Collider>();

        if (Paso == 1)
        {
            Transform handle = buddy.transform.Find("Brushbuddy_Agarre");
            bool handleOk = handle != null && handle.gameObject.layer == 0 && handle.TryGetComponent(out Collider hc) && hc.isTrigger;
            bool grabbed = interactor.TryGrab(new GrabRequest(me, buddy.gameObject, 1.5f));
            bool ok = handleOk && grabbed && buddy.IsHeld && buddy.State == BuddyState.Airborne
                      && body.constraints == RigidbodyConstraints.FreezeRotation && !body.useGravity;
            Debug.Log($"[brushbuddy-agarrar] paso 1 {(ok ? "OK" : "FALLA")}: asa {(handleOk ? "ok" : "MAL")}, TryGrab {grabbed}, IsHeld {buddy.IsHeld}, " +
                      $"estado {buddy.State}, constraints {body.constraints}, gravedad {body.useGravity}, capa {LayerMask.LayerToName(buddy.gameObject.layer)}. Esperar 1 s y correr el paso 2.");
            return;
        }

        // Paso 2: captura desde la cabeza del jugador, después suelta.
        Transform head = player.Head != null ? player.Head : player.Root;
        var camGo = new GameObject("CapturaBrushbuddyAgarrar");
        var cam = camGo.AddComponent<Camera>();
        cam.enabled = false; cam.fieldOfView = 60f; cam.nearClipPlane = 0.05f;
        Vector3 at = body.position + Vector3.down * 0.4f;
        Vector3 side = Vector3.Cross(Vector3.up, (at - head.position).normalized);
        cam.transform.position = head.position + side * 0.6f + Vector3.up * 0.1f;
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
        System.IO.File.WriteAllBytes("Docs/Capturas/brushbuddy_agarrado.png", tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        rt.Release();
        Object.DestroyImmediate(camGo);

        bool wasHeld = buddy.IsHeld;
        interactor.Release(me, false);
        int cols = 0, ignored = 0;
        foreach (var c in player.Root.GetComponentsInChildren<Collider>(true))
        {
            if (c.isTrigger) continue;
            cols++;
            if (own != null && Physics.GetIgnoreCollision(own, c)) ignored++;
        }
        bool ok2 = wasHeld && !buddy.IsHeld && body.useGravity && cols > 0 && ignored == cols;
        Debug.Log($"[brushbuddy-agarrar] paso 2 {(ok2 ? "OK" : "FALLA")}: estaba agarrado {wasHeld}, soltado {!buddy.IsHeld}, gravedad {body.useGravity}, " +
                  $"colliders del jugador ignorados {ignored}/{cols}. Captura: Docs/Capturas/brushbuddy_agarrado.png (tiene que colgar de la cabeza, cola abajo).");
    }
}

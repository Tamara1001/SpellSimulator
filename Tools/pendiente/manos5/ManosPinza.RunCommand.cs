using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Reflection;

// MANOS5: la mano de VR toma la pluma en PINZA con mandos. Pegar como Code de Unity_RunCommand, en EDICIÓN (no en Play), después de
// compilar con manos5 instalada. Escena de vista previa: no toca la escena abierta.
// Arma un jugador mínimo (cabeza + 2 mandos sostenidos de frente, pose «grip» de OpenXR) con los brazos de VR de verdad
// (VrArmsRig.Bind por reflexión) y pone el prefab Pen en la mano derecha con PhysicalTool.PlaceInHand, como en el juego (VR: punta
// por el rayo bajada 35°, punto de pinza de la pluma en el mando). Loguea:
//   pinza = distancia del punto de pinza de la mano al de la pluma (esperado < 0,5 cm);
//   dedos = cuánto cerró cada dedo (0 abierto, 1 puño): esperado pulgar, índice y mayor < 1 (frenan en la pluma), anular y meñique ~1.
// Deja en Docs/Capturas/manos/: manos5_pinza_mandos_costado.png (de afuera) y manos5_pinza_mandos_jugador.png (desde la cabeza).
// Con manos rastreadas lo mide la matriz de agarre (SpellSimulator/Harness/Run Grip Matrix, modo vr-manos, lápiz y plumas).
internal class CommandScript : IRunCommand
{
    const string Dir = "Docs/Capturas/manos/";
    const string PenPrefab = "Assets/_Project/Prefabs/Objects/Pen.prefab";

    public void Execute(ExecutionResult result)
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) { result.LogError("Salir de Play / esperar la compilación"); return; }
        Directory.CreateDirectory(Dir);
        var scene = EditorSceneManager.NewPreviewScene();
        SpellSimulator.Player.VrArmsRig rig = null;
        PropertyInfo isVr = typeof(SpellSimulator.Player.PlatformDetector).GetProperty("IsVR", BindingFlags.Public | BindingFlags.Static);
        bool wasVr = SpellSimulator.Player.PlatformDetector.IsVR;
        try
        {
            var lightGo = new GameObject("luz");
            var light = lightGo.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.3f;
            lightGo.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(lightGo, scene);

            var root = new GameObject("RigVR");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, scene);
            var head = new GameObject("Cabeza").transform; head.SetParent(root.transform, false);
            head.localPosition = new Vector3(0f, 1.6f, 0f);
            var cam = head.gameObject.AddComponent<Camera>(); cam.scene = scene; cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.6f, 0.68f); cam.fieldOfView = 60f; cam.nearClipPlane = 0.01f;
            var left = new GameObject("ManoIzquierdaVR").transform; left.SetParent(root.transform, false);
            var right = new GameObject("ManoDerechaVR").transform; right.SetParent(root.transform, false);
            left.SetPositionAndRotation(new Vector3(-0.2f, 1.15f, 0.35f), HeldForward());
            right.SetPositionAndRotation(new Vector3(0.18f, 1.2f, 0.38f), HeldForward());

            var asset = Resources.Load<GameObject>(SpellSimulator.Player.VrArmsRig.ModelResource);
            if (asset == null) { result.LogError("Falta " + SpellSimulator.Player.VrArmsRig.ModelResource); return; }
            var model = (GameObject)Object.Instantiate(asset, root.transform);
            rig = model.AddComponent<SpellSimulator.Player.VrArmsRig>();
            MethodInfo bind = typeof(SpellSimulator.Player.VrArmsRig).GetMethod("Bind", BindingFlags.NonPublic | BindingFlags.Instance);
            if (bind == null || !(bool)bind.Invoke(rig, new object[] { null, head, left, right })) { result.LogError("VrArmsRig.Bind falló"); return; }

            var penAsset = AssetDatabase.LoadAssetAtPath<GameObject>(PenPrefab);
            if (penAsset == null) { result.LogError("Falta " + PenPrefab); return; }
            var pen = (GameObject)Object.Instantiate(penAsset);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(pen, scene);
            var tool = pen.GetComponent<SpellSimulator.World.PhysicalTool>();
            if (tool == null) { result.LogError("Pen.prefab sin PhysicalTool"); return; }
            isVr.SetValue(null, true);
            tool.PlaceInHand(right);

            float[] curls = new float[5];
            float error = rig.ControllerPinchError(true, pen, curls);
            string[] names = { "pulgar", "índice", "mayor", "anular", "meñique" };
            string fingers = "";
            for (int i = 0; i < 5; i++) fingers += $"{names[i]} {curls[i]:F2}  ";
            result.Log($"[mandos, pluma en la derecha] pinza a {error * 100f:F2} cm del punto de pinza de la pluma (esperado < 0,5) | dedos: {fingers}");
            bool tripod = curls[0] < 0.98f && curls[1] < 0.98f && curls[2] < 0.98f && curls[3] > 0.9f && curls[4] > 0.9f;
            result.Log(tripod ? "dedos en pinza: OK" : "dedos: NO quedan en pinza (pasá la captura)");

            // De afuera: a la derecha y un poco adelante de la mano, mirándola.
            Vector3 at = right.position;
            var side = new GameObject("CamaraCostado").transform; side.SetParent(root.transform, false);
            var sideCam = side.gameObject.AddComponent<Camera>(); sideCam.scene = scene; sideCam.clearFlags = CameraClearFlags.SolidColor;
            sideCam.backgroundColor = cam.backgroundColor; sideCam.fieldOfView = 40f; sideCam.nearClipPlane = 0.01f;
            side.position = at + new Vector3(0.28f, 0.06f, 0.12f);
            Shot(sideCam, side, at, Dir + "manos5_pinza_mandos_costado.png");
            Shot(cam, head, at, Dir + "manos5_pinza_mandos_jugador.png");
            result.Log("capturas en " + Dir + "manos5_pinza_mandos_*.png");
        }
        finally
        {
            isVr.SetValue(null, wasVr);
            PropertyInfo local = typeof(SpellSimulator.Player.VrArmsRig).GetProperty("LocalVr", BindingFlags.Public | BindingFlags.Static);
            if (local != null && (Object)local.GetValue(null) == rig) local.SetValue(null, null);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    /// <summary>Mando sostenido de frente: +Z = mango (del meñique al pulgar), +Y = hacia la muñeca.</summary>
    static Quaternion HeldForward()
    {
        Vector3 handle = new Vector3(0f, Mathf.Cos(30f * Mathf.Deg2Rad), Mathf.Sin(30f * Mathf.Deg2Rad));
        return Quaternion.LookRotation(handle, Vector3.Cross(handle, Vector3.right));
    }

    static void Shot(Camera cam, Transform eye, Vector3 target, string path)
    {
        Quaternion before = eye.rotation;
        eye.LookAt(target);
        var rt = new RenderTexture(640, 480, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(640, 480, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 640, 480), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        eye.rotation = before;
    }
}

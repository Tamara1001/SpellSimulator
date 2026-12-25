using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Reflection;

// MANOS2 (bugs 1 y 2): mide la mano visible con MANDOS ya instalada la tanda manos2. Pegar como Code de Unity_RunCommand, en EDICIÓN
// (no en Play), después de compilar. Escena de vista previa: no toca la escena abierta.
// Arma un jugador mínimo (cabeza + 2 mandos con la pose «grip» de OpenXR del Quest: mango inclinado ~30°, +Y hacia la muñeca) y
// los brazos de VR de verdad (VrArmsRig.Bind por reflexión, porque Mount es internal). Para cada pose loguea:
//   palma = grados entre la palma del modelo (medida en los huesos de los nudillos) y la de la mano real; nudillos = idem.
//   barra = si la barra de la muñeca se mostraría (misma cuenta que VrWristHotbar) y hacia dónde mira la palma visible.
// Esperado: palma < 10° y nudillos < 20° en las dos manos; en «palma a la cara» barra = SÍ y la palma visible mira a los ojos.
// Antes del arreglo la palma daba ~90° (lo prueba VrControllerPalmTests.ConLaCuentaVieja_LasManosQuedabanGiradas90).
// Deja en Docs/Capturas/manos/: manos2_mandos_de_frente.png y manos2_palma_a_la_cara.png (vista de la cabeza).
internal class CommandScript : IRunCommand
{
    const string Dir = "Docs/Capturas/manos/";

    public void Execute(ExecutionResult result)
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) { result.LogError("Salir de Play / esperar la compilación"); return; }
        Directory.CreateDirectory(Dir);
        var scene = EditorSceneManager.NewPreviewScene();
        SpellSimulator.Player.VrArmsRig rig = null;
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
            cam.backgroundColor = new Color(0.55f, 0.6f, 0.68f); cam.fieldOfView = 70f; cam.nearClipPlane = 0.01f;
            var left = new GameObject("ManoIzquierdaVR").transform; left.SetParent(root.transform, false);
            var right = new GameObject("ManoDerechaVR").transform; right.SetParent(root.transform, false);

            var asset = Resources.Load<GameObject>(SpellSimulator.Player.VrArmsRig.ModelResource);
            if (asset == null) { result.LogError("Falta " + SpellSimulator.Player.VrArmsRig.ModelResource); return; }
            var model = (GameObject)Object.Instantiate(asset, root.transform);
            rig = model.AddComponent<SpellSimulator.Player.VrArmsRig>();

            // Pose 1: los dos mandos de frente, a la altura del pecho.
            Pose(left, new Vector3(-0.2f, 1.15f, 0.35f), HeldForward());
            Pose(right, new Vector3(0.2f, 1.15f, 0.35f), HeldForward());
            MethodInfo bind = typeof(SpellSimulator.Player.VrArmsRig).GetMethod("Bind", BindingFlags.NonPublic | BindingFlags.Instance);
            if (bind == null || !(bool)bind.Invoke(rig, new object[] { null, head, left, right })) { result.LogError("VrArmsRig.Bind falló"); return; }
            Measure(result, rig, head, left, right, "de frente");
            Shot(cam, head, (left.position + right.position) * 0.5f, Dir + "manos2_mandos_de_frente.png");

            // Pose 2: muñeca izquierda delante de la cara con la palma hacia los ojos (dedos hacia arriba).
            Vector3 at = new Vector3(-0.05f, 1.42f, 0.3f);
            Pose(left, at, PalmToward(head.position - at));
            Measure(result, rig, head, left, right, "palma a la cara");
            Shot(cam, head, at, Dir + "manos2_palma_a_la_cara.png");
            result.Log("capturas en " + Dir + "manos2_*.png");
        }
        finally
        {
            // Bind deja el rig como LocalVr (estático): se limpia para que no quede apuntando a un objeto borrado.
            PropertyInfo local = typeof(SpellSimulator.Player.VrArmsRig).GetProperty("LocalVr", BindingFlags.Public | BindingFlags.Static);
            if (local != null && (Object)local.GetValue(null) == rig) local.SetValue(null, null);
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    static void Measure(ExecutionResult result, SpellSimulator.Player.VrArmsRig rig, Transform head, Transform left, Transform right, string pose)
    {
        float lp = rig.ControllerPalmError(false, out float lk);
        float rp = rig.ControllerPalmError(true, out float rk);
        result.Log($"[{pose}] izquierda: palma {lp:F1}°, nudillos {lk:F1}° | derecha: palma {rp:F1}°, nudillos {rk:F1}°");
        // Barra de la muñeca: misma cuenta que VrWristHotbar (+X del mando izquierdo hacia los ojos y muñeca en la mirada).
        Vector3 to = left.position - head.position;
        float distance = to.magnitude; to /= distance;
        float face = Vector3.Dot(left.right, -to), gaze = Vector3.Dot(head.forward, to);
        bool shows = SpellSimulator.Player.VrWristMath.Wants(false, face, gaze, distance, false);
        result.Log($"[{pose}] barra de la muñeca: {(shows ? "SÍ" : "no")} (palma·ojos {face:F2}, mirada {gaze:F2})");
    }

    /// <summary>Mando sostenido de frente: +Z = mango (del meñique al pulgar), +Y = hacia la muñeca.</summary>
    static Quaternion HeldForward()
    {
        Vector3 handle = new Vector3(0f, Mathf.Cos(30f * Mathf.Deg2Rad), Mathf.Sin(30f * Mathf.Deg2Rad));
        return Quaternion.LookRotation(handle, Vector3.Cross(handle, Vector3.right));
    }

    /// <summary>Mando izquierdo con la palma (+X) hacia <paramref name="toEyes"/> y los nudillos hacia arriba.</summary>
    static Quaternion PalmToward(Vector3 toEyes)
    {
        Vector3 x = toEyes.normalized;
        Vector3 up = Vector3.ProjectOnPlane(Vector3.down, x).normalized; // +Y del mando = hacia la muñeca (abajo)
        return Quaternion.LookRotation(Vector3.Cross(x, up), up);
    }

    static void Pose(Transform t, Vector3 position, Quaternion rotation) => t.SetPositionAndRotation(position, rotation);

    static void Shot(Camera cam, Transform head, Vector3 target, string path)
    {
        head.LookAt(target);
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
        head.localRotation = Quaternion.identity;
    }
}

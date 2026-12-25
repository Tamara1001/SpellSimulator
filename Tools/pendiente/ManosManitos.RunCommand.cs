using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;
using System.IO;

// KI-186 (MANOS): capturas de las manitos flotantes ya instaladas (VrFloatingHands). Pegar como Code de Unity_RunCommand, en EDICIÓN
// (no en Play), después de compilar. Escena de vista previa: no toca la escena abierta.
// Deja en Docs/Capturas/manos/: KI186_manitos_abierta_costado.png, KI186_manitos_abierta_palma.png, KI186_manitos_cerrada_costado.png,
// KI186_manitos_dos_manos.png.
internal class CommandScript : IRunCommand
{
    const string Dir = "Docs/Capturas/manos/";

    public void Execute(ExecutionResult result)
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling) { result.LogError("Salir de Play / esperar la compilación"); return; }
        Directory.CreateDirectory(Dir);
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var lightGo = new GameObject("luz");
            var light = lightGo.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.3f;
            lightGo.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
            Move(lightGo, scene);
            var camGo = new GameObject("cam");
            var cam = camGo.AddComponent<Camera>(); cam.scene = scene; cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.6f, 0.68f); cam.fieldOfView = 40f; cam.nearClipPlane = 0.01f;
            Move(camGo, scene);

            Shot(result, cam, scene, false, 0, "KI186_manitos_abierta_costado.png");
            Shot(result, cam, scene, false, 1, "KI186_manitos_abierta_palma.png");
            Shot(result, cam, scene, true, 0, "KI186_manitos_cerrada_costado.png");
            Shot(result, cam, scene, false, 2, "KI186_manitos_dos_manos.png");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    // view 0: costado de la mano derecha (se ve el puño); 1: desde la palma; 2: las dos manos desde la cabeza.
    static void Shot(ExecutionResult result, Camera cam, UnityEngine.SceneManagement.Scene scene, bool closed, int view, string name)
    {
        var go = (GameObject)Object.Instantiate(Resources.Load<GameObject>(SpellSimulator.Player.VrArmsRig.ModelResource));
        Move(go, scene);
        var anim = go.GetComponent<Animator>(); if (anim) anim.enabled = false;
        var bones = new Dictionary<string, Transform>();
        foreach (Transform b in go.GetComponentsInChildren<Transform>(true)) bones[b.name] = b;
        Bake(bones, false);
        var skin = go.GetComponentInChildren<SkinnedMeshRenderer>();
        UnityEngine.Mesh original = skin.sharedMesh;
        Transform[] cuffs = SpellSimulator.Player.VrFloatingHands.Apply(skin, bones, -1);
        if (cuffs == null) { result.LogError("VrFloatingHands.Apply devolvió null (¿FBX sin Read/Write?)"); Object.DestroyImmediate(go); return; }
        foreach (Transform c in cuffs) if (c != null) Move(c.gameObject, scene);
        if (closed) Bake(bones, true);

        Transform hand = bones["hand.R"], fore = bones["forearm.R"];
        Vector3 wrist = hand.position;
        Vector3 axis = (hand.position - fore.position).normalized;
        Vector3 side = Vector3.Cross(axis, Vector3.up).normalized;
        if (view == 0) { cam.transform.position = wrist - axis * 0.10f + side * 0.30f + Vector3.up * 0.10f; cam.transform.LookAt(wrist + axis * 0.05f); }
        else if (view == 1) { cam.transform.position = wrist + axis * 0.08f - Vector3.up * 0.30f + side * 0.05f; cam.transform.LookAt(wrist + axis * 0.06f); }
        else
        {
            Vector3 mid = (bones["hand.L"].position + wrist) * 0.5f;
            Vector3 shoulders = (bones["upper_arm.L"].position + bones["upper_arm.R"].position) * 0.5f;
            cam.transform.position = shoulders + Vector3.up * 0.25f;
            cam.transform.LookAt(mid);
        }
        Save(cam, Dir + name);
        result.Log("guardado " + Dir + name + " (triángulos " + original.triangles.Length / 3 + " → " + skin.sharedMesh.triangles.Length / 3 + ")");
        Object.DestroyImmediate(skin.sharedMesh);
        Object.DestroyImmediate(go);
    }

    // VrGripBake.Apply es internal (el RunCommand no lo ve): misma cuenta con los datos públicos.
    static void Bake(Dictionary<string, Transform> bones, bool closed)
    {
        float[] p = closed ? SpellSimulator.Player.VrGripBakeData.Closed : SpellSimulator.Player.VrGripBakeData.Open;
        string[] names = SpellSimulator.Player.VrGripBakeData.Bones;
        int stride = SpellSimulator.Player.VrGripBake.Stride;
        for (int i = 0; i < names.Length; i++)
        {
            if (!bones.TryGetValue(names[i], out Transform t)) continue;
            int k = i * stride;
            t.localPosition = new Vector3(p[k], p[k + 1], p[k + 2]);
            t.localRotation = new Quaternion(p[k + 3], p[k + 4], p[k + 5], p[k + 6]);
        }
    }

    static void Move(GameObject go, UnityEngine.SceneManagement.Scene s)
    {
        if (go.transform.parent != null) return; // los hijos viajan con su raíz
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, s);
    }

    static void Save(Camera cam, string path)
    {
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
    }
}

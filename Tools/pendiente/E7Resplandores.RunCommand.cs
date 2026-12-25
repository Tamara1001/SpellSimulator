using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

internal class CommandScript : IRunCommand
{
    // Prototipo E7: dos estilos de resplandor sobre objetos de tutorial, sin ensuciar la escena (todo DontSave y se borra al final).
    static readonly Color Gold = new Color(1f, 0.78f, 0.22f, 1f);
    static readonly Color Ink = new Color(0.10f, 0.12f, 0.28f, 1f);
    const string Dir = "Docs/Capturas/informacion/";
    readonly List<UnityEngine.Object> temp = new List<UnityEngine.Object>();

    public void Execute(ExecutionResult result)
    {
        var capType = Type.GetType("SpellSimulator.EditorTools.HarnessCapture, SpellSimulator.Editor");
        var capture = capType.GetMethod("Capture");
        var tower = GameObject.Find("TowerTutorial");
        Vector3 axis = tower != null ? tower.transform.position : Vector3.zero;

        var targets = new List<(string label, GameObject go)>();
        AddNearest(targets, "tintero", "SpellSimulator.World.Inkwell, SpellSimulator.Runtime", "Note_Tutorial_Ink");
        AddNearest(targets, "pluma", "SpellSimulator.World.PhysicalTool, SpellSimulator.Runtime", "Note_Tutorial_Ink");
        AddNearest(targets, "libro", "SpellSimulator.Learning.LibraryBook, SpellSimulator.Runtime", "Note_Tutorial_Book");

        var outlineShader = Shader.Find("SpellSimulator/OutlineHighlight");
        var particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        var haloTex = Track(RadialTexture(128));
        var sparkTex = Track(StarTexture(64));
        try
        {
            foreach (var (label, go) in targets)
            {
                var b = Bounds(go);
                float size = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                Vector3 toAxis = axis - b.center; toAxis.y = 0f;
                if (toAxis.sqrMagnitude < 0.01f) toAxis = Vector3.forward;
                float dist = Mathf.Clamp(size * 3.2f, 0.7f, 3.5f);
                Vector3 camPos = b.center + toAxis.normalized * dist + Vector3.up * dist * 0.45f;
                result.Log($"{label}: {go.name} en {b.center} tamaño {size:F2}");

                capture.Invoke(null, new object[] { Dir + $"E7_antes_{label}.png", camPos, b.center, 900, 600, 45f, -1 });

                // Estilo A: contorno dorado (pico del latido).
                var hulls = Hulls(go, outlineShader, Mathf.Clamp(size * 0.035f, 0.004f, 0.016f), Gold);
                capture.Invoke(null, new object[] { Dir + $"E7_estiloA_{label}.png", camPos, b.center, 900, 600, 45f, -1 });
                foreach (var h in hulls) h.SetActive(false);

                // Estilo B: halo suave + destellos de tinta que suben.
                Halo(b, size, camPos, particleShader, haloTex, sparkTex);
                capture.Invoke(null, new object[] { Dir + $"E7_estiloB_{label}.png", camPos, b.center, 900, 600, 45f, -1 });
                ClearTemp(keepTextures: true);
            }
        }
        finally { ClearTemp(keepTextures: false); }
        result.Log("Listo: " + targets.Count + " objetos");
    }

    void AddNearest(List<(string, GameObject)> list, string label, string typeName, string anchorName)
    {
        var t = Type.GetType(typeName);
        var anchor = GameObject.Find(anchorName);
        if (t == null || anchor == null) return;
        GameObject best = null; float bestD = 6f;
        foreach (var o in UnityEngine.Object.FindObjectsByType(t, FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            var go = ((Component)o).gameObject;
            float d = Vector3.Distance(go.transform.position, anchor.transform.position);
            if (d < bestD) { bestD = d; best = go; }
        }
        if (best != null) list.Add((label, best));
    }

    static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        var b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.one * 0.2f);
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    List<GameObject> Hulls(GameObject go, Shader shader, float width, Color color)
    {
        var list = new List<GameObject>();
        var mat = Track(new Material(shader) { hideFlags = HideFlags.DontSave });
        mat.SetColor("_Color", color); mat.SetFloat("_Width", width);
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null || mf.gameObject.name == "ContornoResaltado") continue;
            var h = Track(new GameObject("E7_Hull") { hideFlags = HideFlags.DontSave, layer = mf.gameObject.layer });
            // Raíz propia (sin colgarla del objeto): así la escena no queda modificada.
            h.transform.SetPositionAndRotation(mf.transform.position, mf.transform.rotation);
            h.transform.localScale = mf.transform.lossyScale;
            h.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            var mr = h.AddComponent<MeshRenderer>();
            var mats = new Material[Mathf.Max(1, mf.sharedMesh.subMeshCount)];
            for (int s = 0; s < mats.Length; s++) mats[s] = mat;
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            list.Add(h);
        }
        return list;
    }

    void Halo(Bounds b, float size, Vector3 camPos, Shader shader, Texture2D haloTex, Texture2D sparkTex)
    {
        var add = ParticleMat(shader, haloTex, new Color(1f, 0.82f, 0.4f, 0.55f), additive: true);
        Vector3 back = (b.center - camPos).normalized;
        var halo = Quad("E7_Halo", add, b.center + back * size * 0.5f, size * 2.4f, camPos);

        var inkMat = ParticleMat(shader, sparkTex, new Color(Ink.r, Ink.g, Ink.b, 0.9f), additive: false);
        var goldMat = ParticleMat(shader, sparkTex, new Color(1f, 0.85f, 0.45f, 0.9f), additive: true);
        var rng = new System.Random(7);
        for (int i = 0; i < 14; i++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            float r = size * (0.45f + 0.35f * (float)rng.NextDouble());
            float h = size * (-0.2f + 1.3f * (float)rng.NextDouble());
            var p = b.center + new Vector3(Mathf.Cos(a) * r, h, Mathf.Sin(a) * r);
            float s = size * (0.06f + 0.07f * (float)rng.NextDouble()) * (1.2f - h / (size * 1.3f));
            Quad("E7_Destello", i % 3 == 0 ? goldMat : inkMat, p, Mathf.Max(0.015f, s), camPos);
        }
    }

    Material ParticleMat(Shader shader, Texture2D tex, Color color, bool additive)
    {
        var m = Track(new Material(shader) { hideFlags = HideFlags.DontSave });
        m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", color);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", additive ? 2f : 0f);
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", additive ? (int)UnityEngine.Rendering.BlendMode.One : (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3100;
        return m;
    }

    GameObject Quad(string name, Material mat, Vector3 pos, float size, Vector3 camPos)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        q.hideFlags = HideFlags.DontSave; q.name = name;
        UnityEngine.Object.DestroyImmediate(q.GetComponent<Collider>());
        q.transform.position = pos;
        q.transform.rotation = Quaternion.LookRotation(pos - camPos);
        q.transform.localScale = Vector3.one * size;
        var mr = q.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return Track(q);
    }

    static Texture2D RadialTexture(int n)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
            px[y * n + x] = new Color(1f, 1f, 1f, a * a);
        }
        t.SetPixels(px); t.Apply(); return t;
    }

    static Texture2D StarTexture(int n)
    {
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[n * n];
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
        {
            float dx = Mathf.Abs((x + 0.5f) / n * 2f - 1f), dy = Mathf.Abs((y + 0.5f) / n * 2f - 1f);
            // Estrella de cuatro puntas, como un destello de tinta.
            float star = Mathf.Clamp01(1f - (Mathf.Sqrt(dx) + Mathf.Sqrt(dy)) * 0.9f);
            float a = Mathf.Clamp01(star * 2.2f);
            px[y * n + x] = new Color(1f, 1f, 1f, a);
        }
        t.SetPixels(px); t.Apply(); return t;
    }

    T Track<T>(T o) where T : UnityEngine.Object { temp.Add(o); return o; }

    void ClearTemp(bool keepTextures)
    {
        for (int i = temp.Count - 1; i >= 0; i--)
        {
            var o = temp[i];
            if (o == null) { temp.RemoveAt(i); continue; }
            if (keepTextures && o is Texture2D) continue;
            UnityEngine.Object.DestroyImmediate(o);
            temp.RemoveAt(i);
        }
    }
}

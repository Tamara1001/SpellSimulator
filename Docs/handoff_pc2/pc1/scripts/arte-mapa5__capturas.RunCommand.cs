using System;
using UnityEngine;

// arte-mapa5, después del Build (un chequeo por arreglo, 1-2 capturas por cosa). En edición, sin guardar nada. Pegar como `Code` de Unity_RunCommand.
// Registra: árboles (cuántos, cuántos CC0 comunes/retorcidos, tris totales de Trees), tris de la atalaya, runas del círculo y santuario.
// Capturas en Docs/Capturas/arte_mapa5/: atalaya (baranda torneada + banderín), runas de los menhires, columna del santuario,
// un árbol CC0 común y uno retorcido.
internal class CommandScript : IRunCommand
{
    const string Dir = "Docs/Capturas/arte_mapa5/";

    public void Execute(ExecutionResult result)
    {
        System.IO.Directory.CreateDirectory(Dir);
        var capture = Type.GetType("SpellSimulator.EditorTools.HarnessCapture, SpellSimulator.Editor").GetMethod("Capture");
        void Shot(string name, Vector3 from, Vector3 at, float fov) =>
            result.Log("captura: " + capture.Invoke(null, new object[] { $"{Dir}{name}.png", from, at, 1280, 720, fov, -1 }));
        int Tris(GameObject go) { var mf = go != null ? go.GetComponent<MeshFilter>() : null; return mf != null && mf.sharedMesh != null ? mf.sharedMesh.triangles.Length / 3 : 0; }

        // (1) Árboles: total y CC0.
        var trees = GameObject.Find("Trees");
        if (trees == null) { result.LogError("sin Trees"); return; }
        int count = 0, tris = 0, common = 0, twisted = 0;
        Transform firstCommon = null, firstTwisted = null;
        foreach (Transform c in trees.transform)
        {
            var mf = c.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            count++;
            tris += mf.sharedMesh.triangles.Length / 3;
            string n = mf.sharedMesh.name;
            if (!n.StartsWith("Cc0Tree_", StringComparison.Ordinal)) continue;
            bool tw = n.EndsWith("_3", StringComparison.Ordinal) || n.EndsWith("_4", StringComparison.Ordinal);
            if (tw) { twisted++; if (firstTwisted == null) firstTwisted = c; }
            else { common++; if (firstCommon == null) firstCommon = c; }
        }
        result.Log($"(1) árboles: {count}, CC0 {common} comunes y {twisted} retorcidos (tope 18 y 3), tris de Trees {tris} (antes ~51k)");

        // (2) Atalaya: tris (balaustres torneados + banderín).
        var watch = GameObject.Find("Watchtower");
        result.Log($"(2) atalaya: {Tris(watch)} tris en Struct_Watchtower");
        // (3) Runas del círculo y (4) santuario.
        var circle = GameObject.Find("StoneCircle");
        var runes = circle != null ? circle.transform.Find("StoneCircle_Runas") : null;
        result.Log($"(3) runas del círculo: {(runes != null ? Tris(runes.gameObject) + " tris" : "NO ESTÁN (mal)")}");
        var shrine = GameObject.Find("Shrine");
        result.Log($"(4) santuario: {Tris(shrine)} tris en Struct_Shrine");

        if (watch != null)
        {
            var bb = watch.GetComponent<Renderer>().bounds;
            Transform t = watch.transform;
            Vector3 deck = new Vector3(bb.center.x, bb.max.y - 6.4f, bb.center.z);
            Shot("atalaya", deck + t.right * 6.5f - t.forward * 6.5f + Vector3.up * 1.2f, deck + Vector3.up * 2.4f, 55f);
        }
        if (circle != null)
        {
            Transform t = circle.transform;
            Vector3 L(float r, float deg, float y) => t.TransformPoint(new Vector3(r * Mathf.Cos(deg * Mathf.Deg2Rad), y, r * Mathf.Sin(deg * Mathf.Deg2Rad)));
            Shot("menhires_runas", L(1.6f, 90f, 1.4f), L(4.6f, 270f, 1.0f), 40f);
        }
        if (shrine != null)
        {
            Transform t = shrine.transform;
            Shot("santuario_columna", t.TransformPoint(new Vector3(-0.4f, 1.7f, 1.6f)), t.TransformPoint(new Vector3(-1.5f, 2.3f, -1.9f)), 50f);
        }
        if (firstCommon != null)
        {
            Vector3 p = firstCommon.position, away = (new Vector3(-p.x, 0f, -p.z)).normalized;   // desde el lado del centro del valle
            Shot("arbol_cc0_comun", p + away * 10f + Vector3.up * 2f, p + Vector3.up * 3.5f, 55f);
        }
        if (firstTwisted != null)
        {
            Vector3 p = firstTwisted.position, away = (new Vector3(-p.x, 0f, -p.z)).normalized;
            Shot("arbol_cc0_retorcido", p + away * 17f + Vector3.up * 3f, p + Vector3.up * 5.5f, 55f);
        }
    }
}

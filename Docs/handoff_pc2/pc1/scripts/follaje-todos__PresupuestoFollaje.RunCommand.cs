using System.Collections.Generic;
using UnityEngine;

// follaje-todos: en edición (sin Play), después del Build. Cuenta las copas de tarjetas por tipo de árbol (piezas = renderers = draw
// calls antes del SRP Batcher, y tris) y la copa low-poly que dejó de dibujarse. Pegar como `Code` de Unity_RunCommand. Sin reflexión.
internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        var trees = GameObject.Find("Map/Trees");
        if (trees == null) { result.LogError("sin Map/Trees"); return; }
        var pieces = new Dictionary<string, int>();
        var tris = new Dictionary<string, int>();
        var oldCrown = new Dictionary<string, int>();
        var reacts = new Dictionary<string, int>();
        foreach (Transform tree in trees.transform)
        {
            var f = tree.GetComponent<MeshFilter>();
            if (f == null || f.sharedMesh == null) continue;
            string name = f.sharedMesh.name;
            string kind = name.StartsWith("Cc0Tree_") ? "CC0" : name.StartsWith("Pine_") ? "Pino" : name.StartsWith("Oak_") ? "Roble" : name.StartsWith("Birch_") ? "Abedul" : "Otro";
            foreach (var part in new[] { "LeafCards", "LeafLoose" })
            {
                var p = tree.Find(part);
                if (p == null) continue;
                var pf = p.GetComponent<MeshFilter>();
                Add(pieces, kind, 1);
                Add(tris, kind, pf != null && pf.sharedMesh != null ? (int)pf.sharedMesh.GetIndexCount(0) / 3 : 0);
            }
            if (f.sharedMesh.subMeshCount > 1) Add(oldCrown, kind, (int)f.sharedMesh.GetIndexCount(1) / 3);
            if (tree.GetComponent("FoliageBurn") != null) Add(reacts, kind, 1);
        }
        foreach (var kind in pieces.Keys)
            result.Log($"{kind}: {pieces[kind]} piezas de copa, {tris[kind]} tris de tarjetas; copa low-poly que ya no se dibuja: {Get(oldCrown, kind)} tris; con FoliageBurn: {Get(reacts, kind)}");
        int mPieces = 0, mTris = 0;
        var mountain = GameObject.Find("Map/MountainPines");
        if (mountain != null)
            foreach (var r in mountain.GetComponentsInChildren<MeshRenderer>())
                if (r.name == "Crowns") { mPieces++; mTris += (int)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3; }
        result.Log($"Ladera: {mPieces} piezas de copa, {mTris} tris de tarjetas.");
    }

    private static void Add(Dictionary<string, int> d, string k, int v) { d.TryGetValue(k, out int o); d[k] = o + v; }
    private static int Get(Dictionary<string, int> d, string k) { d.TryGetValue(k, out int o); return o; }
}

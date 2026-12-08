using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.EditorTools;
using SpellSimulator.EditorTools.Map;

// follaje-lucio: chequeo después de MapBuilder.Build (en edición, sin Play; no guarda nada). Pegar como `Code` de Unity_RunCommand.
// Registra:
// (1) robles y abedules con copa de hojas, árboles CC0 Lite intactos (ninguno con LeafCards) y el roble extra de Lucio;
// (2) arbustos, flores y cabezas de flor del pasto;
// (3) presupuesto: renderers (≈ draw calls antes del SRP Batcher), materiales distintos y tris de todo el follaje de tarjetas;
// (4) si lo inflamable quedó puesto (FoliageBurn).
// 2 capturas en Docs/Capturas/follaje_lucio/: robles_lago.png (donde estaban los robles modelo de Lucio) y pradera.png.
// Sin System.Reflection y con rutas relativas.
internal class CommandScript : IRunCommand
{
    const string Dir = "Docs/Capturas/follaje_lucio/";

    public void Execute(ExecutionResult result)
    {
        System.IO.Directory.CreateDirectory(Dir);
        var map = GameObject.Find("Map");
        var trees = map != null ? map.transform.Find("Trees") : null;
        if (trees == null) { result.LogError("sin Map/Trees: ¿se hizo el Build?"); return; }

        int oaks = 0, oakCards = 0, birches = 0, birchCards = 0, cc0 = 0, cc0WithCards = 0, burns = 0;
        foreach (Transform t in trees)
        {
            var f = t.GetComponent<MeshFilter>();
            string mesh = f != null && f.sharedMesh != null ? f.sharedMesh.name : "";
            bool cards = t.Find("LeafCards") != null;
            if (FoliageRollout.TryVariant(mesh, "Oak_", out _)) { oaks++; if (cards) oakCards++; }
            else if (FoliageRollout.TryVariant(mesh, "Birch_", out _)) { birches++; if (cards) birchCards++; }
            else if (mesh.StartsWith("Cc0Tree_")) { cc0++; if (cards) cc0WithCards++; }
            if (t.GetComponent<SpellSimulator.Reactions.FoliageBurn>() != null) burns++;
        }
        var extra = trees.Find("Oak_Lucio");
        result.Log($"(1) robles {oakCards}/{oaks} con copa de hojas, abedules {birchCards}/{birches}, CC0 Lite {cc0} (con LeafCards: {cc0WithCards}, tiene que ser 0), "
            + $"roble extra de Lucio: {(extra != null ? extra.position.ToString() : "no plantado (ver el log [Follaje])")}");

        var proto = map.transform.Find(FoliagePrototype.PrototypeName);
        int bushes = 0, bushBurn = 0;
        if (proto != null)
            foreach (var t in proto.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Bush_") && t.Find("Body") != null)
                {
                    bushes++;
                    if (t.GetComponent<SpellSimulator.Reactions.FoliageBurn>() != null) bushBurn++;
                }
        int noHeads = 0, heads = 0;
        foreach (var f in map.GetComponentsInChildren<MeshFilter>(true))
        {
            if (f.sharedMesh == null) continue;
            if (f.name.StartsWith("GrassChunk") && f.sharedMesh.name.EndsWith("_NoHeads")) noHeads++;
            if (f.name == "FlowerHeads") heads++;
        }
        result.Log($"(2) arbustos {bushes} (en FoliagePrototype: {(proto != null)}), GrassChunks sin cabezas 3D {noHeads}, con cabezas de sprite {heads}");

        // Presupuesto: todo lo que usa el shader de follaje (copas, hojas sueltas, arbustos, flores).
        int renderers = 0, shadowCasters = 0;
        long tris = 0;
        var materials = new HashSet<Material>();
        foreach (var r in map.GetComponentsInChildren<MeshRenderer>(true))
        {
            var m = r.sharedMaterial;
            if (m == null || m.shader == null || m.shader.name != "SpellSimulator/StylizedFoliage") continue;
            var f = r.GetComponent<MeshFilter>();
            if (f == null || f.sharedMesh == null) continue;
            renderers++;
            if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) shadowCasters++;
            materials.Add(m);
            for (int s = 0; s < f.sharedMesh.subMeshCount; s++) tris += f.sharedMesh.GetIndexCount(s) / 3;
        }
        result.Log($"(3) follaje: {renderers} renderers ({shadowCasters} con sombra), {materials.Count} materiales, {tris} tris");
        result.Log($"(4) inflamables: {burns} copas de árbol y {bushBurn}/{bushes} arbustos con FoliageBurn");

        Vector3 lake = new Vector3(-30.2f, 0f, 16f);
        result.Log("captura: " + HarnessCapture.Capture(Dir + "robles_lago.png", lake + new Vector3(8f, 3.2f, -12f), lake + new Vector3(0f, 3f, 0f), 1280, 720, 60f, -1));
        result.Log("captura: " + HarnessCapture.Capture(Dir + "pradera.png", new Vector3(0f, 2.2f, -6f), new Vector3(-12f, 1.2f, 10f), 1280, 720, 60f, -1));
    }
}

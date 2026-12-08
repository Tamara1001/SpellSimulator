// Unity_RunCommand en la PC1, en modo edición (sin Play), DESPUÉS del Build con modelos11. Sin reflexión; no escribe archivos.
// Una línea por objeto y al final «[modelos11] OK» o «[modelos11] FALLA …».
//  - Los 4 easter eggs de la Cabaña del norte, con Movable y Respawnable (la linterna también, desde modelos11).
//  - Las 3 cajas y baúles de la biblioteca de la torre. Las 4 «*_Tower2_*» NO tienen que estar: son de TowerProps.Alchemy, el
//    taller del piso 2 que no se arma desde 42b393e6 (Torre v2, 2026-11-18); el piso 2 es el tutorial de mover objetos.
using UnityEngine;
using UnityEditor;
using SpellSimulator.World;
internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        var fails = new System.Collections.Generic.List<string>();
        foreach (var n in new[] { "EasterEgg_CocoPen", "EasterEgg_InkWand", "EasterEgg_SpellBook", "EasterEgg_Lamp" })
        {
            var go = GameObject.Find(n);
            bool mov = go != null && go.GetComponent<Movable>() != null, resp = go != null && go.GetComponent<Respawnable>() != null;
            result.Log("{0}: {1}, Movable {2}, Respawnable {3}", n, go != null ? "está" : "NO está", mov, resp);
            if (!mov || !resp) fails.Add(n);
        }
        foreach (var n in new[] { "Chest_Library_A", "Crate_Library_A", "Crate_Library_B" })
        {
            var go = GameObject.Find(n);
            var mf = go != null ? go.GetComponent<MeshFilter>() : null;
            bool ok = go != null && go.GetComponent<Movable>() != null && mf != null && mf.sharedMesh != null;
            result.Log("{0}: {1}, malla {2}", n, go != null ? "está" : "NO está", mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "-");
            if (!ok) fails.Add(n);
        }
        foreach (var n in new[] { "Chest_Tower2_A", "Chest_Tower2_B", "Crate_Tower2_A", "Crate_Tower2_B", "AlchemyTable" })
            if (GameObject.Find(n) != null) { result.Log("{0}: está y no debería (¿se volvió a armar Alchemy?)", n); fails.Add(n); }
        if (fails.Count == 0) result.Log("[modelos11] OK: 4 easter eggs agarrables y 3 cajas de la biblioteca; sin las del piso 2 (a propósito)");
        else result.LogError("[modelos11] FALLA: " + string.Join(", ", fails));
    }
}

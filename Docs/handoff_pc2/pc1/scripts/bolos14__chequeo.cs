// Unity_RunCommand en la PC1, en Play (Pradera), DESPUÉS de regenerar el mapa. Sin reflection.
// Chequea los 12 bolos (bolos14): collider convexo con la malla, malla cerrada con base, y que sigan parados ~3 s después (no se tambalean solos).
// Línea en la consola: «[bolos14] OK …» o «[bolos14] FALLA …».
using UnityEngine;
using UnityEditor;
using SpellSimulator.World;
internal class CommandScript : IRunCommand
{
    private static double start;
    private static BowlingPins[] groups;

    public void Execute(ExecutionResult result)
    {
        groups = Object.FindObjectsByType<BowlingPins>(FindObjectsSortMode.None);
        if (groups.Length == 0) { result.LogError("no hay BowlingPins (¿Play en Pradera con el mapa nuevo?)"); return; }
        int pins = 0, hull = 0, capsule = 0, closedBase = 0;
        foreach (var g in groups)
        {
            g.StandUp();
            for (int i = 0; i < g.Total; i++)
            {
                Rigidbody rb = g.Pin(i);
                if (rb == null) continue;
                pins++;
                if (rb.TryGetComponent(out MeshCollider mc) && mc.convex && mc.sharedMesh != null) hull++;
                if (rb.GetComponent<CapsuleCollider>() != null) capsule++;
                Mesh m = rb.GetComponent<MeshFilter>().sharedMesh;
                if (m != null && m.isReadable)
                {
                    Vector3[] v = m.vertices; int[] t = m.triangles; int down = 0;
                    for (int k = 0; k < t.Length; k += 3)
                    {
                        Vector3 a = v[t[k]], b = v[t[k + 1]], c = v[t[k + 2]];
                        if (Vector3.Cross(b - a, c - a).normalized.y < -0.99f && (a.y + b.y + c.y) < 3e-4f) down++;
                    }
                    if (down >= 10) closedBase++;
                }
            }
        }
        result.Log("bolos {0}: collider convexo {1}, cápsulas {2}, malla con base {3}. Leer la consola en ~3 s.", pins, hull, capsule, closedBase);
        int p = pins, h = hull, c2 = capsule, cb = closedBase;
        start = EditorApplication.timeSinceStartup;
        EditorApplication.CallbackFunction tick = null;
        tick = () =>
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= tick; return; }
            if (EditorApplication.timeSinceStartup - start < 3.0) return;
            EditorApplication.update -= tick;
            int down = 0;
            foreach (var g in groups) down += g.Down;
            bool ok = p == 12 && h == 12 && c2 == 0 && cb == 12 && down == 0;
            Debug.Log($"[bolos14] {(ok ? "OK" : "FALLA")}: bolos {p}/12, convexos {h}/12, cápsulas {c2} (0), malla con base {cb}/12, caídos solos a los 3 s {down} (0)");
        };
        EditorApplication.update += tick;
    }
}

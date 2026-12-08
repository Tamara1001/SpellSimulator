using UnityEngine;
using UnityEditor;
using SpellSimulator.Reactions;

// follaje-reacciona (en PLAY, después de instalar y regenerar el mapa): toma la copa de árbol más cercana a la cámara, le aplica 3 s de
// viento fuerte y 10 s más hasta pelarla del todo (sin hechizos, con FoliageBurn.NoteWind + TickAll), y dice cuánto se raleó, si apagó
// sus renderers y cuántas hojitas salieron. Al final la deja entera de nuevo (como el reinicio del mundo). Sin reflexión ni rutas absolutas.
internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        if (!Application.isPlaying) { result.Log("Correr en Play."); return; }
        int crowns = 0, bushes = 0;
        FoliageBurn best = null;
        Vector3 eye = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
        float bestDist = float.MaxValue;
        foreach (var f in FoliageBurn.All)
        {
            if (f == null) continue;
            if (!f.ThinsWithElements) { bushes++; continue; }
            crowns++;
            float d = (f.transform.position - eye).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = f; }
        }
        result.Log($"Follaje activo: {crowns} copas de árbol y {bushes} arbustos.");
        if (best == null) { result.Log("No hay copas de árbol con FoliageBurn (¿se regeneró el mapa con FlammableSetup?)."); return; }
        var renderers = best.GetComponentsInChildren<Renderer>(true);
        int leavesBefore = LeafBurst.AliveCount;
        float dt = 1f / MagicWorld.TickRate;
        for (int i = 0; i < 45; i++) { best.NoteWind(1f, Vector3.right); FoliageBurn.TickAll(dt); }
        result.Log($"{best.name} a {Mathf.Sqrt(bestDist):F1} m: tras 3 s de viento raleo {best.Thinning:F2} (se espera ~0,66), hojitas vivas {LeafBurst.AliveCount} (antes {leavesBefore}).");
        for (int i = 0; i < 150; i++) { best.NoteWind(1f, Vector3.right); FoliageBurn.TickAll(dt); }
        int on = 0, leaf = 0;
        foreach (var r in renderers) if (r.name.StartsWith("Leaf")) { leaf++; if (r.enabled) on++; }
        result.Log($"Con más viento: raleo {best.Thinning:F2} (tope del viento {FoliageReactionMath.WindMaxThin:F2}), pelada={best.Bare}, renderers de hojas prendidos {on}/{leaf}.");
        var world = Object.FindFirstObjectByType<MagicWorld>();
        if (world != null) { world.ResetWorld(); result.Log($"Reinicio del mundo: raleo {best.Thinning:F2} (se espera 0)."); }
        else result.Log("Sin MagicWorld: no se reinició.");
    }
}

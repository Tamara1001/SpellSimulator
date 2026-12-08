using UnityEngine;
using UnityEditor;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.EditorTools;
using SpellSimulator.Output;
using SpellSimulator.World.Ambient;
using SpellSimulator.World.Map;

// Ambiente 6, en Play (PC, ~8 s despues de entrar). Se corre TRES veces seguidas: ~0,5 s entre la 1ra y la 2da, ~4 s entre
// la 2da y la 3ra (el paso va en SessionState). Lanza un hechizo de viento a un papel del Archivo y a uno del bazar y saca
// antes / con el viento / despues. Compila tambien antes de instalar (sale "antes_": los papeles todavia son decorado).
//   1ra: fotos 1_quieto, mueve dos lienzos de la escena frente a los papeles y lanza viento desde cada uno.
//   2da: fotos 2_viento (y el log dice cuanto se corrieron y si los del Archivo se soltaron).
//   3ra: fotos 3_despues (los del bazar vuelven solos; los del Archivo quedan donde cayeron hasta el reinicio).
// Todo lo que mueve es de Play: se deshace al salir. Capturas en Logs/ambiente6/papeles/.
internal class CommandScript : IRunCommand
{
    const string StepKey = "amb6_papers_step", StageKey = "amb6_papers_stage";
    static readonly Vector3 ArchiveSpot = new Vector3(3.4f, 0f, 2.9f), BazaarSpot = new Vector3(-2.5f, 0f, -16.5f);

    public void Execute(ExecutionResult result)
    {
        if (!EditorApplication.isPlaying) { result.LogError("correr en Play"); return; }
        string dir = "Logs/ambiente6/papeles/";
        System.IO.Directory.CreateDirectory(dir);
        var floaters = AmbientFloaters.Current;
        if (floaters != null) floaters.ForceVisible = true;

        Vector3 c = new Vector3(ValleyShape.ArchiveCenter.x, 0f, ValleyShape.ArchiveCenter.y);
        Transform archive = Find(c + ArchiveSpot, true), bazaar = Find(c + BazaarSpot, false);
        if (archive == null || bazaar == null) { result.LogError("no encuentro los papeles (archivo " + (archive != null) + ", bazar " + (bazaar != null) + ")"); return; }
        // Ambiente 11: desde el spawn (40 m del Archivo, PaperRange 40) los papeles del bazar estan ocultos (inactivos) y
        // ForceVisible recien los prende en el proximo Update de AmbientFloaters; se prenden aca para la foto de este paso.
        if (!bazaar.gameObject.activeSelf) bazaar.gameObject.SetActive(true);
        string stage = SessionState.GetString(StageKey, "");
        int step = SessionState.GetInt(StepKey, 0);
        if (step == 0) stage = archive.name.StartsWith("ArchivePaper_") ? "despues_" : "antes_";

        Vector3 aT = archive.position, bT = bazaar.position;
        string[] names = { "1_quieto", "2_viento", "3_despues" };
        HarnessCapture.Capture($"{dir}{stage}archivo_{names[step]}.png", aT + new Vector3(2.4f, 0.5f, -1.6f), aT, 1280, 960, 75f);
        HarnessCapture.Capture($"{dir}{stage}bazar_{names[step]}.png", bT + new Vector3(-2.4f, 0.3f, 1.8f), bT, 1280, 960, 75f);
        var log = new System.Text.StringBuilder($"{stage}paso {step + 1}/3: archivo {archive.name} en {aT}, bazar en {bT}");
        Describe(log, archive);

        if (step == 0)
        {
            int cast = 0;
            var canvases = Object.FindObjectsByType<DrawingCanvas>(FindObjectsSortMode.None);
            foreach (var target in new[] { aT, bT })
            {
                DrawingCanvas canvas = null;
                for (int i = 0; i < canvases.Length && canvas == null; i++)
                    if (canvases[i] != null && !SpellSimulator.Player.PlayerHeld.IsAttachedToAnyPlayer(canvases[i].transform)) { canvas = canvases[i]; canvases[i] = null; }
                if (canvas == null) { log.Append(" | sin lienzo libre"); break; }
                if (canvas.TryGetComponent(out Rigidbody crb)) crb.isKinematic = true;
                Vector3 from = target + (target == aT ? new Vector3(0f, 0f, -1.1f) : new Vector3(0f, 0f, 1.1f));
                canvas.transform.SetPositionAndRotation(from, Quaternion.LookRotation(target - from, Vector3.up));
                int before = MagicField.Active.Count;
                HarnessSeals.Draw(canvas, "wind-directs-air", ("column", 270f), ("column", 90f));
                var spell = Object.FindFirstObjectByType<SpellCaster>().Cast(canvas);
                cast++;
                log.Append(" | viento desde ").Append(canvas.name).Append(" (").Append(spell.element).Append(")");
                if (MagicField.Active.Count > before)
                {
                    var f = MagicField.Active[MagicField.Active.Count - 1];
                    log.Append(", eje·papel ").Append(Vector3.Dot(f.MainDirection, (target - from).normalized).ToString("0.00"))
                       .Append(", exposicion ").Append(f.ExposureAt(target).ToString("0.00"));
                }
            }
            SessionState.SetString(StageKey, stage);
            SessionState.SetInt(StepKey, 1);
        }
        else if (step == 1) SessionState.SetInt(StepKey, 2);
        else
        {
            SessionState.EraseInt(StepKey);
            SessionState.EraseString(StageKey);
            if (floaters != null) floaters.ForceVisible = false;
        }

        // Cuanto corrio el viento a los papeles de decorado (sin reflexion: el MCP de la PC1 la rechaza).
        log.Append(" | decorado corrido ").Append(floaters != null ? floaters.LargestOffset.ToString("0.00") + " m" : "(sin AmbientFloaters)");
        result.Log(log.ToString());
    }

    /// <summary>El papel mas cercano a <paramref name="spot"/> (en xz): un ArchivePaper_* (real) o un AmbientPaper (decorado).</summary>
    static Transform Find(Vector3 spot, bool allowReal)
    {
        Transform best = null;
        float bestD = 4f;
        // Incluye los inactivos: AmbientFloaters apaga los papeles del bazar con el jugador a 40 m o mas del Archivo.
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            bool real = t.name.StartsWith("ArchivePaper_"), decor = t.name == "AmbientPaper";
            if (!(decor || (real && allowReal))) continue;
            float d = new Vector2(t.position.x - spot.x, t.position.z - spot.z).magnitude;
            if (d < bestD) { bestD = d; best = t; }
        }
        return best;
    }

    static void Describe(System.Text.StringBuilder log, Transform t)
    {
        var rb = t.GetComponent<Rigidbody>();
        if (rb == null) { log.Append(" (decorado)"); return; }
        bool pinned = rb.isKinematic && t.GetComponent<SpellSimulator.World.PinnedBody>() != null;
        log.Append(pinned ? " (flotando)" : $" (suelto, v {rb.linearVelocity.magnitude:0.00} m/s)");
    }
}

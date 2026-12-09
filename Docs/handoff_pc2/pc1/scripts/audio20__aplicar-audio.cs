using UnityEditor;
using UnityEngine;
using SpellSimulator.Audio;
using SpellSimulator.EditorTools;

// audio20, en Edit (sin Play), despues de instalar y compilar: reimporta los OST (AudioImportRules ya los pone en streaming, estereo, sin
// precarga: no se cargan enteros en memoria en el Quest) y rearma Data/AudioLibrary.asset con AudioSetup.BuildLibrary (musica = OST, cues
// nuevos, prioridades). No toca la escena. Sin reflexion, rutas relativas.
internal class CommandScript : IRunCommand
{
    public void Execute(ExecutionResult result)
    {
        if (EditorApplication.isPlaying) { result.LogError("correr en Edit, no en Play"); return; }
        string streams = "";
        foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioSetup.Music }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is AudioImporter importer)
                streams += $"{System.IO.Path.GetFileName(path)}={importer.defaultSampleSettings.loadType} ";
        }
        var lib = AudioSetup.BuildLibrary();
        var music = lib.Get("music");
        string names = "";
        if (music != null) foreach (var c in music.clips) names += (names.Length > 0 ? ", " : "") + (c != null ? c.name : "null");
        int empty = 0;
        string emptyIds = "";
        foreach (var cue in lib.cues) if (cue.clips == null || cue.clips.Length == 0) { empty++; emptyIds += cue.id + " "; }
        result.Log($"OST: {streams}| cues: {lib.cues.Count} | musica: [{names}] | cues sin clips: {empty} {emptyIds}(tiene que ser 0)");
    }
}

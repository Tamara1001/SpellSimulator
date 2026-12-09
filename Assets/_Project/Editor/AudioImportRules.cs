using UnityEditor;
using UnityEngine;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Importacion de audio del proyecto (Assets/_Project/Audio): Vorbis. La musica (nombre con «music» o carpeta Audio/Music) va en streaming y
    /// conserva el estereo; los loops, comprimidos en memoria; los efectos cortos, descomprimidos al cargar y PRECARGADOS con la escena
    /// (auditoria opt-assets H3: sin precarga, el primer Play de cada efecto cargaba y descomprimia en el hilo principal y daba un tiron).
    /// Pensado para Quest. Tras cambiar estas reglas: menu SpellSimulator/Optimizacion/Reimportar audio.
    /// </summary>
    public class AudioImportRules : AssetPostprocessor
    {
        public const string AudioFolder = "Assets/_Project/Audio";

        /// <summary>Tipo de clip segun su ruta (logica pura, sin Unity): decide carga, calidad y precarga.</summary>
        public enum ClipKind { Effect, Loop, Music }

        public static ClipKind KindOf(string assetPath)
        {
            string path = assetPath.Replace('\\', '/');
            string name = System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
            if (name.Contains("music") || path.Contains("/_Project/Audio/Music/")) return ClipKind.Music;
            if (name.Contains("loop")) return ClipKind.Loop;
            return ClipKind.Effect;
        }

        /// <summary>Fondo de ambiente en 2D (nombre con «_bed»): estereo, como la musica (logica pura).</summary>
        public static bool IsStereoBed(string assetPath) =>
            System.IO.Path.GetFileNameWithoutExtension(assetPath.Replace('\\', '/')).ToLowerInvariant().Contains("_bed");

        private void OnPreprocessAudio()
        {
            if (!assetPath.Replace('\\', '/').Contains("/_Project/Audio/")) return;
            var importer = (AudioImporter)assetImporter;
            ClipKind kind = KindOf(assetPath);
            // La musica conserva el estereo; ambiente y efectos se espacializan en 3D y van en mono.
            // audio21: un fondo de ambiente 2D («_bed», el bosque) tambien conserva el estereo: no se espacializa.
            importer.forceToMono = kind != ClipKind.Music && !IsStereoBed(assetPath);
            importer.loadInBackground = kind == ClipKind.Music;
            var settings = importer.defaultSampleSettings;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            switch (kind)
            {
                case ClipKind.Music:
                    settings.loadType = AudioClipLoadType.Streaming;
                    settings.quality = 0.5f;
                    settings.preloadAudioData = false;   // streaming: no se carga entero
                    break;
                case ClipKind.Loop:
                    settings.loadType = AudioClipLoadType.CompressedInMemory;
                    settings.quality = 0.5f;
                    settings.preloadAudioData = true;
                    break;
                default:
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    settings.quality = 0.7f;
                    settings.preloadAudioData = true;    // se descomprime con la escena, no en el primer Play
                    break;
            }
            importer.defaultSampleSettings = settings;
        }

        /// <summary>Vuelve a importar todo Assets/_Project/Audio para que tome las reglas de arriba (los .meta no se editan a mano).</summary>
        [MenuItem("SpellSimulator/Optimizacion/Reimportar audio")]
        public static void ReimportAll()
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioFolder });
            int preloaded = 0, streaming = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in guids)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            foreach (string guid in guids)
            {
                if (!(AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) is AudioImporter ai)) continue;
                var s = ai.defaultSampleSettings;
                if (s.preloadAudioData) preloaded++;
                if (s.loadType == AudioClipLoadType.Streaming) streaming++;
            }
            Debug.Log($"[opt-assets] audio reimportado: {guids.Length} clips, {preloaded} precargados, {streaming} en streaming.");
        }
    }
}

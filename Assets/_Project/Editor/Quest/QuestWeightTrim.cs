using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SpellSimulator.EditorTools.Quest
{
    /// <summary>
    /// Recorta el peso del build de Quest con overrides de importación para Android (KI-166, tanda quest-peso). No toca los
    /// <c>.meta</c> a mano: usa TextureImporter y AudioImporter. Es idempotente: solo cambia (y reimporta) lo que no está ya
    /// como dice la regla. Deja <c>Logs/quest-peso.txt</c> con lo que cambió y el peso estimado antes y después, en el formato
    /// de Android y sin comprimir dentro del APK. Solo toca <c>Assets/_Project</c>: Samples y TextMesh Pro quedan como están
    /// (CLAUDE.md) y entran al build solo si algo los usa.
    /// <para>Texturas: ASTC con tamaño máximo por uso (nunca agranda). El suelo y el follaje se ven de lejos (1024), las VFX son
    /// chicas en pantalla (512), la UI y el grimorio se leen de cerca (2048; ASTC 6x6, el mismo bloque que hoy: 4x4 pesaría 2,25 veces más) y las normales van en 5x5.</para>
    /// <para>Audio: ya está todo en Vorbis (0,5 a 0,7). La música y los loops de más de 8 s pasan a Streaming (q 0,5; no se
    /// descomprimen enteros en la memoria del visor) y los efectos cortos quedan en Vorbis 0,6 con Decompress On Load.</para>
    /// </summary>
    public static class QuestWeightTrim
    {
        private const string Root = "Assets/_Project/";
        private const string Platform = "Android";
        private static readonly string LogPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "quest-peso.txt"));

        private struct TexRule
        {
            public int MaxSize;
            public TextureImporterFormat Format;
            public string Why;
        }

        [MenuItem("SpellSimulator/Quest/Recortar peso")]
        public static void Apply() => Run(true);

        [MenuItem("SpellSimulator/Quest/Recortar peso (solo estimar)")]
        public static void Estimate() => Run(false);

        /// <summary>Regla de una textura según su carpeta y tipo (lógica pura sobre la ruta).</summary>
        private static TexRule RuleFor(string path, TextureImporterType type)
        {
            string p = path.Replace('\\', '/');
            // Opt-assets H8: los sprites chicos de la UI Toolkit (UI/Sprites, 18 a 128 px, 9-slice) quedan sin comprimir: comprimidos salen del
            // atlas dinamico de la UI (mas draw calls en el HUD) y los bloques ASTC ensucian los bordes del 9-slice, para ahorrar menos de 0,2 MB.
            // Los logos ya tienen su override propio (ASTC 4x4) y no se bajan a 6x6.
            if (p.Contains("/_Project/UI/Sprites/") || p.Contains("/Resources/UI/logo_")) return new TexRule { MaxSize = 0, Why = "sin tocar" };
            // El circulo magico del cast se ve grande en pantalla: 1024 como hoy (el resto de las VFX va a 512).
            if (p.EndsWith("/Art/VFX/vfx_magic_circle.png")) return new TexRule { MaxSize = 1024, Format = TextureImporterFormat.ASTC_6x6, Why = "vfx grande" };
            // El mapa de la torre lleva el dibujo y los nombres pintados (MapTowerMap.TexturePath): a 1024 no se leen en el visor.
            if (p.Contains("/Art/Textures/Map/")) return new TexRule { MaxSize = 4096, Format = TextureImporterFormat.ASTC_6x6, Why = "mapa con texto" };
            if (type == TextureImporterType.NormalMap) return new TexRule { MaxSize = 1024, Format = TextureImporterFormat.ASTC_5x5, Why = "normal" };
            if (p.Contains("/Art/Textures/Ground/") || p.Contains("/Art/Textures/Foliage/"))
                return new TexRule { MaxSize = 1024, Format = TextureImporterFormat.ASTC_6x6, Why = "suelo/follaje" };
            if (p.Contains("/Art/VFX/") || p.Contains("/Resources/VFX/"))
                return new TexRule { MaxSize = 512, Format = TextureImporterFormat.ASTC_6x6, Why = "vfx" };
            if (p.Contains("/Art/Avatars/"))
                return new TexRule { MaxSize = 512, Format = TextureImporterFormat.ASTC_6x6, Why = "avatar" };
            if (p.Contains("/UI/") || p.Contains("/Art/Icons/") || p.Contains("/Art/Grimoire/") || type == TextureImporterType.Sprite)
                return new TexRule { MaxSize = 2048, Format = TextureImporterFormat.ASTC_6x6, Why = "ui/grimorio" };
            return new TexRule { MaxSize = 1024, Format = TextureImporterFormat.ASTC_6x6, Why = "general" };
        }

        private static void Run(bool apply)
        {
            var log = new StringBuilder();
            log.AppendLine($"[quest-peso] {(apply ? "APLICAR" : "SOLO ESTIMAR")} {System.DateTime.Now:yyyy-MM-dd HH:mm}");
            log.AppendLine("Estimaciones: datos de Android sin comprimir dentro del APK (el zip del APK los achica un poco más).");
            log.AppendLine();

            var changedTex = new List<string>();
            var changedAudio = new List<string>();
            long texBefore = 0, texAfter = 0, audBefore = 0, audAfter = 0;
            var texLines = new List<(long saved, string line)>();
            var audLines = new List<(long saved, string line)>();

            if (apply) AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!path.StartsWith(Root) || !(AssetImporter.GetAtPath(path) is TextureImporter ti)) continue;
                    ti.GetSourceTextureWidthAndHeight(out int w, out int h);
                    if (w <= 0 || h <= 0) continue;

                    var cur = ti.GetPlatformTextureSettings(Platform);
                    int curMax = cur.overridden ? cur.maxTextureSize : ti.maxTextureSize;
                    TextureImporterFormat curFmt = cur.overridden ? cur.format : TextureImporterFormat.Automatic;
                    bool uncompressed = ti.textureCompression == TextureImporterCompression.Uncompressed && !cur.overridden;
                    long before = TexBytes(w, h, curMax, curFmt, uncompressed, ti.mipmapEnabled);

                    TexRule rule = RuleFor(path, ti.textureType);
                    if (rule.MaxSize <= 0) { texBefore += before; texAfter += before; continue; }   // regla «sin tocar» (H8)
                    int max = Mathf.Min(rule.MaxSize, Mathf.Max(32, Mathf.Min(curMax, NextPow2(Mathf.Max(w, h)))));
                    long after = TexBytes(w, h, max, rule.Format, false, ti.mipmapEnabled);
                    bool same = cur.overridden && cur.maxTextureSize == max && cur.format == rule.Format;
                    if (same) after = before;
                    texBefore += before;
                    texAfter += after;
                    if (same) continue;

                    texLines.Add((before - after, $"{Mb(before),7:0.00} -> {Mb(after),6:0.00} MB  {w}x{h} {curMax}/{curFmt} -> {max}/{rule.Format} ({rule.Why})  {path}"));
                    changedTex.Add(path);
                    if (!apply) continue;
                    cur.name = Platform;
                    cur.overridden = true;
                    cur.maxTextureSize = max;
                    cur.format = rule.Format;
                    cur.compressionQuality = 50;
                    ti.SetPlatformTextureSettings(cur);
                    ti.SaveAndReimport();
                }

                foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (!path.StartsWith(Root) || !(AssetImporter.GetAtPath(path) is AudioImporter ai)) continue;
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (clip == null) continue;
                    float len = clip.length;
                    int ch = Mathf.Max(1, ai.forceToMono ? 1 : clip.channels);

                    bool had = ai.ContainsSampleSettingsOverride(Platform);
                    AudioImporterSampleSettings cur = had ? ai.GetOverrideSampleSettings(Platform) : ai.defaultSampleSettings;
                    long before = AudioBytes(len, ch, clip.frequency, cur);

                    bool longClip = len > 8f;
                    var want = cur;
                    want.compressionFormat = AudioCompressionFormat.Vorbis;
                    want.quality = longClip ? 0.5f : Mathf.Min(cur.compressionFormat == AudioCompressionFormat.Vorbis ? cur.quality : 1f, 0.6f);
                    want.loadType = longClip ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
                    want.sampleRateSetting = AudioSampleRateSetting.OptimizeSampleRate;
                    want.preloadAudioData = !longClip;   // opt-assets H3: los efectos cortos se precargan con la escena, igual que en AudioImportRules
                    long after = AudioBytes(len, ch, clip.frequency, want);

                    bool same = had && cur.compressionFormat == want.compressionFormat && Mathf.Approximately(cur.quality, want.quality)
                                && cur.loadType == want.loadType && cur.sampleRateSetting == want.sampleRateSetting
                                && cur.preloadAudioData == want.preloadAudioData;
                    if (same) after = before;
                    audBefore += before;
                    audAfter += after;
                    if (same) continue;

                    audLines.Add((before - after, $"{Mb(before),7:0.00} -> {Mb(after),6:0.00} MB  {len:0.0}s {cur.compressionFormat}/{cur.quality:0.00}/{cur.loadType} -> Vorbis/{want.quality:0.00}/{want.loadType}  {path}"));
                    changedAudio.Add(path);
                    if (!apply) continue;
                    ai.SetOverrideSampleSettings(Platform, want);
                    ai.SaveAndReimport();
                }
            }
            finally
            {
                if (apply) AssetDatabase.StopAssetEditing();
            }

            long meshBytes = 0;
            int meshes = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/_Project/Art/Generated" }))
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetDatabase.GUIDToAssetPath(guid));
                if (mesh == null) continue;
                meshes++;
                long stride = 0;
                for (int s = 0; s < mesh.vertexBufferCount; s++) stride += mesh.GetVertexBufferStride(s);
                meshBytes += mesh.vertexCount * stride + (long)mesh.GetIndexCount(0) * (mesh.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16 ? 2 : 4);
            }

            log.AppendLine($"TEXTURAS ({changedTex.Count} {(apply ? "cambiadas" : "a cambiar")}): {Mb(texBefore):0.0} MB -> {Mb(texAfter):0.0} MB");
            texLines.Sort((a, b) => b.saved.CompareTo(a.saved));
            foreach (var l in texLines) log.AppendLine("  " + l.line);
            log.AppendLine();
            log.AppendLine($"AUDIO ({changedAudio.Count} {(apply ? "cambiados" : "a cambiar")}): {Mb(audBefore):0.0} MB -> {Mb(audAfter):0.0} MB (Vorbis estimado por calidad)");
            audLines.Sort((a, b) => b.saved.CompareTo(a.saved));
            foreach (var l in audLines) log.AppendLine("  " + l.line);
            log.AppendLine();
            log.AppendLine($"MALLAS de Art/Generated (sin cambios; llevan colores por vértice): {meshes} mallas, ~{Mb(meshBytes):0.0} MB de vértices e índices (solo las que use la escena entran al build).");
            log.AppendLine();
            log.AppendLine($"TOTAL texturas + audio: {Mb(texBefore + audBefore):0.0} MB -> {Mb(texAfter + audAfter):0.0} MB");
            log.AppendLine("Ojo: «tamano» de Logs/build-quest.txt es BuildReport.totalSize, no el archivo APK (KI-166: con tamano=1721 el APK medía 86,6 MB). Ver la línea «apk=» y Logs/build-size.txt.");

            Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
            File.WriteAllText(LogPath, log.ToString());
            Debug.Log($"[quest-peso] {(apply ? "aplicado" : "estimado")}: {changedTex.Count} texturas, {changedAudio.Count} audios. Texturas {Mb(texBefore):0.0} -> {Mb(texAfter):0.0} MB, audio {Mb(audBefore):0.0} -> {Mb(audAfter):0.0} MB. Detalle en Logs/quest-peso.txt");
        }

        private static int NextPow2(int v)
        {
            int p = 1;
            while (p < v) p <<= 1;
            return p;
        }

        /// <summary>Bytes de una textura en Android: lado mayor recortado a max, formato y mipmaps (+1/3).</summary>
        private static long TexBytes(int w, int h, int max, TextureImporterFormat fmt, bool uncompressed, bool mips)
        {
            float k = Mathf.Min(1f, max / (float)Mathf.Max(w, h));
            double px = (double)Mathf.Max(1, Mathf.RoundToInt(w * k)) * Mathf.Max(1, Mathf.RoundToInt(h * k));
            double bpp = uncompressed ? 32 : Bpp(fmt);
            return (long)(px * bpp / 8.0 * (mips ? 4.0 / 3.0 : 1.0));
        }

        /// <summary>Bits por píxel. «Automatic» en Android con ASTC (ProjectSettings: m_BuildTargetDefaultTextureCompressionFormat 3) es ASTC 6x6.</summary>
        private static double Bpp(TextureImporterFormat f)
        {
            switch (f)
            {
                case TextureImporterFormat.ASTC_4x4: return 8.0;
                case TextureImporterFormat.ASTC_5x5: return 128.0 / 25.0;
                case TextureImporterFormat.ASTC_6x6: return 128.0 / 36.0;
                case TextureImporterFormat.ASTC_8x8: return 2.0;
                case TextureImporterFormat.ASTC_10x10: return 1.28;
                case TextureImporterFormat.ASTC_12x12: return 128.0 / 144.0;
                case TextureImporterFormat.RGBA32: return 32;
                case TextureImporterFormat.RGB24: return 24;
                case TextureImporterFormat.ETC2_RGBA8: return 8;
                case TextureImporterFormat.ETC2_RGB4: return 4;
                case TextureImporterFormat.Automatic: return 128.0 / 36.0;
                default: return 8;
            }
        }

        /// <summary>Bytes de audio en el build: PCM exacto, ADPCM ~3,5:1 y Vorbis por calidad (~64 a ~256 kbit/s por canal a 44,1 kHz).</summary>
        private static long AudioBytes(float seconds, int channels, int frequency, AudioImporterSampleSettings s)
        {
            double pcm = seconds * channels * frequency * 2.0;
            switch (s.compressionFormat)
            {
                case AudioCompressionFormat.PCM: return (long)pcm;
                case AudioCompressionFormat.ADPCM: return (long)(pcm / 3.5);
                case AudioCompressionFormat.Vorbis:
                    double kbps = 64 + 192 * Mathf.Clamp01(s.quality);
                    return (long)(seconds * channels * kbps * 1000.0 / 8.0);
                default: return (long)(pcm / 8.0);
            }
        }

        private static double Mb(long bytes) => bytes / (1024.0 * 1024.0);
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Trailer;

namespace SpellSimulator.EditorTools.Trailer
{
    /// <summary>Montaje del trailer (<c>Data/Trailer/edit.json</c>): orden, cortes, fundidos y música.</summary>
    [Serializable]
    public sealed class TrailerEdit
    {
        /// <summary>Música de fondo, relativa a la raíz del proyecto (vacío = sin música). Tiene que ser libre de derechos.</summary>
        public string music = "";
        /// <summary>Volumen de la música (0..1) y del sonido del juego debajo.</summary>
        public float musicVolume = 0.8f;
        public float gameVolume = 0.6f;
        /// <summary>Fundido a negro al entrar y salir de cada clip (s).</summary>
        public float fade = 0.4f;
        /// <summary>Ancho de salida (alto = 16:9).</summary>
        public int width = 1920;
        /// <summary>Clips en orden. Vacío = todas las tomas de shots.json, enteras.</summary>
        public TrailerEditClip[] clips = new TrailerEditClip[0];
    }

    [Serializable]
    public sealed class TrailerEditClip
    {
        public string id = "";
        /// <summary>Corte: desde y hasta (s dentro del clip; hasta 0 = el final).</summary>
        public float from;
        public float to;
        /// <summary>Fundido de este clip (s); negativo = el de la edición. Corto (0,05) en la parte rápida: corte seco sin chasquido.</summary>
        public float fade = -1f;
    }

    /// <summary>
    /// Arma <c>trailer.mp4</c> con ffmpeg a partir de los clips grabados (Docs/TRAILER_PLAN.md, parte 6). Lo llama
    /// <see cref="TrailerRecorder"/> al terminar «Grabar todo»; también hay un menú para rearmar el último borrador sin regrabar.
    /// ffmpeg corre aparte (no traba el Editor); el resultado se agrega a <c>Logs/trailer.txt</c>.
    /// </summary>
    [InitializeOnLoad]
    public static class TrailerMontage
    {
        public const string EditPath = "Assets/_Project/Data/Trailer/edit.json";
        private static readonly string ProjectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        static TrailerMontage()
        {
            TrailerRecorder.Finished += dir => Build(dir);
        }

        [MenuItem("SpellSimulator/Trailer/Armar borrador (clips del commit actual)")]
        public static void BuildMenu() =>
            Build(Path.Combine(ProjectRoot, "Recordings", "Trailer", TrailerMath.SafeName(TrailerRecorder.GitCommit())));

        /// <summary>Arranca ffmpeg sobre los clips de <paramref name="dir"/>. Devuelve false si no se pudo (sin ffmpeg o sin clips).</summary>
        public static bool Build(string dir)
        {
            TrailerEdit edit = LoadEdit();
            var clips = new List<TrailerEditClip>(edit.clips ?? new TrailerEditClip[0]);
            if (clips.Count == 0)
                foreach (var s in TrailerRecorder.LoadShots().shots) if (s != null) clips.Add(new TrailerEditClip { id = s.id });
            var inputs = new List<(string path, float from, float to)>();
            var fades = new List<float>();
            foreach (var c in clips)
            {
                string path = Path.Combine(dir, TrailerMath.SafeName(c.id) + ".mp4");
                if (!File.Exists(path)) { Log($"MONTAJE: falta {Path.GetFileName(path)} (se saltea)"); continue; }
                float to = c.to > 0f ? c.to : Duration(path);
                if (to <= c.from) { Log($"MONTAJE: corte vacío en {c.id} (se saltea)"); continue; }
                inputs.Add((path, c.from, to));
                fades.Add(c.fade);
            }
            if (inputs.Count == 0) { Log("MONTAJE FAIL: no hay clips en " + dir); return false; }
            string ffmpeg = FindTool("ffmpeg");
            if (ffmpeg == null) { Log("MONTAJE FAIL: no se encontró ffmpeg (instalarlo con «winget install Gyan.FFmpeg»)"); return false; }
            string music = string.IsNullOrEmpty(edit.music) ? null : Path.Combine(ProjectRoot, edit.music);
            if (music != null && !File.Exists(music)) { Log("MONTAJE: no está la música " + edit.music + " (sigue sin música)"); music = null; }
            string output = Path.Combine(dir, "trailer.mp4");
            string args = BuildArgs(inputs, music, edit, output, fades);
            File.WriteAllText(Path.Combine(dir, "montaje-ffmpeg.txt"), ffmpeg + " " + args);
            try
            {
                var info = new System.Diagnostics.ProcessStartInfo(ffmpeg, args)
                {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, WorkingDirectory = dir,
                };
                var p = new System.Diagnostics.Process { StartInfo = info, EnableRaisingEvents = true };
                var err = new StringBuilder();
                p.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (err) { err.AppendLine(e.Data); } };
                p.Exited += (_, __) =>
                {
                    int code = p.ExitCode;
                    string tail;
                    lock (err) { tail = Tail(err.ToString(), 6); }
                    File.WriteAllText(Path.Combine(dir, "montaje-ffmpeg.log"), err.ToString());
                    Log(code == 0 ? $"MONTAJE OK {output} ({inputs.Count} clips)" : $"MONTAJE FAIL ffmpeg salió con {code}: {tail}");
                };
                p.Start();
                p.BeginErrorReadLine();
                Log($"MONTAJE: ffmpeg arrancó con {inputs.Count} clips -> {output}");
                return true;
            }
            catch (Exception e)
            {
                Log("MONTAJE FAIL: " + e.Message);
                return false;
            }
        }

        /// <summary>
        /// Argumentos de ffmpeg: cada clip recortado, escalado a 16:9, con fundido de entrada y salida (imagen y sonido), todo concatenado;
        /// si hay música, va debajo en bucle, recortada al largo total y con fundido al final. Puro (lo prueban los tests).
        /// </summary>
        /// <summary>Fundido de imagen más corto que esto no se aplica (corte seco).</summary>
        public const float MinVideoFade = 0.1f;

        public static string BuildArgs(IReadOnlyList<(string path, float from, float to)> clips, string music, TrailerEdit edit, string output,
            IReadOnlyList<float> fades = null)
        {
            var ci = CultureInfo.InvariantCulture;
            int w = Mathf.Max(320, edit.width) / 2 * 2, h = w * 9 / 16 / 2 * 2;
            float fade = Mathf.Max(0f, edit.fade);
            var sb = new StringBuilder("-y -hide_banner -loglevel error ");
            foreach (var c in clips) sb.Append("-i \"").Append(c.path).Append("\" ");
            if (music != null) sb.Append("-stream_loop -1 -i \"").Append(music).Append("\" ");
            sb.Append("-filter_complex \"");
            float total = 0f;
            for (int i = 0; i < clips.Count; i++)
            {
                float own = fades != null && i < fades.Count && fades[i] >= 0f ? fades[i] : fade;
                float len = clips[i].to - clips[i].from, f = Mathf.Min(own, len * 0.25f);
                string from = clips[i].from.ToString("0.###", ci), to = clips[i].to.ToString("0.###", ci);
                string fo = (len - f).ToString("0.###", ci), fs = f.ToString("0.###", ci);
                sb.Append($"[{i}:v]trim={from}:{to},setpts=PTS-STARTPTS,scale={w}:{h}:force_original_aspect_ratio=decrease,pad={w}:{h}:(ow-iw)/2:(oh-ih)/2,setsar=1,fps=60");
                // un fundido de imagen de menos de 0,1 s es un parpadeo negro en el corte: los cortes secos solo suavizan el sonido
                if (f >= MinVideoFade) sb.Append($",fade=t=in:st=0:d={fs},fade=t=out:st={fo}:d={fs}");
                sb.Append($"[v{i}];");
                sb.Append($"[{i}:a]atrim={from}:{to},asetpts=PTS-STARTPTS,aresample=48000");
                if (f > 0f) sb.Append($",afade=t=in:st=0:d={fs},afade=t=out:st={fo}:d={fs}");
                sb.Append($"[a{i}];");
                total += len;
            }
            for (int i = 0; i < clips.Count; i++) sb.Append($"[v{i}][a{i}]");
            sb.Append($"concat=n={clips.Count}:v=1:a=1[v][game]");
            string totalS = total.ToString("0.###", ci);
            if (music != null)
            {
                int m = clips.Count;
                string end = Mathf.Max(0f, total - 1.5f).ToString("0.###", ci);
                sb.Append($";[game]volume={edit.gameVolume.ToString("0.##", ci)}[g];");
                sb.Append($"[{m}:a]atrim=0:{totalS},asetpts=PTS-STARTPTS,aresample=48000,volume={edit.musicVolume.ToString("0.##", ci)},afade=t=out:st={end}:d=1.5[mus];");
                sb.Append("[g][mus]amix=inputs=2:duration=first:normalize=0[a]\" ");
            }
            else sb.Append($";[game]volume={edit.gameVolume.ToString("0.##", ci)}[a]\" ");
            sb.Append("-map \"[v]\" -map \"[a]\" -c:v libx264 -preset slow -crf 21 -pix_fmt yuv420p -c:a aac -b:a 192k -movflags +faststart ");
            sb.Append('"').Append(output).Append('"');
            return sb.ToString();
        }

        public static TrailerEdit LoadEdit()
        {
            string path = Path.Combine(ProjectRoot, EditPath);
            if (!File.Exists(path)) return new TrailerEdit();
            return JsonUtility.FromJson<TrailerEdit>(File.ReadAllText(path)) ?? new TrailerEdit();
        }

        /// <summary>Duración de un video con ffprobe (0 si no se pudo).</summary>
        private static float Duration(string path)
        {
            string ffprobe = FindTool("ffprobe");
            if (ffprobe == null) return 0f;
            try
            {
                var info = new System.Diagnostics.ProcessStartInfo(ffprobe, $"-v error -show_entries format=duration -of csv=p=0 \"{path}\"")
                {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true,
                };
                using (var p = System.Diagnostics.Process.Start(info))
                {
                    string s = p.StandardOutput.ReadToEnd().Trim();
                    p.WaitForExit(10000);
                    return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float d) ? d : 0f;
                }
            }
            catch (Exception) { return 0f; }
        }

        /// <summary>ffmpeg/ffprobe: variable FFMPEG_DIR, el PATH o la instalación de winget (Gyan.FFmpeg).</summary>
        public static string FindTool(string name)
        {
            string exe = name + ".exe";
            var dirs = new List<string>();
            string env = Environment.GetEnvironmentVariable("FFMPEG_DIR");
            if (!string.IsNullOrEmpty(env)) dirs.Add(env);
            dirs.AddRange((Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator));
            foreach (string d in dirs)
            {
                try { if (!string.IsNullOrEmpty(d) && File.Exists(Path.Combine(d, exe))) return Path.Combine(d, exe); }
                catch (ArgumentException) { }
            }
            string winget = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WinGet", "Packages");
            if (Directory.Exists(winget))
                foreach (string pkg in Directory.GetDirectories(winget, "Gyan.FFmpeg*"))
                    foreach (string f in Directory.GetFiles(pkg, exe, SearchOption.AllDirectories)) return f;
            return null;
        }

        private static string Tail(string s, int lines)
        {
            string[] all = s.Replace("\r", "").Split('\n');
            int start = Mathf.Max(0, all.Length - lines);
            return string.Join(" / ", all, start, all.Length - start).Trim();
        }

        private static void Log(string line)
        {
            try { File.AppendAllText(TrailerRecorder.LogPath, line + "\n"); } catch (IOException) { }
            // Exited llega en otro hilo: Debug.Log es seguro desde ahí
            Debug.Log("[Trailer] " + line);
        }
    }
}

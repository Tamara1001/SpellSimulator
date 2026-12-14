using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;
using SpellSimulator.Trailer;

namespace SpellSimulator.EditorTools.Trailer
{
    /// <summary>
    /// Graba el trailer (Docs/TRAILER_PLAN.md, parte 1): por cada toma de <c>Data/Trailer/shots.json</c> entra a Play, la corre con
    /// <see cref="TrailerDirector"/> y la graba con Unity Recorder a 1920×1080 y 60 fps (o 4K) con tiempo fijo (no se pierden cuadros
    /// aunque la PC no llegue). Los clips van a <c>Recordings/Trailer/&lt;commit&gt;/&lt;id&gt;.mp4</c> y el resultado a
    /// <c>Logs/trailer.txt</c>. Sobrevive a la recarga de dominio al entrar y salir de Play con SessionState, como HarnessPlaySmoke.
    /// </summary>
    [InitializeOnLoad]
    public static class TrailerRecorder
    {
        public const string ShotsPath = "Assets/_Project/Data/Trailer/shots.json";
        public const int FrameRate = 60;
        /// <summary>Cuadros de espera en Play antes de arrancar la toma (que cargue el modelo, la escena y el menú).</summary>
        private const int WarmupFrames = 45;
        /// <summary>Tope de tiempo real por toma (s): si algo se traba, se corta y se sigue.</summary>
        private const float ShotTimeoutSeconds = 240f;

        private const string KeyQueue = "Trailer.Queue";
        private const string KeyIndex = "Trailer.Index";
        private const string KeyOut = "Trailer.Out";
        private const string KeyPhase = "Trailer.Phase";
        private const string KeyWidth = "Trailer.Width";
        private const string KeyLog = "Trailer.Log";
        private const string KeyMontage = "Trailer.Montage";
        private const string KeyInputRec = "Trailer.InputRec";

        public static readonly string ProjectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        public static readonly string LogPath = Path.Combine(ProjectRoot, "Logs", "trailer.txt");

        // estado dentro de un Play (se pierde al salir, a propósito)
        private static int startFrame = -1;
        private static RecorderController controller;
        private static TrailerDirector director;
        private static float shotDeadline;
        private static int recordedFrames;
        private static TrailerShot currentShot;
        private static bool started;
        private static float startedReal;

        /// <summary>Se llama al terminar todas las tomas (lo engancha el montaje). Recibe la carpeta de salida.</summary>
        public static event Action<string> Finished;
        /// <summary>Cada cuadro mientras se graba una entrada (índice desde 0). Lo usa la prueba HarnessTrailerInput.</summary>
        public static event Action<int> RecordingFrame;

        static TrailerRecorder()
        {
            EditorApplication.update += Tick;
        }

        public static bool Busy => !string.IsNullOrEmpty(SessionState.GetString(KeyPhase, ""));

        [MenuItem("SpellSimulator/Trailer/Grabar todo")]
        public static void RecordAllMenu() => RecordAll(1920, true);

        [MenuItem("SpellSimulator/Trailer/Grabar todo (4K)")]
        public static void RecordAll4K() => RecordAll(3840, true);

        [MenuItem("SpellSimulator/Trailer/Grabar toma…")]
        public static void RecordOneMenu() => TrailerShotPicker.Open();

        [MenuItem("SpellSimulator/Trailer/Grabar entrada (PC o VR)…")]
        public static void RecordInputMenu() => TrailerShotPicker.Open(true);

        [MenuItem("SpellSimulator/Trailer/Cancelar grabación")]
        public static void Cancel()
        {
            StopRecorder();
            TrailerInput.Stop();
            TrailerVrInput.Stop();
            Time.captureFramerate = 0;
            SessionState.EraseString(KeyPhase);
            AppendLog("CANCELADO a mano");
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        }

        /// <summary>Graba todas las tomas y (si <paramref name="montage"/>) arma el borrador.</summary>
        public static void RecordAll(int width, bool montage)
        {
            TrailerShotList list = LoadShots();
            var ids = new List<string>();
            foreach (var s in list.shots) if (s != null && !string.IsNullOrEmpty(s.id)) ids.Add(s.id);
            Start(ids, width, montage);
        }

        /// <summary>Graba solo la toma <paramref name="id"/> (sin montaje).</summary>
        public static void RecordShot(string id, int width = 1920) => Start(new List<string> { id }, width, false);

        /// <summary>
        /// Graba la entrada de PC de la toma <paramref name="id"/> (su campo <c>input</c>): entra a Play, arma la toma con la cámara del
        /// jugador y, tras el preroll, guarda teclado y mouse durante los segundos de la toma. No graba video.
        /// </summary>
        public static void RecordInput(string id)
        {
            TrailerShot shot = Find(LoadShots(), id);
            if (shot == null || string.IsNullOrEmpty(shot.input)) { Debug.LogWarning($"[Trailer] La toma {id} no tiene «input»."); return; }
            Start(new List<string> { id }, 1920, false, true);
        }

        private static void Start(List<string> ids, int width, bool montage, bool inputRec = false)
        {
            if (Busy) { Debug.LogWarning("[Trailer] Ya hay una grabación en curso (SpellSimulator/Trailer/Cancelar grabación)."); return; }
            if (ids.Count == 0) { Debug.LogWarning("[Trailer] No hay tomas en " + ShotsPath); return; }
            string outDir = Path.Combine(ProjectRoot, "Recordings", "Trailer", TrailerMath.SafeName(GitCommit()));
            Directory.CreateDirectory(outDir);
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
            SessionState.SetString(KeyQueue, string.Join("\n", ids));
            SessionState.SetInt(KeyIndex, 0);
            SessionState.SetString(KeyOut, outDir);
            SessionState.SetInt(KeyWidth, width);
            SessionState.SetBool(KeyMontage, montage);
            SessionState.SetBool(KeyInputRec, inputRec);
            SessionState.SetString(KeyLog, $"RUNNING {DateTime.Now:yyyy-MM-dd HH:mm} commit {GitCommit()} -> {outDir}\n");
            File.WriteAllText(LogPath, SessionState.GetString(KeyLog, ""));
            SessionState.SetString(KeyPhase, "enter");
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false; // arranca limpio en el próximo tick
            else EnterPlay();
        }

        private static void EnterPlay()
        {
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes(); // sin cartel de guardar escena
            startFrame = -1;
            EditorApplication.isPlaying = true;
        }

        private static void Tick()
        {
            string phase = SessionState.GetString(KeyPhase, "");
            if (string.IsNullOrEmpty(phase)) return;
            string[] queue = SessionState.GetString(KeyQueue, "").Split('\n');
            int index = SessionState.GetInt(KeyIndex, 0);

            if (!EditorApplication.isPlaying)
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
                if (phase == "enter" || phase == "next")
                {
                    if (index >= queue.Length) { Complete(); return; }
                    SessionState.SetString(KeyPhase, "enter");
                    EnterPlay();
                }
                else if (phase == "shot")
                {
                    // se salió de Play a mitad de la toma
                    AppendLog($"FAIL {queue[Math.Min(index, queue.Length - 1)]}: se salió de Play antes de terminar");
                    StopRecorder();
                    SessionState.SetInt(KeyIndex, index + 1);
                    SessionState.SetString(KeyPhase, "next");
                }
                return;
            }

            if (phase == "enter")
            {
                if (startFrame < 0) { startFrame = Time.frameCount; return; }
                if (Time.frameCount - startFrame < WarmupFrames) return;
                TrailerShot shot = Find(LoadShots(), queue[index]);
                if (shot == null)
                {
                    AppendLog($"FAIL {queue[index]}: no está en {ShotsPath}");
                    NextShot(index);
                    return;
                }
                // Tiempo fijo desde el arranque: preroll, entrada y video iguales en cada corrida. Grabando VR no: el visor va a su ritmo.
                Time.captureFramerate = SessionState.GetBool(KeyInputRec, false) && IsVr(shot) ? 0 : FrameRate;
                currentShot = shot;
                started = false;
                director = TrailerDirector.Run(shot);
                shotDeadline = Time.realtimeSinceStartup + ShotTimeoutSeconds;
                recordedFrames = 0;
                SessionState.SetString(KeyPhase, "shot");
                return;
            }

            if (phase == "shot")
            {
                if (director == null)
                {
                    AppendLog($"FAIL {queue[index]}: el director desapareció");
                    StopRecorder();
                    NextShot(index);
                    return;
                }
                bool inputRec = SessionState.GetBool(KeyInputRec, false);
                if (!started && director.Elapsed >= director.RecordFrom)
                {
                    started = true;
                    startedReal = Time.realtimeSinceStartup;
                    if (inputRec) BeginInputRecording();
                    else
                    {
                        StartRecorder(Path.Combine(SessionState.GetString(KeyOut, ""), TrailerMath.SafeName(queue[index])),
                            SessionState.GetInt(KeyWidth, 1920));
                        bool vr = IsVr(currentShot);
                        if (!string.IsNullOrEmpty(currentShot.input) && !(vr ? TrailerVrInput.BeginReplay(currentShot.input, currentShot.inputFrom, currentShot.seconds) : TrailerInput.BeginReplay(currentShot.input)))
                            AppendLog($"AVISO {queue[index]}: falta la entrada grabada «{currentShot.input}» (Trailer → Grabar entrada…); sale sin entrada");
                    }
                }
                if (started)
                {
                    if (inputRec) RecordingFrame?.Invoke(recordedFrames);
                    recordedFrames++;
                }
                bool timeout = Time.realtimeSinceStartup > shotDeadline;
                if (!director.Done && !timeout) return;
                StopRecorder();
                string result;
                if (inputRec)
                {
                    bool vr = IsVr(currentShot);
                    int frames = vr ? TrailerVrInput.EndRecording(currentShot.input) : TrailerInput.EndRecording(currentShot.input);
                    result = $"ENTRADA {(frames > 0 ? "OK" : "VACÍA")} {queue[index]} -> {TrailerInput.InputDir}/{currentShot.input}.{(vr ? "vrinput" : "pcinput")}.json ({frames} cuadros en {Time.realtimeSinceStartup - startedReal:0.0} s reales)";
                }
                else
                {
                    int inputFrames = TrailerInput.Frames + TrailerVrInput.Frames;
                    result = $"OK {queue[index]} {(inputFrames > 0 ? $"entrada {inputFrames} cuadros, " : "")}~{recordedFrames} ticks en {Time.realtimeSinceStartup - startedReal:0.0} s reales ({Summary(director)})";
                }
                if (currentShot.camera != null && (currentShot.camera.mode == "player" || IsVr(currentShot))) result += " " + PlayerPose();
                // Tamara: «fijate de que nada choque con la cámara». Una toma con la cámara a menos de 0,6 m de algo falla.
                if (!inputRec && director.CameraHit != null)
                    result = $"FAIL {queue[index]}: la cámara choca con {director.CameraHit} (a menos de {SpellSimulator.Trailer.TrailerClearance.Radius:0.0} m); correr o subir la toma. {result}";
                TrailerInput.Stop();
                TrailerVrInput.Stop();
                director.Stop();
                director = null;
                AppendLog(timeout ? $"FAIL {queue[index]}: tiempo agotado" : result);
                NextShot(index);
            }
        }

        /// <summary>Grabar entrada: la vista de juego al frente y un aviso; desde acá cuenta lo que se toque.</summary>
        private static void BeginInputRecording()
        {
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            EditorWindow game = EditorWindow.focusedWindow;
            if (game != null) game.ShowNotification(new GUIContent($"Grabando entrada: {currentShot.seconds:0} s"), 2.0);
            if (IsVr(currentShot)) TrailerVrInput.BeginRecording(); // el visor marca el ritmo; se guarda el tiempo de cada cuadro
            else
            {
                Application.targetFrameRate = FrameRate; // con tiempo fijo, a 60 cuadros reales el juego va a velocidad normal
                TrailerInput.BeginRecording();
            }
            AppendLog($"grabando la entrada de {currentShot.id} ({currentShot.seconds:0.#} s)");
        }

        private static void NextShot(int index)
        {
            Time.captureFramerate = 0;
            Application.targetFrameRate = -1;
            TrailerInput.Stop();
            TrailerVrInput.Stop();
            SessionState.SetInt(KeyIndex, index + 1);
            SessionState.SetString(KeyPhase, "next");
            EditorApplication.isPlaying = false;
        }

        /// <summary>Toma de VR: su entrada es un <c>.vrinput.json</c> (cabeza, mandos y manos).</summary>
        public static bool IsVr(TrailerShot shot) => shot?.camera != null && shot.camera.mode == "vr";

        /// <summary>Dónde terminó el jugador (para comparar una entrada grabada con su reproducción).</summary>
        private static string PlayerPose()
        {
            var local = SpellSimulator.Core.PlayerRegistry.Local;
            if (local == null || local.Root == null) return "";
            Vector3 p = local.Root.position;
            float yaw = local.Head != null ? local.Head.eulerAngles.y : local.Root.eulerAngles.y;
            return string.Format(System.Globalization.CultureInfo.InvariantCulture, "[jugador al final: {0:0.00}, {1:0.00}, {2:0.00}; rumbo {3:0.0}]", p.x, p.y, p.z, yaw);
        }

        private static string Summary(TrailerDirector d)
        {
            var sb = new StringBuilder();
            foreach (var a in d.Actors)
            {
                if (a == null) continue;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(a.name).Append(": ").Append(a.Casts).Append(" lanz.").Append(a.LastCastValid == 1 ? " ok" : a.LastCastValid == 0 ? " inválido" : "");
                if (a.CurrentAction != null) sb.Append(" (quedó en ").Append(a.CurrentAction).Append(')');
            }
            return sb.Length == 0 ? "sin actores" : sb.ToString();
        }

        private static void Complete()
        {
            string outDir = SessionState.GetString(KeyOut, "");
            bool montage = SessionState.GetBool(KeyMontage, false);
            SessionState.EraseString(KeyPhase);
            string log = File.Exists(LogPath) ? File.ReadAllText(LogPath) : "";
            bool failed = log.Contains("\nFAIL ");
            AppendLog("FIN " + (failed ? "con fallas" : "sin fallas"));
            if (montage) Finished?.Invoke(outDir);
            // primera línea: PASS/FAIL, como los otros harness
            log = File.ReadAllText(LogPath);
            if (log.StartsWith("RUNNING")) File.WriteAllText(LogPath, (failed ? "FAIL" : "PASS") + log.Substring("RUNNING".Length));
            Debug.Log($"[Trailer] listo: {outDir} ({(failed ? "con fallas" : "sin fallas")}); ver Logs/trailer.txt");
        }

        // ================================================================ Recorder

        private static void StartRecorder(string outFileNoExt, int width)
        {
            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = "Trailer";
            movie.Enabled = true;
            movie.EncoderSettings = new CoreEncoderSettings
            {
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High,
                Codec = CoreEncoderSettings.OutputCodec.MP4,
            };
            movie.CaptureAlpha = false;
            movie.CaptureAudio = true;
            movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = width, OutputHeight = width * 9 / 16 };
            movie.OutputFile = outFileNoExt;
            settings.AddRecorderSettings(movie);
            settings.SetRecordModeToManual();
            settings.FrameRatePlayback = FrameRatePlayback.Constant;
            settings.FrameRate = FrameRate;
            settings.CapFrameRate = true;
            RecorderOptions.VerboseMode = false;
            controller = new RecorderController(settings);
            controller.PrepareRecording();
            if (!controller.StartRecording())
            {
                AppendLog("FAIL el Recorder no arrancó para " + Path.GetFileName(outFileNoExt));
                controller = null;
            }
        }

        private static void StopRecorder()
        {
            if (controller == null) return;
            try { if (controller.IsRecording()) controller.StopRecording(); }
            catch (Exception e) { Debug.LogWarning("[Trailer] al parar el Recorder: " + e.Message); }
            controller = null;
        }

        // ================================================================ datos

        public static TrailerShotList LoadShots()
        {
            string path = Path.Combine(ProjectRoot, ShotsPath);
            if (!File.Exists(path)) return new TrailerShotList();
            return JsonUtility.FromJson<TrailerShotList>(File.ReadAllText(path)) ?? new TrailerShotList();
        }

        public static TrailerShot Find(TrailerShotList list, string id)
        {
            if (list?.shots == null) return null;
            foreach (var s in list.shots)
            {
                if (s == null || s.id != id) continue;
                if (!string.IsNullOrEmpty(s.actorsFrom))
                {
                    foreach (var o in list.shots)
                        if (o != null && o.id == s.actorsFrom) { s.actors = o.actors; s.anchor = o.anchor; s.offset = o.offset; }
                }
                return s;
            }
            return null;
        }

        private static void AppendLog(string line)
        {
            Debug.Log("[Trailer] " + line);
            try { File.AppendAllText(LogPath, line + "\n"); } catch (IOException) { }
        }

        /// <summary>Commit corto de HEAD (o «sin-git»).</summary>
        public static string GitCommit()
        {
            try
            {
                var info = new System.Diagnostics.ProcessStartInfo("git", "rev-parse --short HEAD")
                {
                    WorkingDirectory = ProjectRoot, RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true,
                };
                using (var p = System.Diagnostics.Process.Start(info))
                {
                    string s = p.StandardOutput.ReadToEnd().Trim();
                    p.WaitForExit(5000);
                    return string.IsNullOrEmpty(s) ? "sin-git" : s;
                }
            }
            catch (Exception) { return "sin-git"; }
        }
    }

    /// <summary>Ventanita para elegir una toma y grabarla sola.</summary>
    public sealed class TrailerShotPicker : EditorWindow
    {
        private Vector2 scroll;
        private bool fourK;
        private bool input;

        public static void Open(bool recordInput = false)
        {
            var w = GetWindow<TrailerShotPicker>(true, recordInput ? "Grabar entrada (PC o VR)" : "Grabar toma", true);
            w.input = recordInput;
        }

        private void OnGUI()
        {
            TrailerShotList list = TrailerRecorder.LoadShots();
            if (input)
                EditorGUILayout.HelpBox("Elegí la toma; entra a Play y, tras el preroll, graba durante la toma: teclado y mouse (cámara «player») " +
                    "o, con el visor por Link, cabeza, mandos y manos (cámara «vr»). No toques nada hasta que aparezca «Grabando entrada». " +
                    "Ver la guía en Docs/TRAILER_PLAN.md.", MessageType.Info);
            else fourK = EditorGUILayout.Toggle("4K", fourK);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var s in list.shots)
            {
                if (s == null || (input && string.IsNullOrEmpty(s.input))) continue;
                string extra = string.IsNullOrEmpty(s.input) ? "" : (TrailerRecorder.IsVr(s) ? TrailerVrInput.Exists(s.input) : TrailerInput.Exists(s.input))
                    ? $", entrada {(TrailerRecorder.IsVr(s) ? "VR" : "PC")} grabada" : ", SIN entrada";
                if (GUILayout.Button($"{s.id}  ({s.seconds:0.#} s, {s.actors?.Length ?? 0} actores{extra})"))
                {
                    if (input) TrailerRecorder.RecordInput(s.id);
                    else TrailerRecorder.RecordShot(s.id, fourK ? 3840 : 1920);
                    Close();
                    GUIUtility.ExitGUI();
                }
            }
            EditorGUILayout.EndScrollView();
        }
    }
}

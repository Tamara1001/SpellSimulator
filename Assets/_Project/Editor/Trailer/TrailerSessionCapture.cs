using System;
using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;
using SpellSimulator.Trailer;

namespace SpellSimulator.EditorTools.Trailer
{
    /// <summary>
    /// «SpellSimulator/Trailer/Grabar partida» (Docs/TRAILER_GUION.md): entra a Play con el grabador de partida
    /// (<see cref="TrailerSessionRecorder"/>) y, por cada acto, graba con Unity Recorder la vista de Tamara (1920×1080, con el sonido del
    /// juego) y la cámara de tercera persona en vivo, a cuadros variables (no frena el juego). Queda en
    /// <c>Recordings/Partida/&lt;fecha&gt;/actoN.json</c>, <c>actoN_vista.mp4</c> y <c>actoN_tercera.mp4</c>.
    /// </summary>
    [InitializeOnLoad]
    public static class TrailerSessionCapture
    {
        public const string KeyFolder = "TrailerSession.Folder";
        private static RecorderController controller;

        static TrailerSessionCapture()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
            TrailerSessionRecorder.ActStarted += OnActStarted;
            TrailerSessionRecorder.ActEnded += OnActEnded;
        }

        [MenuItem("SpellSimulator/Trailer/Grabar partida (F10 empieza un acto, F9 marca, F12 termina)")]
        public static void Menu()
        {
            if (EditorApplication.isPlaying) { Start(); return; }
            string folder = Path.Combine(TrailerRecorder.ProjectRoot, "Recordings", "Partida", DateTime.Now.ToString("yyyyMMdd-HHmm"));
            SessionState.SetString(KeyFolder, folder);
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            EditorApplication.isPlaying = true;
        }

        private static void OnPlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode && !string.IsNullOrEmpty(SessionState.GetString(KeyFolder, ""))) Start();
            if (change == PlayModeStateChange.ExitingPlayMode)
            {
                StopRecorder();
                SessionState.EraseString(KeyFolder);
            }
        }

        private static void Start()
        {
            string folder = SessionState.GetString(KeyFolder, "");
            if (string.IsNullOrEmpty(folder))
            {
                folder = Path.Combine(TrailerRecorder.ProjectRoot, "Recordings", "Partida", DateTime.Now.ToString("yyyyMMdd-HHmm"));
                SessionState.SetString(KeyFolder, folder);
            }
            TrailerSessionRecorder.Create(folder);
            Notify("Partida lista: F10 empieza el acto 1");
            Debug.Log($"[Partida] lista en {folder}. Entrá a Libre, ponete la ropa y apretá F10 para empezar el acto 1.");
        }

        private static void OnActStarted(string actPath)
        {
            StopRecorder();
            var r = TrailerSessionRecorder.Instance;
            var settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            settings.AddRecorderSettings(Movie("Vista", actPath + "_vista", true,
                new GameViewInputSettings { OutputWidth = TrailerFollowCamera.Width, OutputHeight = TrailerFollowCamera.Height }));
            if (r != null && r.FollowTexture != null)
                settings.AddRecorderSettings(Movie("Tercera", actPath + "_tercera", false,
                    new RenderTextureInputSettings { RenderTexture = r.FollowTexture, OutputWidth = TrailerFollowCamera.Width, OutputHeight = TrailerFollowCamera.Height }));
            settings.SetRecordModeToManual();
            settings.FrameRatePlayback = FrameRatePlayback.Variable;
            settings.FrameRate = 60f;
            settings.CapFrameRate = false;
            RecorderOptions.VerboseMode = false;
            controller = new RecorderController(settings);
            controller.PrepareRecording();
            bool ok = controller.StartRecording();
            Notify(ok ? $"● Grabando acto {r?.Act}" : "No arrancó el Recorder (ver consola)");
            if (!ok) { Debug.LogError("[Partida] el Recorder no arrancó para " + actPath); controller = null; }
        }

        private static void OnActEnded(string actPath)
        {
            StopRecorder();
            Notify($"Acto {TrailerSessionRecorder.Instance?.Act} guardado. F10 = siguiente");
        }

        private static MovieRecorderSettings Movie(string name, string file, bool audio, ImageInputSettings input)
        {
            var movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = name;
            movie.Enabled = true;
            movie.EncoderSettings = new CoreEncoderSettings
            {
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High,
                Codec = CoreEncoderSettings.OutputCodec.MP4,
            };
            movie.CaptureAlpha = false;
            movie.CaptureAudio = audio;
            movie.ImageInputSettings = input;
            movie.OutputFile = file;
            return movie;
        }

        private static void StopRecorder()
        {
            if (controller == null) return;
            try { if (controller.IsRecording()) controller.StopRecording(); }
            catch (Exception e) { Debug.LogWarning("[Partida] al parar el Recorder: " + e.Message); }
            controller = null;
        }

        /// <summary>Cartel del Editor sobre la ventana Game (no sale en el video: lo dibuja el Editor, no el juego).</summary>
        private static void Notify(string text)
        {
            var type = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if (type == null) return;
            foreach (EditorWindow w in Resources.FindObjectsOfTypeAll(type)) w.ShowNotification(new GUIContent(text), 2.5f);
        }
    }
}

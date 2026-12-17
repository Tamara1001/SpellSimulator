using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Player;
using SpellSimulator.World;

namespace SpellSimulator.Trailer
{
    /// <summary>
    /// Graba en el propio visor los movimientos de la partida para el trailer (Docs/TRAILER_GUION.md): cabeza, mandos, botones, manos, dónde
    /// estaba el jugador y de dónde salió cada cosa que agarró. No graba video: el Editor repite la toma con la versión del juego que haya y la
    /// filma. Solo se prende si el juego arranca con <c>-grabar</c> (adb) o si existe <c>grabar.txt</c> en la carpeta de datos del juego.
    /// Empieza sola al salir del menú, guarda cada 5 s y corta al volver al menú; cada vez, un archivo nuevo en <c>tomas/</c>.
    /// </summary>
    [DefaultExecutionOrder(10030)]
    public sealed class VrTakeRecorder : MonoBehaviour
    {
        public const string Arg = "-grabar";
        public const string FlagFile = "grabar.txt";
        public const string Folder = "tomas";
        private const float FlushEvery = 5f;

        private BinaryWriter writer;
        private float startTime, nextFlush;
        private int frames;
        private bool bothClicks;
        private VrHandInput hands;
        private Camera head;
        private string file;
        private readonly List<VrTakeGrab> pendingGrabs = new List<VrTakeGrab>(8);

        public static VrTakeRecorder Instance { get; private set; }
        public bool Recording => writer != null;
        public int Frames => frames;
        public string FilePath => file;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Application.isEditor || !Requested()) return;
            Create();
        }

        public static VrTakeRecorder Create()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("VrTakeRecorder");
            DontDestroyOnLoad(go);
            return go.AddComponent<VrTakeRecorder>();
        }

        private static bool Requested()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), Arg) >= 0) return true;
            try { return File.Exists(Path.Combine(Application.persistentDataPath, FlagFile)); }
            catch (Exception) { return false; }
        }

        private void Awake()
        {
            Instance = this;
            Debug.Log("[Toma] grabador de movimientos listo: empieza al salir del menú. Clic de los dos sticks a la vez = marca.");
        }

        private void OnEnable()
        {
            Application.onBeforeRender += Capture;
            Holdable.AnyHeldChanged += OnHeld;
        }

        private void OnDisable()
        {
            Application.onBeforeRender -= Capture;
            Holdable.AnyHeldChanged -= OnHeld;
            End();
        }

        private void OnApplicationPause(bool pause) { if (pause) End(); }

        private void Update()
        {
            bool playing = PlatformDetector.IsVR && !UI.MainMenu.IsActive;
            if (playing && writer == null) Begin();
            else if (!playing && writer != null) End();
        }

        private void Begin()
        {
            try
            {
                string folder = Path.Combine(Application.persistentDataPath, Folder);
                Directory.CreateDirectory(folder);
                file = Path.Combine(folder, "toma-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + VrTake.Extension);
                writer = new BinaryWriter(new FileStream(file, FileMode.Create, FileAccess.Write, FileShare.Read, 1 << 16));
                VrTake.WriteHeader(writer, AvatarAppearance.LocalLook());
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Toma] no pude crear el archivo: " + e.Message);
                writer = null;
                enabled = false;
                return;
            }
            startTime = Time.unscaledTime;
            nextFlush = startTime + FlushEvery;
            frames = 0;
            pendingGrabs.Clear();
            Debug.Log("[Toma] grabando en " + file);
        }

        private void End()
        {
            if (writer == null) return;
            try { writer.Dispose(); } catch (Exception e) { Debug.LogWarning("[Toma] al cerrar: " + e.Message); }
            writer = null;
            Debug.Log($"[Toma] guardada: {frames} cuadros, {Time.unscaledTime - startTime:0} s ({file})");
        }

        private void OnHeld(Holdable what, int owner)
        {
            if (writer == null || what == null || owner != Holdable.LocalOwnerId) return;
            pendingGrabs.Add(new VrTakeGrab
            {
                t = Time.unscaledTime - startTime, path = PathOf(what.transform), position = what.transform.position, rotation = what.transform.rotation,
            });
        }

        public static string PathOf(Transform t)
        {
            string p = t.name;
            for (Transform a = t.parent; a != null; a = a.parent) p = a.name + "/" + p;
            return p;
        }

        /// <summary>Al final del cuadro (después de los Update y de las manos).</summary>
        private void Capture()
        {
            if (writer == null) return;
            if (hands == null) hands = FindFirstObjectByType<VrHandInput>();
            if (head == null) head = Camera.main;
            float t = Time.unscaledTime - startTime;
            VrInputFrame frame = VrTake.Sample(t, hands, head);
            bool both = (frame.left.buttons & frame.right.buttons & 8) != 0;
            try
            {
                for (int i = 0; i < pendingGrabs.Count; i++) VrTake.WriteGrab(writer, pendingGrabs[i]);
                pendingGrabs.Clear();
                VrTake.WriteFrame(writer, frame);
                if (both && !bothClicks) { VrTake.WriteMark(writer, t); Debug.Log($"[Toma] marca a {t:0.0} s"); }
                if (Time.unscaledTime >= nextFlush) { nextFlush = Time.unscaledTime + FlushEvery; writer.Flush(); }
            }
            catch (IOException e) { Debug.LogWarning("[Toma] no pude escribir: " + e.Message); End(); enabled = false; return; }
            bothClicks = both;
            frames++;
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }
    }
}

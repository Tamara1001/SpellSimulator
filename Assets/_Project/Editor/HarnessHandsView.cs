using System.Collections;
using System.IO;
using System.Text;
using SpellSimulator.Player;
using SpellSimulator.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// manos-pc: capturas de las manos de PC en Play (Pradera): manos vacías mirando arriba, al frente y abajo; y la pluma en la mano
    /// vista por el jugador (frente y abajo) y desde afuera (frente y costado). También mide cuántas muñecas se ven en cada caso.
    /// Uso: <see cref="Run"/>(prefijo, antes) por MCP o el menú; leer Logs/manos-pc.txt (DONE al final). Capturas en Docs/Capturas/manos-pc/.
    /// Con <c>antes = true</c> las manos van pegadas a la cámara como antes de manos-pc (para comparar).
    /// </summary>
    public static class HarnessHandsView
    {
        private const string FlagKey = "HarnessHandsView.Active";
        private const string PrefixKey = "HarnessHandsView.Prefix";
        private const string LegacyKey = "HarnessHandsView.Legacy";
        private static string LogPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "manos-pc.txt"));
        private static string ShotDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Docs", "Capturas", "manos-pc"));

        private static IEnumerator routine;
        private static int lastFrame = -1;
        private static readonly StringBuilder log = new StringBuilder();

        [MenuItem("SpellSimulator/Harness/Run Hands View (manos-pc)")]
        private static void RunMenu() => Run("despues", false);

        public static void Run(string prefix, bool legacy)
        {
            Directory.CreateDirectory(ShotDir);
            File.WriteAllText(LogPath, "RUNNING");
            SessionState.SetString(PrefixKey, prefix);
            SessionState.SetBool(LegacyKey, legacy);
            const string scene = "Assets/_Project/Scenes/Pradera.unity";
            if (EditorSceneManager.GetActiveScene().path != scene) EditorSceneManager.OpenScene(scene);
            SessionState.SetBool(FlagKey, true);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        private static void Hook() => EditorApplication.update += Tick;

        private static void Tick()
        {
            if (!SessionState.GetBool(FlagKey, false)) return;
            if (!EditorApplication.isPlaying) { routine = null; return; }
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            if (routine == null) { log.Clear(); routine = Main(); }
            bool more;
            try { more = routine.MoveNext(); }
            catch (System.Exception e)
            {
                Line("EXCEPCION " + e.GetType().Name + ": " + e.Message + " | " + e.StackTrace.Split('\n')[0]);
                more = false;
            }
            if (more) return;
            VrArmsRig.HarnessCameraAnchored = false;
            File.WriteAllText(LogPath, log + "DONE\n");
            SessionState.SetBool(FlagKey, false);
            routine = null;
            EditorApplication.isPlaying = false;
        }

        private static void Line(string s)
        {
            log.Append(s).Append('\n');
            File.WriteAllText(LogPath, log + "RUNNING\n");
        }

        private static IEnumerator Main()
        {
            string prefix = SessionState.GetString(PrefixKey, "despues");
            VrArmsRig.HarnessCameraAnchored = SessionState.GetBool(LegacyKey, false);
            for (int i = 0; i < 90; i++) yield return null; // cada yield es un cuadro (Tick filtra por frameCount)
            var menu = SpellSimulator.UI.MainMenu.Instance;
            if (menu != null && SpellSimulator.UI.MainMenu.IsActive) menu.EnterSandbox();
            for (int i = 0; i < 150; i++) yield return null;
            if (PlatformDetector.IsVR) { Line("SKIP: en VR"); yield break; }
            var interactor = Object.FindFirstObjectByType<PlayerInteractor>();
            var look = Object.FindFirstObjectByType<PlayerLook>();
            var rig = VrArmsRig.LocalPc;
            Camera cam = Camera.main;
            if (interactor == null || look == null || rig == null || cam == null) { Line("FALTA jugador, PlayerLook, brazos o cámara"); yield break; }
            Line($"prefijo {prefix}, pegadas a la cámara {VrArmsRig.HarnessCameraAnchored}");

            float[] pitches = { -50f, 0f, 55f };
            string[] names = { "arriba", "frente", "abajo" };
            for (int i = 0; i < pitches.Length; i++)
            {
                look.SetPitch(pitches[i]);
                for (int f = 0; f < 45; f++) yield return null;
                Line($"manos vacías {names[i]} (manos31: tienen que ser 0): manos a la vista {Seen(rig, cam)} -> {Shot(cam, $"{prefix}_manos_{names[i]}")}");
            }

            GameObject pen = GameObject.Find("Pen");
            if (pen == null) { Line("FALTA Pen"); yield break; }
            interactor.GrabItem(pen);
            interactor.SelectHotbar(0);
            var tool = pen.GetComponent<PhysicalTool>();
            Line($"pluma: pose {(tool != null && tool.GripPose != null ? tool.GripPose.name : "ninguna")}");
            float[] penPitches = { 0f, 35f };
            string[] penNames = { "frente", "abajo" };
            for (int i = 0; i < penPitches.Length; i++)
            {
                look.SetPitch(penPitches[i]);
                for (int f = 0; f < 45; f++) yield return null;
                Line($"pluma {penNames[i]}: manos a la vista {Seen(rig, cam)} -> {Shot(cam, $"{prefix}_pluma_jugador_{penNames[i]}")}");
            }
            look.SetPitch(20f);
            for (int f = 0; f < 45; f++) yield return null;
            // Desde afuera: la pinza más o menos en el centro, con la capa de los brazos visible.
            Vector3 center = pen.transform.position;
            if (tool != null && tool.TryGetPenTip(out Vector3 tip, out _)) center = Vector3.Lerp(pen.transform.position, tip, 0.6f);
            Transform c = cam.transform;
            Vector3 flatFwd = Vector3.ProjectOnPlane(c.forward, Vector3.up).normalized;
            Vector3 flatRight = Vector3.Cross(Vector3.up, flatFwd);
            Line("pluma frente: " + HarnessCapture.Capture(Path.Combine(ShotDir, $"{prefix}_pluma_frente.png"),
                center + flatFwd * 0.55f + Vector3.up * 0.08f - flatRight * 0.08f, center, 900, 700, 26f, cam.cullingMask));
            Line("pluma costado: " + HarnessCapture.Capture(Path.Combine(ShotDir, $"{prefix}_pluma_costado_pulgar.png"),
                center - flatRight * 0.55f + Vector3.up * 0.1f + flatFwd * 0.06f, center, 900, 700, 26f, cam.cullingMask));
            Line($"pluma: error de la herramienta respecto de la pose {rig.PcGripError(SpellSimulator.Player.PlayerSettings.MainHandRight) * 100f:F2} cm");
            look.SetPitch(0f);
        }

        private static int Seen(VrArmsRig rig, Camera cam) => rig.PcHandsInView(cam);

        private static string Shot(Camera cam, string name)
        {
            Transform t = cam.transform;
            return Path.GetFileName(HarnessCapture.Capture(Path.Combine(ShotDir, name + ".png"), t.position, t.position + t.forward,
                960, 540, cam.fieldOfView, cam.cullingMask));
        }
    }
}

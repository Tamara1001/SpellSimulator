using System.IO;
using SpellSimulator.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Sonda de las manos de PC: entra a Play en Pradera y saca capturas del juego real (manos vacias, lapiz, cuaderno).
    /// Uso: HarnessPcArms.Run() y leer Logs/pc/arms-*.png y Logs/pc/arms.txt (necesita Editor con ventana, no batch).
    /// </summary>
    public static class HarnessPcArms
    {
        private const string FlagKey = "HarnessPcArms.Active";
        private const string StepKey = "HarnessPcArms.Step";
        private static int stepFrame;
        private static bool applied;
        private static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "pc"));

        [MenuItem("SpellSimulator/Harness/Run PC Arms Probe")]
        public static void Run()
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(Path.Combine(Dir, "arms.txt"), "RUNNING");
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Pradera.unity");
            SessionState.SetBool(FlagKey, true);
            SessionState.SetInt(StepKey, 0);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        private static void Hook() => EditorApplication.update += Tick;

        private static void Tick()
        {
            if (!SessionState.GetBool(FlagKey, false) || !EditorApplication.isPlaying) return;
            if (stepFrame == 0) stepFrame = Time.frameCount;
            int elapsed = Time.frameCount - stepFrame;
            int step = SessionState.GetInt(StepKey, 0);
            var player = GameObject.Find("Player");
            var interactor = player != null ? player.GetComponent<PlayerInteractor>() : null;
            if (interactor == null || (!applied && elapsed < 60)) return;

            var menu = SpellSimulator.UI.MainMenu.Instance;
            if (menu != null && SpellSimulator.UI.MainMenu.IsActive)
            {
                menu.EnterSandbox();
                stepFrame = Time.frameCount + 150;
                return;
            }
            string[] notes = { "vacias", "lapiz", "cuaderno" };
            if (step >= notes.Length)
            {
                File.WriteAllText(Path.Combine(Dir, "arms.txt"),
                    "DONE brazos=" + (Object.FindFirstObjectByType<VrArmsRig>() != null));
                SessionState.SetBool(FlagKey, false);
                stepFrame = 0;
                EditorApplication.isPlaying = false;
                return;
            }
            if (!applied)
            {
                applied = true;
                if (step == 0) interactor.ClearHands();
                else if (step == 1)
                {
                    var pen = GameObject.Find("Pen");
                    if (pen != null) { interactor.GrabItem(pen); interactor.SelectHotbar(0); }
                }
                else
                {
                    var notebook = GameObject.Find("Notebook_A");
                    if (notebook != null) interactor.GrabItem(notebook);
                }
                stepFrame = Time.frameCount;
                return;
            }
            if (elapsed < 45) return;
            ScreenCapture.CaptureScreenshot(Path.Combine(Dir, "arms-" + notes[step] + ".png"));
            SessionState.SetInt(StepKey, step + 1);
            applied = false;
            stepFrame = Time.frameCount - 20;
        }
    }
}

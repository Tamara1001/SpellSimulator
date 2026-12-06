using System.Collections;
using System.IO;
using System.Text;
using SpellSimulator.Casting;
using SpellSimulator.World;
using UnityEditor;
using UnityEngine;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Prueba de Play de los anillos de los portales (Windowway): el portal del estudio arranca mostrando su código, se giran
    /// sus anillos al código de la atalaya (<see cref="PortalDials.DialTo"/>), se abre la ruta mutua, el destino muestra el
    /// código del origen y, al cerrarse, los dos vuelven a su código. Saca capturas de los portales a Logs/portal-*.png.
    /// Resultado en Logs/harness-portaldials.txt ("RUNNING", "PASS ..." o "FAIL ..."). Con -harnessQuit sale del editor al
    /// terminar (para correrlo por línea de comandos con -executeMethod).
    /// </summary>
    public static class HarnessPortalDials
    {
        private const string FlagKey = "HarnessPortalDials.Running";
        private static readonly string LogsDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs"));
        private static readonly string ResultPath = Path.Combine(LogsDir, "harness-portaldials.txt");

        private static IEnumerator routine;
        private static int warmup;
        private static readonly StringBuilder report = new StringBuilder();
        private static bool failed;

        [MenuItem("SpellSimulator/Harness/Run Portal Dials")]
        public static void Run()
        {
            Directory.CreateDirectory(LogsDir);
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            File.WriteAllText(ResultPath, "RUNNING");
            SessionState.SetBool(FlagKey, true);
            EditorApplication.isPlaying = true;
        }

        [InitializeOnLoadMethod]
        private static void Hook() => EditorApplication.update += Tick;

        private static void Tick()
        {
            if (!SessionState.GetBool(FlagKey, false) || !EditorApplication.isPlaying) return;
            if (routine == null)
            {
                if (++warmup < 60) return;
                report.Clear();
                failed = false;
                routine = Steps();
            }
            bool more;
            try { more = routine.MoveNext(); }
            catch (System.Exception e) { Check(false, "excepción: " + e.Message); more = false; }
            if (more) return;
            routine = null;
            warmup = 0;
            SessionState.SetBool(FlagKey, false);
            Portal.OpenSecondsOverride = 0f;
            File.WriteAllText(ResultPath, (failed ? "FAIL\n" : "PASS\n") + report);
            Debug.Log("[HarnessPortalDials] " + (failed ? "FAIL" : "PASS") + "\n" + report);
            EditorApplication.isPlaying = false;
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-harnessQuit") >= 0)
                EditorApplication.delayCall += () => EditorApplication.Exit(failed ? 1 : 0);
        }

        private static void Check(bool ok, string what)
        {
            report.AppendLine((ok ? "ok   " : "FAIL ") + what);
            if (!ok) failed = true;
        }

        private static IEnumerator Steps()
        {
            Portal study = Portal.Find("tower-study"), watch = Portal.Find("watchtower");
            Check(study != null && watch != null, "existen los portales del estudio y de la atalaya");
            if (study == null || watch == null) yield break;
            PortalDials dStudy = study.GetComponent<PortalDials>(), dWatch = watch.GetComponent<PortalDials>();
            Check(dStudy != null && dWatch != null, "los dos tienen PortalDials");
            if (dStudy == null || dWatch == null) yield break;

            var layout = PortalDialMath.Layout(study.Recipes.Identities);
            Check(dStudy.RingCount == layout.RingCount && layout.RingCount == 3, $"anillos: {dStudy.RingCount} (esperados {layout.RingCount})");
            for (int r = 0; r < dStudy.RingCount; r++)
                Check(dStudy.Ring(r).Slots == layout.Slots(r).Length, $"anillo {r}: {dStudy.Ring(r).Slots} símbolos");
            Check(Shows(dStudy, layout, study.Identity), "el estudio muestra su propio código");

            foreach (var id in new[] { "tower-study", "archive", "watchtower" })
            {
                Portal p = Portal.Find(id);
                if (p == null) continue;
                Vector3 eye = p.transform.TransformPoint(new Vector3(0f, 1.5f, 4.2f)), at = p.transform.TransformPoint(new Vector3(0f, 1.4f, 0f));
                HarnessCapture.Capture(Path.Combine(LogsDir, $"portal-{id}.png"), eye, at, 960, 720, 55f);
                HarnessCapture.Capture(Path.Combine(LogsDir, $"portal-{id}-34.png"), p.transform.TransformPoint(new Vector3(2.6f, 1.8f, 3.4f)), at, 960, 720, 55f);
            }

            Portal.OpenSecondsOverride = 3f;
            Check(dStudy.DialTo("watchtower"), "DialTo(watchtower) acepta el código");
            float deadline = Time.realtimeSinceStartup + 12f;
            while (study.State != PortalState.Open && Time.realtimeSinceStartup < deadline) yield return null;
            Check(study.State == PortalState.Open && study.Destination == watch, $"el estudio se abre hacia la atalaya (estado {study.State})");
            Check(watch.State == PortalState.Open && watch.Destination == study, $"la atalaya se abre de vuelta (estado {watch.State})");
            deadline = Time.realtimeSinceStartup + 3f;
            while (!Settled(dWatch) && Time.realtimeSinceStartup < deadline) yield return null;
            Check(Shows(dWatch, layout, study.Identity), "la atalaya muestra el código del estudio");
            Check(Shows(dStudy, layout, watch.Identity), "el estudio sigue en el código de la atalaya");
            HarnessCapture.Capture(Path.Combine(LogsDir, "portal-tower-study-abierto.png"),
                study.transform.TransformPoint(new Vector3(0f, 1.5f, 4.2f)), study.transform.TransformPoint(new Vector3(0f, 1.4f, 0f)), 960, 720, 55f);

            deadline = Time.realtimeSinceStartup + 20f;
            while ((study.State != PortalState.Dormant || !Settled(dStudy) || !Settled(dWatch)) && Time.realtimeSinceStartup < deadline) yield return null;
            Check(study.State == PortalState.Dormant, $"la ruta se cierra (estado {study.State})");
            Check(Shows(dStudy, layout, study.Identity), "el estudio vuelve a su código");
            Check(Shows(dWatch, layout, watch.Identity), "la atalaya vuelve a su código");

            Check(!dStudy.DialTo("no-existe"), "un código desconocido no gira nada");
        }

        private static bool Settled(PortalDials d)
        {
            for (int r = 0; r < d.RingCount; r++) if (!d.Ring(r).Settled) return false;
            return true;
        }

        private static bool Shows(PortalDials d, PortalDialMath.DialLayout layout, PortalIdentity identity)
        {
            var expected = new int[layout.RingCount];
            var now = new int[layout.RingCount];
            if (!PortalDialMath.DefaultSlots(layout, identity, expected)) return false;
            d.Selected(now);
            for (int r = 0; r < expected.Length; r++) if (expected[r] != now[r]) return false;
            return true;
        }
    }
}

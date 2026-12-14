using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Build de Windows para publicar (descargable de itch.io). Menu: SpellSimulator/Build/Windows (itch.io).
    /// Salida: Builds/PC/SpellSimulator.exe (release, sin Development). Resultado en Logs/build-pc.txt.
    /// Se dispara desde EditorApplication.update (no delayCall: este no corre si Unity esta en segundo plano).
    /// </summary>
    public static class PcBuild
    {
        public static readonly string OutputDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "PC"));
        public static readonly string ExePath = Path.Combine(OutputDir, "SpellSimulator.exe");
        private static readonly string ResultPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "build-pc.txt"));

        [MenuItem("SpellSimulator/Build/Windows (itch.io)")]
        public static void Run()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
            File.WriteAllText(ResultPath, "RUNNING");
            EditorApplication.update += Once;
        }

        private static void Once()
        {
            EditorApplication.update -= Once;
            Directory.CreateDirectory(OutputDir);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Project/Scenes/Pradera.unity" },
                locationPathName = ExePath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };
            var report = BuildLogTraces.WithoutLogTraces(() => BuildPipeline.BuildPlayer(options));
            var sb = new StringBuilder();
            sb.AppendLine(report.summary.result == BuildResult.Succeeded ? "PASS" : "FAIL " + report.summary.result);
            sb.AppendLine($"tamano={report.summary.totalSize / (1024 * 1024)} MB tiempo={report.summary.totalTime.TotalSeconds:0}s errores={report.summary.totalErrors}");
            sb.AppendLine("salida=" + ExePath);
            File.WriteAllText(ResultPath, sb.ToString());
            Debug.Log("[PcBuild] " + sb);
        }
    }
}

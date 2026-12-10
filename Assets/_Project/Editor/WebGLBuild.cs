using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Build de WebGL para itch.io. Menu: SpellSimulator/Build/WebGL (itch.io). Por MCP: WebGLBuild.Run().
    /// Salida: Builds/WebGL (index.html en la raiz, listo para comprimir en un .zip). Resultado en Logs/build-webgl.txt.
    /// </summary>
    public static class WebGLBuild
    {
        private static readonly string ResultPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "build-webgl.txt"));
        private static readonly string OutputPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "WebGL"));

        private static bool development;
        // Release rapido para iterar (PC1 2026-12-08: el enlazado LTO de wasm-ld paso los 30 min): sin LTO e IL2CPP Release. Corre casi igual
        // que el release, no es Development (se puede medir con cuidado), pero no es el que se publica en itch.io.
        private static bool fast;

        /// <summary>Build de diagnostico: Development Build (errores de shaders y logs en la consola del navegador) y compilacion rapida.</summary>
        [MenuItem("SpellSimulator/Build/WebGL (diagnostico)")]
        public static void RunDevelopment()
        {
            development = true;
            fast = false;
            Run();
        }

        [MenuItem("SpellSimulator/Build/WebGL (itch.io)")]
        public static void RunRelease()
        {
            development = false;
            fast = false;
            Run();
        }

        /// <summary>Release sin LTO para probar en el navegador sin esperar el enlazado largo. Para publicar, usar «WebGL (itch.io)».</summary>
        [MenuItem("SpellSimulator/Build/WebGL (rapido para probar)")]
        public static void RunFast()
        {
            development = false;
            fast = true;
            Run();
        }

        public static void Run()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
            File.WriteAllText(ResultPath, "RUNNING");
            // Se difiere un tick por EditorApplication.update (no delayCall: ese no corre si Unity esta en segundo plano).
            EditorApplication.update += BuildOnce;
        }

        private static void BuildOnce()
        {
            EditorApplication.update -= BuildOnce;
            Build();
        }

        private static void Build()
        {
            // Gzip: itch.io lo sirve con el Content-Encoding correcto sin configurar nada. Sin hilos (no hay SharedArrayBuffer en itch).
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.threadsSupport = false;
            // red25b: antes la build de entrega iba con None: cualquier excepción de C#, aunque estuviera dentro de un try/catch (los servicios de
            // red las usan para avisar de errores comunes), cortaba el juego con «Uncaught …» en la página. Ahora se pueden atrapar en las dos.
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.initialMemorySize = 256;
            PlayerSettings.WebGL.maximumMemorySize = 1024;
            PlayerSettings.WebGL.dataCaching = true;

            Directory.CreateDirectory(OutputPath);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Project/Scenes/Pradera.unity" },
                locationPathName = OutputPath,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = development ? BuildOptions.Development : BuildOptions.None
            };
            // Release: el codigo mas rapido que da Unity (IL2CPP Master + LTO del wasm; el build tarda mas). El diagnostico compila rapido
            // pero corre bastante mas lento: no sirve para medir rendimiento.
            UnityEditor.WebGL.UserBuildSettings.codeOptimization = development ? UnityEditor.WebGL.WasmCodeOptimization.BuildTimes
                : fast ? UnityEditor.WebGL.WasmCodeOptimization.RuntimeSpeed : UnityEditor.WebGL.WasmCodeOptimization.RuntimeSpeedLTO;
            PlayerSettings.SetIl2CppCompilerConfiguration(UnityEditor.Build.NamedBuildTarget.WebGL,
                development || fast ? Il2CppCompilerConfiguration.Release : Il2CppCompilerConfiguration.Master);
            var report = BuildLogTraces.WithoutLogTraces(() => BuildPipeline.BuildPlayer(options));
            var sb = new StringBuilder();
            sb.AppendLine(report.summary.result == BuildResult.Succeeded ? "PASS" : "FAIL " + report.summary.result);
            sb.AppendLine((development ? "tipo=diagnostico (Development, NO medir rendimiento con este)" : fast ? "tipo=rapido (sin LTO, NO publicar)" : "tipo=release")
                + " wasm=" + UnityEditor.WebGL.UserBuildSettings.codeOptimization
                + " il2cpp=" + PlayerSettings.GetIl2CppCompilerConfiguration(UnityEditor.Build.NamedBuildTarget.WebGL));
            sb.AppendLine($"tamano={report.summary.totalSize / (1024 * 1024)} MB tiempo={report.summary.totalTime.TotalSeconds:0}s errores={report.summary.totalErrors} avisos={report.summary.totalWarnings}");
            sb.AppendLine("salida=" + OutputPath);
            File.WriteAllText(ResultPath, sb.ToString());
            Debug.Log("[WebGLBuild] " + sb);
        }
    }

    /// <summary>
    /// A2 (auditoria de CPU 2026-12-08): en las builds, Log y Warning salen sin stack trace (Error y Exception lo conservan).
    /// Cada Debug.Log con stack trace cuesta entre 0,2 y 1 ms y asigna memoria. Se cambia solo mientras dura el build y despues
    /// se vuelve a lo que habia, asi ProjectSettings.asset no queda modificado. Lo usan WebGLBuild y BotBuild; QuestBuild
    /// tiene su copia (su assembly no ve este).
    /// </summary>
    public static class BuildLogTraces
    {
        public static T WithoutLogTraces<T>(System.Func<T> build)
        {
            StackTraceLogType log = PlayerSettings.GetStackTraceLogType(LogType.Log);
            StackTraceLogType warning = PlayerSettings.GetStackTraceLogType(LogType.Warning);
            PlayerSettings.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            PlayerSettings.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);
            try { return build(); }
            finally
            {
                PlayerSettings.SetStackTraceLogType(LogType.Log, log);
                PlayerSettings.SetStackTraceLogType(LogType.Warning, warning);
            }
        }
    }
}

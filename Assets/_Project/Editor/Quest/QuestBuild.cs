using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace SpellSimulator.EditorTools.Quest
{
    /// <summary>
    /// Build Android (APK) para Meta Quest 3 sin PC.
    /// Menu: SpellSimulator/Build/Quest (configurar) y SpellSimulator/Build/Quest (APK).
    /// Batch (recomendado, para no cambiar la plataforma del editor abierto):
    ///   Unity.exe -batchmode -quit -projectPath . -buildTarget Android -executeMethod SpellSimulator.EditorTools.Quest.QuestBuild.ConfigureBatch
    ///   Unity.exe -batchmode -quit -projectPath . -buildTarget Android -executeMethod SpellSimulator.EditorTools.Quest.QuestBuild.BuildBatch
    /// Salida: Builds/Quest/SpellSimulator.apk. Resultado en Logs/build-quest.txt.
    /// Solo toca ajustes del grupo Android: PC (Standalone) y WebGL quedan igual.
    /// </summary>
    public static class QuestBuild
    {
        private const BuildTargetGroup Group = BuildTargetGroup.Android;
        private const string PackageId = "com.spellsimulator.quest";
        private const string OpenXRLoaderType = "UnityEngine.XR.OpenXR.OpenXRLoader";

        // Features OpenXR que se encienden en Android (mismas que en PC + el soporte de Meta Quest).
        private static readonly string[] AndroidFeatures = { "MetaQuestFeature", "OculusTouchControllerProfile", "HandTracking" };

        private static readonly string ProjectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        private static readonly string ResultPath = Path.Combine(ProjectRoot, "Logs", "build-quest.txt");
        private static readonly string OutputPath = Path.Combine(ProjectRoot, "Builds", "Quest", "SpellSimulator.apk");

        [MenuItem("SpellSimulator/Build/Quest (configurar)")]
        public static void ConfigureMenu() => Debug.Log("[QuestBuild] " + Configure());

        [MenuItem("SpellSimulator/Build/Quest (APK)")]
        public static void BuildMenu()
        {
            // BuildPlayer no puede correr dentro del player loop: se difiere un tick (update corre aunque Unity este en segundo plano).
            EditorApplication.update += BuildOnce;
        }

        private static void BuildOnce()
        {
            EditorApplication.update -= BuildOnce;
            Configure();
            Build(development: false);
        }

        /// <summary>Batchmode: solo configura y guarda (los cambios de XR conviene que entren antes de una recompilacion).</summary>
        public static void ConfigureBatch()
        {
            string log = Configure();
            Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
            File.WriteAllText(ResultPath, "CONFIGURADO\n" + log);
            Debug.Log("[QuestBuild] " + log);
        }

        /// <summary>Batchmode: configura (idempotente) y genera el APK. Sale con codigo 1 si falla.</summary>
        public static void BuildBatch()
        {
            Configure();
            bool dev = System.Environment.GetCommandLineArgs().Contains("-questDevelopment");
            bool ok = Build(dev);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Ajustes de jugador y de XR para Quest. Idempotente; devuelve un resumen.</summary>
        public static string Configure()
        {
            var sb = new StringBuilder();
            var android = NamedBuildTarget.Android;

            // Jugador: IL2CPP + ARM64 (obligatorio en Quest), Vulkan (recomendado por Meta y Unity 6 para Quest 3), ASTC.
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.colorSpace = ColorSpace.Linear;
            // Meta Horizon Store: minSdk 32 (Android 12L), targetSdk 34 como maximo e installLocation="auto"
            // (el validador de subida rechaza target 36 y la ubicacion por defecto internalOnly).
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
            PlayerSettings.SetApplicationIdentifier(android, PackageId);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.Android.forceInternetPermission = true;   // Relay / sesiones online del duelo.
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            sb.AppendLine($"jugador: IL2CPP ARM64 Vulkan Linear ASTC minSdk=32 targetSdk=34 installLocation=auto id={PackageId}");
            sb.AppendLine(ConfigureSigning());
            sb.AppendLine(ConfigureCodeSize(android));

            // XR Management: OpenXR como loader de Android, inicializado al arrancar.
            var perTarget = GetPerBuildTarget();
            if (!perTarget.HasSettingsForBuildTarget(Group)) perTarget.CreateDefaultSettingsForBuildTarget(Group);
            if (!perTarget.HasManagerSettingsForBuildTarget(Group)) perTarget.CreateDefaultManagerSettingsForBuildTarget(Group);
            var general = perTarget.SettingsForBuildTarget(Group);
            general.InitManagerOnStart = true;
            var manager = perTarget.ManagerSettingsForBuildTarget(Group);
            bool hasLoader = manager.activeLoaders.Any(l => l != null && l.GetType().FullName == OpenXRLoaderType);
            if (!hasLoader) XRPackageMetadataStore.AssignLoader(manager, OpenXRLoaderType, Group);
            EditorUtility.SetDirty(general);
            EditorUtility.SetDirty(manager);
            EditorUtility.SetDirty(perTarget);
            sb.AppendLine("xr: loaders Android = " + string.Join(", ", manager.activeLoaders.Select(l => l == null ? "null" : l.name)));

            // OpenXR (Android): Single Pass Instanced (= multiview en Quest; los shaders propios ya traen los macros de estereo).
            FeatureHelpers.RefreshFeatures(Group);
            var openxr = OpenXRSettings.GetSettingsForBuildTargetGroup(Group);
            openxr.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
            foreach (var feature in openxr.GetFeatures<OpenXRFeature>())
            {
                if (AndroidFeatures.Contains(feature.GetType().Name) && !feature.enabled)
                {
                    feature.enabled = true;
                    EditorUtility.SetDirty(feature);
                }
            }
            EditorUtility.SetDirty(openxr);
            sb.AppendLine("openxr: render=SinglePassInstanced features=" +
                string.Join(", ", openxr.GetFeatures<OpenXRFeature>().Where(f => f.enabled).Select(f => f.GetType().Name)));

            AssetDatabase.SaveAssets();

            // Validacion de OpenXR para Android: se registra; no se aplican arreglos automaticos sin revisarlos.
            // Las reglas de MetaQuestFeature leen selectedBuildTargetGroup: si quedo en otro grupo (p. ej. tras un build WebGL) tiran NRE.
            EditorUserBuildSettings.selectedBuildTargetGroup = Group;
            var issues = new List<OpenXRFeature.ValidationRule>();
            OpenXRProjectValidation.GetCurrentValidationIssues(issues, Group);
            foreach (var issue in issues)
                sb.AppendLine($"validacion {(issue.error ? "ERROR" : "aviso")}: {issue.message}");
            return sb.ToString();
        }

        /// <summary>
        /// Firma con la clave propia (la Meta Horizon Store rechaza la de depuracion). La clave vive FUERA del repo:
        /// archivo de propiedades en la variable SPELLSIM_SIGNING o, si no, en ../../SpellSimulator-firma/firma.properties
        /// (keystore=, alias=, password=). Sin ese archivo se firma con la clave de depuracion (sirve para adb, no para la Store).
        /// versionCode: minutos desde 2026-01-01, siempre creciente (la Store exige que suba en cada envio).
        /// </summary>
        private static string ConfigureSigning()
        {
            PlayerSettings.Android.bundleVersionCode = (int)(System.DateTime.UtcNow - new System.DateTime(2026, 1, 1)).TotalMinutes;
            string props = System.Environment.GetEnvironmentVariable("SPELLSIM_SIGNING");
            if (string.IsNullOrEmpty(props))
                props = Path.GetFullPath(Path.Combine(ProjectRoot, "..", "SpellSimulator-firma", "firma.properties"));
            if (!File.Exists(props))
            {
                // Worktrees: el repo esta 3 niveles mas adentro (.claude/worktrees/<nombre>).
                string alt = Path.GetFullPath(Path.Combine(ProjectRoot, "..", "..", "..", "..", "SpellSimulator-firma", "firma.properties"));
                if (File.Exists(alt)) props = alt;
            }
            if (!File.Exists(props))
            {
                PlayerSettings.Android.useCustomKeystore = false;
                return $"firma: DEPURACION (no se encontro {props}) versionCode={PlayerSettings.Android.bundleVersionCode}";
            }
            var values = File.ReadAllLines(props).Where(l => l.Contains("="))
                .ToDictionary(l => l.Substring(0, l.IndexOf('=')).Trim(), l => l.Substring(l.IndexOf('=') + 1).Trim());
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = values["keystore"];
            PlayerSettings.Android.keystorePass = values["password"];
            PlayerSettings.Android.keyaliasName = values["alias"];
            PlayerSettings.Android.keyaliasPass = values["password"];
            return $"firma: propia ({values["alias"]}) versionCode={PlayerSettings.Android.bundleVersionCode}";
        }

        /// <summary>
        /// Recorte de codigo (KI-166), opcional con -questTamanoMinimo porque el stripping puede romper reflexion (Netcode,
        /// Services) recien al ejecutar: probar en el visor antes de hacerlo el valor por defecto. Sin el argumento se
        /// vuelve a los valores de Unity, para que una prueba no quede pegada en la build que se publica.
        /// </summary>
        private static string ConfigureCodeSize(NamedBuildTarget android)
        {
            bool small = System.Environment.GetCommandLineArgs().Contains("-questTamanoMinimo");
            PlayerSettings.SetManagedStrippingLevel(android, small ? ManagedStrippingLevel.Medium : ManagedStrippingLevel.Minimal);
            PlayerSettings.SetIl2CppCodeGeneration(android, small ? Il2CppCodeGeneration.OptimizeSize : Il2CppCodeGeneration.OptimizeSpeed);
            string summary = small ? "codigo: stripping Medium, IL2CPP en tamano (PROBAR EN EL VISOR)" : "codigo: valores por defecto";
            Debug.Log("[QuestBuild] " + summary);
            return summary;
        }

        private static XRGeneralSettingsPerBuildTarget GetPerBuildTarget()
        {
            EditorBuildSettings.TryGetConfigObject(UnityEngine.XR.Management.XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget perTarget);
            if (perTarget == null)
                perTarget = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>("Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            return perTarget;
        }

        private static bool Build(bool development)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ResultPath));
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            File.WriteAllText(ResultPath, "RUNNING");

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                targetGroup = Group,
                options = development ? BuildOptions.Development : BuildOptions.None
            };
            EditorUserBuildSettings.buildAppBundle = false;   // APK para instalar con adb / MQDH.
            // A2 (auditoria de CPU 2026-12-08): Log y Warning sin stack trace en la build (Error y Exception lo conservan); se
            // restaura al terminar para no dejar ProjectSettings.asset modificado. Misma regla que BuildLogTraces del assembly Editor.
            StackTraceLogType logTrace = PlayerSettings.GetStackTraceLogType(LogType.Log);
            StackTraceLogType warningTrace = PlayerSettings.GetStackTraceLogType(LogType.Warning);
            PlayerSettings.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            PlayerSettings.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);
            BuildReport report;
            try { report = BuildPipeline.BuildPlayer(options); }
            finally
            {
                PlayerSettings.SetStackTraceLogType(LogType.Log, logTrace);
                PlayerSettings.SetStackTraceLogType(LogType.Warning, warningTrace);
            }
            bool ok = report.summary.result == BuildResult.Succeeded;
            var sb = new StringBuilder();
            sb.AppendLine(ok ? "PASS" : "FAIL " + report.summary.result);
            sb.AppendLine($"tamano={report.summary.totalSize / (1024 * 1024)} MB tiempo={report.summary.totalTime.TotalSeconds:0}s errores={report.summary.totalErrors} avisos={report.summary.totalWarnings}");
            sb.AppendLine("escenas=" + string.Join(", ", scenes));
            sb.AppendLine("salida=" + OutputPath);
            // KI-166: «tamano» es BuildReport.totalSize (datos sin comprimir), NO el archivo: con tamano=1721 MB el APK medía 86,6 MB.
            long apkBytes = ok && File.Exists(OutputPath) ? new FileInfo(OutputPath).Length : 0;
            sb.AppendLine($"apk={apkBytes / (1024.0 * 1024.0):0.0} MB (peso real del archivo; límite de Meta sin OBB: 1024 MB)");
            foreach (var step in report.steps)
                foreach (var msg in step.messages)
                    if (msg.type == LogType.Error || msg.type == LogType.Exception)
                        sb.AppendLine("error: " + msg.content);
            File.WriteAllText(ResultPath, sb.ToString());
            try { BuildSizeReport.Write(report, Path.Combine(ProjectRoot, "Logs", "build-size.txt")); }
            catch (System.Exception e) { Debug.LogWarning("[QuestBuild] No se pudo escribir el desglose de peso: " + e.Message); }
            Debug.Log("[QuestBuild] " + sb);
            return ok;
        }
    }
}

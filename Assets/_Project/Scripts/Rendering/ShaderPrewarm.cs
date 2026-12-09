using System;
using System.IO;
using SpellSimulator.Output;
using SpellSimulator.Player;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Precalentado de shaders al cargar (tanda opt-faseB-cpu, fase B). El menú principal está en la misma escena del juego y
    /// hace de pantalla de carga: mientras está en pantalla se precalientan, de a <see cref="ShaderPrewarmPlan.PerFrame"/>
    /// variantes por cuadro, los shaders que el primer hechizo o el primer incendio compilarían en pleno cuadro. Etapas
    /// (<see cref="PrewarmStage"/>), cada una solo si tiene algo:
    /// <list type="number">
    /// <item>estados gráficos grabados en la PC1 (<c>Resources/Warmup/SpellSimulator_&lt;API&gt;</c>, GraphicsStateCollection;
    /// solo DX12/Vulkan/Metal): es lo único que evita también la creación de PSO;</item>
    /// <item>la colección de variantes guardada como asset (<c>Resources/Warmup/SpellSimulator</c>);</item>
    /// <item>una colección armada en juego con los materiales de todos los <see cref="ElementLook"/> cargados (con sus
    /// keywords) y los shaders comunes de <see cref="ShaderWarmup"/>. Siempre está: no depende de ningún asset nuevo.</item>
    /// </list>
    /// Con <see cref="ShaderPrewarmPlan.RecordArg"/> no precalienta: graba los estados que usa la partida y los guarda al salir en
    /// <c>persistentDataPath</c> (se importan con el menú «SpellSimulator/Shaders/Importar estados grabados»).
    /// Arranca solo al cargar la primera escena; no hace falta tocar escenas ni prefabs.
    /// </summary>
    public static class ShaderPrewarm
    {
        /// <summary>Tope por etapa: si una etapa no termina en este tiempo se pasa a la siguiente (no se precalienta para siempre).</summary>
        public const float StageTimeoutSeconds = 30f;

        public static PrewarmStage Stage { get; private set; } = PrewarmStage.Done;
        public static bool IsDone => Stage == PrewarmStage.Done;
        public static bool IsRecording => recorder != null;
        /// <summary>Variantes de la colección armada en juego (para medir y para el harness).</summary>
        public static int RuntimeVariantCount => runtimeVariants != null ? runtimeVariants.variantCount : 0;
        /// <summary>Segundos (reales) que tardó todo el precalentado; -1 mientras no termina.</summary>
        public static float Seconds { get; private set; } = -1f;

        private static GraphicsStateCollection states;
        private static ShaderVariantCollection variantAsset;
        private static ShaderVariantCollection runtimeVariants;
        private static GraphicsStateCollection recorder;
        private static JobHandle statesJob;
        private static float startedAt, stageStartedAt;
        private static int perFrame;
        private static GameObject runner;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Stage = PrewarmStage.Done;
            Seconds = -1f;
            states = null;
            variantAsset = null;
            runtimeVariants = null;
            recorder = null;
            statesJob = default;
            runner = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (runner != null) return;
            string[] args = Environment.GetCommandLineArgs();
            string device = SystemInfo.graphicsDeviceType.ToString();

            if (ShaderPrewarmPlan.HasArg(args, ShaderPrewarmPlan.RecordArg))
            {
                if (!ShaderPrewarmPlan.SupportsGraphicsStates(device))
                {
                    Debug.LogWarning($"[Shaders] {ShaderPrewarmPlan.RecordArg}: la API {device} no usa estados de pipeline; no se graba nada.");
                    return;
                }
                recorder = new GraphicsStateCollection();
                recorder.BeginTrace();
                CreateRunner();
                Debug.Log($"[Shaders] Grabando estados gráficos ({device}); se guardan al salir.");
                return;
            }
            if (ShaderPrewarmPlan.HasArg(args, ShaderPrewarmPlan.SkipArg))
            {
                Debug.Log("[Shaders] Precalentado desactivado por argumento.");
                return;
            }
            Begin(device);
        }

        private static void CreateRunner()
        {
            runner = new GameObject("ShaderPrewarm");
            UnityEngine.Object.DontDestroyOnLoad(runner);
            runner.AddComponent<ShaderPrewarmRunner>();
        }

        private static void Begin(string device)
        {
            if (ShaderPrewarmPlan.SupportsGraphicsStates(device))
            {
                try { states = Resources.Load<GraphicsStateCollection>(ShaderPrewarmPlan.GraphicsStateResource(device)); }
                catch (Exception e) { Debug.LogWarning($"[Shaders] No se pudieron leer los estados grabados: {e.Message}"); }
            }
            variantAsset = Resources.Load<ShaderVariantCollection>(ShaderPrewarmPlan.ResourcesFolder + "/" + ShaderPrewarmPlan.VariantAssetName);
            runtimeVariants = BuildRuntimeVariants();

            perFrame = ShaderPrewarmPlan.PerFrame(PlatformDetector.IsVR);
            Stage = ShaderPrewarmPlan.First(states != null, variantAsset != null, RuntimeVariantCount > 0);
            if (Stage == PrewarmStage.Done) return;
            startedAt = stageStartedAt = Time.realtimeSinceStartup;
            CreateRunner();
            Debug.Log($"[Shaders] Precalentando: estados {(states != null ? "sí" : "no")}, asset {(variantAsset != null ? "sí" : "no")}, " +
                      $"en juego {RuntimeVariantCount} variantes, {perFrame} por cuadro.");
        }

        /// <summary>Materiales de todos los looks cargados (con las capas e impactos, que también son looks) + shaders comunes.</summary>
        private static ShaderVariantCollection BuildRuntimeVariants()
        {
            var collection = new ShaderVariantCollection { name = "Precalentado (en juego)" };
            ElementLook[] looks = Resources.FindObjectsOfTypeAll<ElementLook>();
            for (int i = 0; i < looks.Length; i++)
            {
                ElementLook l = looks[i];
                if (l == null) continue;
                AddMaterial(collection, l.material);
                AddMaterial(collection, l.surfaceMaterial);
                AddMaterial(collection, l.surfaceBodyMaterial);
                AddMaterial(collection, l.surfaceBaseMaterial);
                AddMaterial(collection, l.surfaceGlowMaterial);
                AddMaterial(collection, l.surfaceEmberMaterial);
                AddMaterial(collection, l.surfaceSmokeMaterial);
            }
            ShaderWarmup.AddCommon(collection);
            return collection;
        }

        /// <summary>Agrega la variante del material (sus keywords) en los pases de URP que el shader tenga.</summary>
        private static void AddMaterial(ShaderVariantCollection collection, Material material)
        {
            if (material == null || material.shader == null) return;
            string[] keywords = material.shaderKeywords;
            bool any = TryAdd(collection, material.shader, PassType.ScriptableRenderPipeline, keywords);
            any |= TryAdd(collection, material.shader, PassType.ScriptableRenderPipelineDefaultUnlit, keywords);
            // Si la combinación exacta se quitó del build, al menos la variante sin keywords.
            if (!any && keywords.Length > 0)
            {
                TryAdd(collection, material.shader, PassType.ScriptableRenderPipeline, Array.Empty<string>());
                TryAdd(collection, material.shader, PassType.ScriptableRenderPipelineDefaultUnlit, Array.Empty<string>());
            }
        }

        /// <summary>El constructor de la variante lanza si el shader no tiene ese pase o esa combinación: se omite.</summary>
        internal static bool TryAdd(ShaderVariantCollection collection, Shader shader, PassType pass, string[] keywords)
        {
            try
            {
                collection.Add(new ShaderVariantCollection.ShaderVariant(shader, pass, keywords));
                return true;
            }
            catch (ArgumentException) { return false; }
        }

        /// <summary>Un paso por cuadro (lo llama el runner). Devuelve false cuando ya no queda nada por hacer.</summary>
        internal static bool Step()
        {
            if (recorder != null) return true; // grabando: el runner vive hasta salir
            if (Stage == PrewarmStage.Done) return false;

            bool stageDone;
            switch (Stage)
            {
                case PrewarmStage.GraphicsStates:
                    if (!statesJob.IsCompleted) { stageDone = false; break; }
                    statesJob.Complete();
                    stageDone = states.isWarmedUp;
                    if (!stageDone) statesJob = states.WarmUpProgressively(perFrame, default);
                    break;
                case PrewarmStage.VariantAsset:
                    stageDone = variantAsset.isWarmedUp || variantAsset.WarmUpProgressively(perFrame);
                    break;
                default:
                    stageDone = runtimeVariants.isWarmedUp || runtimeVariants.WarmUpProgressively(perFrame);
                    break;
            }

            float now = Time.realtimeSinceStartup;
            if (!stageDone && now - stageStartedAt > StageTimeoutSeconds)
            {
                Debug.LogWarning($"[Shaders] La etapa {Stage} no terminó en {StageTimeoutSeconds:F0} s; se sigue con la próxima.");
                if (Stage == PrewarmStage.GraphicsStates) statesJob.Complete();
                stageDone = true;
            }
            if (!stageDone) return true;

            Stage = ShaderPrewarmPlan.Next(Stage, states != null, variantAsset != null, RuntimeVariantCount > 0);
            stageStartedAt = now;
            if (Stage != PrewarmStage.Done) return true;
            Seconds = now - startedAt;
            Debug.Log($"[Shaders] Precalentado listo en {Seconds:F1} s.");
            return false;
        }

        /// <summary>Al salir con <see cref="ShaderPrewarmPlan.RecordArg"/>: guarda lo grabado en persistentDataPath.</summary>
        internal static void SaveRecording()
        {
            if (recorder == null) return;
            try
            {
                recorder.EndTrace();
                string file = ShaderPrewarmPlan.GraphicsStateFile(SystemInfo.graphicsDeviceType.ToString());
                string path = Path.Combine(Application.persistentDataPath, file);
                recorder.SaveToFile(path);
                Debug.Log($"[Shaders] Estados gráficos guardados: {path} ({recorder.variantCount} variantes, " +
                          $"{recorder.totalGraphicsStateCount} estados).");
            }
            catch (Exception e) { Debug.LogException(e); }
            recorder = null;
        }

        internal static void Finish()
        {
            if (Stage == PrewarmStage.GraphicsStates) statesJob.Complete();
        }
    }
}

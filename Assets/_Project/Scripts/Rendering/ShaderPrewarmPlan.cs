using System;

namespace SpellSimulator.Rendering
{
    /// <summary>Etapas del precalentado de shaders, en orden.</summary>
    public enum PrewarmStage
    {
        /// <summary>Estados gráficos grabados en la PC1 (GraphicsStateCollection: PSO de DX12/Vulkan/Metal).</summary>
        GraphicsStates,
        /// <summary>Colección de variantes guardada como asset (ShaderVariantCollection en Resources/Warmup).</summary>
        VariantAsset,
        /// <summary>Colección armada en juego con los materiales de los efectos (ElementLook) y los shaders comunes.</summary>
        RuntimeVariants,
        Done
    }

    /// <summary>
    /// Plan del precalentado de shaders (tanda opt-faseB-cpu), lógica pura: orden de las etapas, cuántas variantes por cuadro,
    /// lectura de los argumentos de línea de comandos y nombres de archivo. El trabajo con Unity está en <see cref="ShaderPrewarm"/>.
    /// </summary>
    public static class ShaderPrewarmPlan
    {
        /// <summary>Argumento para grabar los estados gráficos que usa una partida (en la PC1) y guardarlos al salir.</summary>
        public const string RecordArg = "-shaders-grabar";
        /// <summary>Argumento para no precalentar (medir el costo sin precalentado).</summary>
        public const string SkipArg = "-shaders-sin-precalentar";

        /// <summary>Carpeta dentro de Resources donde van las colecciones.</summary>
        public const string ResourcesFolder = "Warmup";
        /// <summary>Nombre del asset de ShaderVariantCollection (Resources/Warmup/SpellSimulator.shadervariants).</summary>
        public const string VariantAssetName = "SpellSimulator";
        /// <summary>Prefijo de los archivos de estados gráficos: uno por API gráfica (SpellSimulator_Direct3D12.graphicsstate).</summary>
        public const string GraphicsStatePrefix = "SpellSimulator_";
        public const string GraphicsStateExtension = ".graphicsstate";

        // Variantes por cuadro: en PC, en el menú, se puede gastar más; en el visor un tirón se nota más (reproyección).
        public const int PerFramePc = 8;
        public const int PerFrameVr = 2;

        public static int PerFrame(bool isVr) => isVr ? PerFrameVr : PerFramePc;

        /// <summary>¿El argumento está entre los de la línea de comandos? (sin distinguir mayúsculas)</summary>
        public static bool HasArg(string[] args, string arg)
        {
            if (args == null || string.IsNullOrEmpty(arg)) return false;
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], arg, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>
        /// Etapa siguiente a <paramref name="current"/>: se saltean las que no tienen nada. La de estados gráficos solo corre si
        /// la API los aprovecha (DX12, Vulkan, Metal) y hay archivo para ella.
        /// </summary>
        public static PrewarmStage Next(PrewarmStage current, bool hasGraphicsStates, bool hasVariantAsset, bool hasRuntimeVariants)
        {
            for (var s = current + 1; s < PrewarmStage.Done; s++)
            {
                if (s == PrewarmStage.GraphicsStates && hasGraphicsStates) return s;
                if (s == PrewarmStage.VariantAsset && hasVariantAsset) return s;
                if (s == PrewarmStage.RuntimeVariants && hasRuntimeVariants) return s;
            }
            return PrewarmStage.Done;
        }

        /// <summary>Primera etapa con trabajo.</summary>
        public static PrewarmStage First(bool hasGraphicsStates, bool hasVariantAsset, bool hasRuntimeVariants)
        {
            if (hasGraphicsStates) return PrewarmStage.GraphicsStates;
            return Next(PrewarmStage.GraphicsStates, false, hasVariantAsset, hasRuntimeVariants);
        }

        /// <summary>
        /// ¿La API gráfica usa estados de pipeline precompilables? Recibe el nombre de <c>GraphicsDeviceType</c>
        /// (para que esta clase no dependa de Unity).
        /// </summary>
        public static bool SupportsGraphicsStates(string deviceType)
        {
            return deviceType == "Direct3D12" || deviceType == "Vulkan" || deviceType == "Metal";
        }

        /// <summary>Nombre del archivo de estados gráficos para esa API (sin carpeta).</summary>
        public static string GraphicsStateFile(string deviceType) => GraphicsStatePrefix + deviceType + GraphicsStateExtension;

        /// <summary>Nombre del recurso (sin extensión) para <c>Resources.Load</c> de los estados de esa API.</summary>
        public static string GraphicsStateResource(string deviceType) => ResourcesFolder + "/" + GraphicsStatePrefix + deviceType;
    }
}

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Cuándo comprimir los brillos (lógica pura; tests: LdrGlowTests). Los colores de vértice por encima de 1 del mapa (rejas de
    /// luz de la barrera, runas, estandartes) cuentan con el tonemapping del post-proceso: en PC (HDR + post) se ven lavanda
    /// suave. Sin HDR o sin post-proceso (WebGL en Media, el visor) nadie los baja y se recortan a un violeta saturado plano
    /// (webgl-marcos, 2026-12-08: «marcos de la terraza violeta brillante»).
    /// </summary>
    public static class LdrGlowMath
    {
        /// <summary>¿El color que dibuja esta cámara pasa por el tonemapping? Solo con HDR y post-proceso prendidos.</summary>
        public static bool Tonemapped(bool cameraHdr, bool pipelineHdr, bool postProcess) => cameraHdr && pipelineHdr && postProcess;

        /// <summary>Lo que hace el shader con un canal de brillo cuando no hay tonemapping: 1 - e^-x (0 → 0, 1 → 0,63, 2,6 → 0,93).</summary>
        public static float Compress(float x) => 1f - Mathf.Exp(-Mathf.Max(0f, x));

        /// <summary>
        /// Cuanto se aclara un brillo comprimido hacia blanco, por su pico (vidrio-terraza): sin bloom, un brillo solo comprimido se ve
        /// como pintura plana (las rejas de luz de la terraza en el Quest, «marcos violeta»); aclarar el nucleo lo hace leer como luz.
        /// </summary>
        public const float CoreWhite = 0.45f;

        /// <summary>Lo que dibuja StylizedLit con un brillo HDR cuando la camara no hace tonemapping: comprimido y con nucleo caliente.</summary>
        public static Color Ldr(Color hdr)
        {
            float r = Compress(hdr.r), g = Compress(hdr.g), b = Compress(hdr.b);
            float peak = Mathf.Max(r, Mathf.Max(g, b)), k = CoreWhite * peak;
            return new Color(Mathf.Lerp(r, peak, k), Mathf.Lerp(g, peak, k), Mathf.Lerp(b, peak, k), hdr.a);
        }
    }

    /// <summary>
    /// Antes de dibujar cada cámara pone la global <c>_GlowLdr</c> de <c>StylizedLit</c>: 1 si esa cámara no hace tonemapping
    /// (el shader comprime entonces solo los píxeles de brillo, los de color de vértice HDR), 0 si lo hace. No toca la calidad
    /// gráfica (eso es de GraphicsQualityApplier): lee lo que quedó puesto. Sin allocations.
    /// </summary>
    public static class LdrGlow
    {
        private static readonly int GlowLdr = Shader.PropertyToID("_GlowLdr");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        }

        private static void OnBeginCamera(ScriptableRenderContext context, Camera camera)
        {
            bool pipelineHdr = GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp && urp.supportsHDR;
            bool post = camera.TryGetComponent(out UniversalAdditionalCameraData data) && data.renderPostProcessing;
            Shader.SetGlobalFloat(GlowLdr, LdrGlowMath.Tonemapped(camera.allowHDR, pipelineHdr, post) ? 0f : 1f);
        }
    }
}

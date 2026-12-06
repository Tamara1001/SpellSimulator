using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace SpellSimulator.Rendering
{
    /// <summary>Mide luminancia de la imagen de PC antes del postprocesado.</summary>
    public sealed class AdaptiveBloomRendererFeature : ScriptableRendererFeature
    {
        private const GraphicsFormat LuminanceFormat = GraphicsFormat.R32_SFloat;

        [SerializeField] private Shader shader;
        [SerializeField, Tooltip("Luminancia lineal que separa una zona oscura de un interior.")]
        private float darkBoundary = 0.12f;
        [SerializeField, Tooltip("Luminancia lineal que separa un interior de una zona clara.")]
        private float brightBoundary = 0.32f;

        private Material material;
        private LuminancePass pass;
        private Camera mainCamera;
        private AdaptiveBloom adaptation;

        public override void Create()
        {
            Dispose(true);
            if (shader == null || !shader.isSupported || !SystemInfo.supportsAsyncGPUReadback
                || !SystemInfo.IsFormatSupported(LuminanceFormat, GraphicsFormatUsage.Render)
                || !SystemInfo.IsFormatSupported(LuminanceFormat, GraphicsFormatUsage.ReadPixels)) return;

            material = CoreUtils.CreateEngineMaterial(shader);
            pass = new LuminancePass(material, darkBoundary, brightBoundary);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var cameraData = renderingData.cameraData;
            Camera camera = cameraData.camera;
            if (pass == null || !pass.CanSample || !cameraData.postProcessEnabled
                || cameraData.renderType != CameraRenderType.Base || !PcVisuals.UsesProposal(camera))
                return;

            if (mainCamera != camera || adaptation == null)
            {
                mainCamera = camera;
                if (!camera.TryGetComponent(out adaptation)) adaptation = camera.gameObject.AddComponent<AdaptiveBloom>();
            }

            pass.Adaptation = adaptation;
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(material);
            material = null;
            pass = null;
            mainCamera = null;
            adaptation = null;
        }

        private sealed class LuminancePass : ScriptableRenderPass
        {
            private const float SampleInterval = 0.2f;
            private static readonly Vector4 ScaleBias = new Vector4(1f, 1f, 0f, 0f);
            private static readonly ProfilingSampler ReadbackSampler = new ProfilingSampler("Bloom Adaptation Readback");

            private readonly Material material;
            private readonly float darkBoundary;
            private readonly float brightBoundary;
            private readonly Action<AsyncGPUReadbackRequest> onReadback;
            private double nextSampleTime;
            private bool pending;
            private AdaptiveBloom sampleTarget;

            public AdaptiveBloom Adaptation { private get; set; }
            public bool CanSample => !pending && Time.realtimeSinceStartupAsDouble >= nextSampleTime;

            private sealed class SampleData
            {
                public TextureHandle source;
                public Material material;
            }

            private sealed class ReadbackData
            {
                public TextureHandle pixel;
                public LuminancePass pass;
                public AdaptiveBloom target;
            }

            public LuminancePass(Material material, float darkBoundary, float brightBoundary)
            {
                this.material = material;
                this.darkBoundary = darkBoundary;
                this.brightBoundary = brightBoundary;
                onReadback = Receive;
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
                profilingSampler = new ProfilingSampler("Bloom Adaptation Luminance");
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer) return;

                var pixel = renderGraph.CreateTexture(new TextureDesc(1, 1)
                {
                    colorFormat = LuminanceFormat,
                    name = "_BloomAdaptationLuminance"
                });

                using (var builder = renderGraph.AddRasterRenderPass<SampleData>("Bloom Adaptation Luminance", out var data, profilingSampler))
                {
                    data.source = resources.activeColorTexture;
                    data.material = material;
                    builder.UseTexture(data.source);
                    builder.SetRenderAttachment(pixel, 0, AccessFlags.WriteAll);
                    builder.SetRenderFunc(static (SampleData data, RasterGraphContext context) =>
                        Blitter.BlitTexture(context.cmd, data.source, ScaleBias, data.material, 0));
                }

                using (var builder = renderGraph.AddUnsafePass<ReadbackData>("Bloom Adaptation Readback", out var data, ReadbackSampler))
                {
                    data.pixel = pixel;
                    data.pass = this;
                    data.target = Adaptation;
                    builder.UseTexture(pixel);
                    builder.AllowPassCulling(false);
                    builder.SetRenderFunc(static (ReadbackData data, UnsafeGraphContext context) =>
                        data.pass.Request(context.cmd, data.pixel, data.target));
                }
            }

            private void Request(UnsafeCommandBuffer cmd, TextureHandle pixel, AdaptiveBloom target)
            {
                pending = true;
                nextSampleTime = Time.realtimeSinceStartupAsDouble + SampleInterval;
                sampleTarget = target;
                cmd.RequestAsyncReadback((Texture)pixel, onReadback);
            }

            private void Receive(AsyncGPUReadbackRequest request)
            {
                pending = false;
                if (!request.hasError && sampleTarget != null)
                    sampleTarget.Measure(request.GetData<float>()[0], darkBoundary, brightBoundary);
                sampleTarget = null;
            }
        }
    }
}

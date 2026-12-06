using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace SpellSimulator.Rendering
{
    /// <summary>Tiñe la geometría sumergida después de los transparentes con una lectura de profundidad.</summary>
    public sealed class UnderwaterRendererFeature : ScriptableRendererFeature
    {
        [SerializeField] private Shader shader;
        private Material material;
        private UnderwaterPass pass;

        public override void Create()
        {
            CoreUtils.Destroy(material);
            material = shader != null ? CoreUtils.CreateEngineMaterial(shader) : null;
            pass = new UnderwaterPass(material);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var cameraData = renderingData.cameraData;
            if (material == null || cameraData.renderType == CameraRenderType.Overlay
                || !PcVisuals.TryGetWaterBounds(cameraData.camera, out Bounds bounds))
                return;

            pass.Bounds = bounds;
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(material);
            material = null;
        }

        private sealed class UnderwaterPass : ScriptableRenderPass
        {
            private static readonly int MinId = Shader.PropertyToID("_WaterBoundsMin");
            private static readonly int MaxId = Shader.PropertyToID("_WaterBoundsMax");
            private static readonly Vector4 ScaleBias = new Vector4(1f, 1f, 0f, 0f);
            private readonly Material material;

            public Bounds Bounds { get; set; }

            private sealed class PassData
            {
                public TextureHandle depth;
                public Material material;
            }

            public UnderwaterPass(Material material)
            {
                this.material = material;
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
                profilingSampler = new ProfilingSampler("Underwater Tint");
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                if (!resources.cameraDepthTexture.IsValid()) return;

                material.SetVector(MinId, Bounds.min);
                material.SetVector(MaxId, Bounds.max);
                using var builder = renderGraph.AddRasterRenderPass<PassData>("Underwater Tint", out var data, profilingSampler);
                data.depth = resources.cameraDepthTexture;
                data.material = material;
                builder.UseTexture(data.depth);
                builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                builder.SetRenderFunc(static (PassData passData, RasterGraphContext context) =>
                    Blitter.BlitTexture(context.cmd, passData.depth, ScaleBias, passData.material, 0));
            }
        }
    }
}

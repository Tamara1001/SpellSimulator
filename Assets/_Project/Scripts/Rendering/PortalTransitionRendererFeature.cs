using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;
using SpellSimulator.Player;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Efecto de pantalla al cruzar un portal (<see cref="PortalTransition"/>). En PC: remolino de los bordes, aberracion cromatica
    /// y aro iridiscente que entra desde afuera. En VR (<see cref="PlatformDetector.IsVR"/>): solo un vineteado de color suave,
    /// sin deformar la imagen (deformar los bordes en el visor marea). Solo se encola mientras el efecto esta activo.
    /// </summary>
    public sealed class PortalTransitionRendererFeature : ScriptableRendererFeature
    {
        [SerializeField] private Shader shader;
        [Tooltip("Ruido en grises que se repite (desordena el remolino y el brillo).")]
        [SerializeField] private Texture2D noise;
        [Tooltip("Multiplica la intensidad en PC (1 = como se diseño).")]
        [SerializeField, Range(0f, 2f)] private float pcIntensity = 1f;
        [Tooltip("Multiplica la intensidad del vineteado en VR.")]
        [SerializeField, Range(0f, 1f)] private float vrIntensity = 0.6f;

        private Material material;
        private PortalPass pass;

        public override void Create()
        {
            CoreUtils.Destroy(material);
            material = shader != null ? CoreUtils.CreateEngineMaterial(shader) : null;
            pass = new PortalPass(material);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (material == null || !Application.isPlaying) return;
            float strength = PortalTransition.Strength;
            if (strength <= 0f) return;

            var cameraData = renderingData.cameraData;
            if (cameraData.cameraType != CameraType.Game || cameraData.renderType == CameraRenderType.Overlay) return;

            bool vr = PlatformDetector.IsVR;
            pass.Setup(strength * (vr ? vrIntensity : pcIntensity), PortalTransition.Phase, vr ? 0f : 1f, noise);
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(material);
            material = null;
        }

        private sealed class PortalPass : ScriptableRenderPass
        {
            private static readonly int StrengthId = Shader.PropertyToID("_PortalStrength");
            private static readonly int PhaseId = Shader.PropertyToID("_PortalPhase");
            private static readonly int DistortId = Shader.PropertyToID("_PortalDistort");
            private static readonly int NoiseId = Shader.PropertyToID("_PortalNoise");
            private readonly Material material;

            public PortalPass(Material material)
            {
                this.material = material;
                renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
                profilingSampler = new ProfilingSampler("Portal Transition");
                requiresIntermediateTexture = true;
            }

            public void Setup(float strength, float phase, float distort, Texture noise)
            {
                material.SetFloat(StrengthId, strength);
                material.SetFloat(PhaseId, phase);
                material.SetFloat(DistortId, distort);
                material.SetTexture(NoiseId, noise != null ? noise : Texture2D.grayTexture);
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer) return;

                TextureHandle source = resources.activeColorTexture;
                var desc = renderGraph.GetTextureDesc(source);
                desc.name = "_PortalTransitionColor";
                desc.clearBuffer = false;
                TextureHandle destination = renderGraph.CreateTexture(desc);

                renderGraph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, destination, material, 0), "Portal Transition");
                resources.cameraColor = destination;
            }
        }
    }
}

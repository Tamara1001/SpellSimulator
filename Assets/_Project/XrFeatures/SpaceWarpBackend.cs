using SpellSimulator.Rendering;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace SpellSimulator.XrFeatures
{
    /// <summary>
    /// spacewarp (KI-253): conecta <see cref="AppSpaceWarp"/> con la feature «Application SpaceWarp» del paquete OpenXR de Unity
    /// (<see cref="SpaceWarpFeature"/>, extensión XR_FB_space_warp; viene en com.unity.xr.openxr 1.15+, sin paquetes de Meta). Hay que
    /// prenderla una vez en Project Settings → XR Plug-in Management → OpenXR → Android → «Application SpaceWarp» (y Vulkan como única API
    /// gráfica): ver Docs/handoff_pc2/PC1_PENDIENTE.md, «TANDA SPACEWARP». Si está apagada no se registra nada.
    /// </summary>
    public sealed class SpaceWarpBackend : AppSpaceWarp.IBackend
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            if (Application.isEditor || Application.platform != RuntimePlatform.Android) return;
            OpenXRSettings settings = OpenXRSettings.Instance;
            SpaceWarpFeature feature = settings != null ? settings.GetFeature<SpaceWarpFeature>() : null;
            if (feature == null || !feature.enabled) return;
            AppSpaceWarp.SetBackend(new SpaceWarpBackend());
        }

        private bool supported;

        // Se pregunta hasta que da sí (la instancia de OpenXR puede crearse después de registrar el backend); después queda guardado.
        public bool Supported => supported || (supported = OpenXRRuntime.IsExtensionEnabled(SpaceWarpFeature.k_OpenXRRequestedExtensions));

        public bool SetEnabled(bool on) => SpaceWarpFeature.SetSpaceWarp(on);

        public void SetAppSpacePose(Vector3 position, Quaternion rotation)
        {
            SpaceWarpFeature.SetAppSpacePosition(position);
            SpaceWarpFeature.SetAppSpaceRotation(rotation);
        }
    }
}

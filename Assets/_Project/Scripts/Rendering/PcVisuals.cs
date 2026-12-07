using UnityEngine;
using SpellSimulator.Player;
using SpellSimulator.Reactions;

namespace SpellSimulator.Rendering
{
    /// <summary>Controla la propuesta visual de PC y ubica el volumen de agua de la cámara.</summary>
    public static class PcVisuals
    {
        private static bool proposal = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => proposal = true;

        public static void SetProposal(bool enabled)
        {
            if (proposal == enabled) return;
            proposal = enabled;

            // La comparativa también cambia el Volume al pausar el juego para capturar.
            Camera camera = Camera.main;
            if (camera != null && camera.TryGetComponent<AdaptiveBloom>(out var bloom))
                bloom.RefreshVolume();
        }

        internal static bool ProposalEnabled => proposal && Application.isPlaying && !PlatformDetector.IsVR;
        internal static bool UsesProposal(Camera camera) => ProposalEnabled && camera != null
            && camera.cameraType == CameraType.Game && camera == Camera.main;

        public static bool TryGetWaterBounds(Camera camera, out Bounds waterBounds)
        {
            waterBounds = default;
            if (!UsesProposal(camera))
                return false;

            Vector3 view = camera.transform.position;
            float surface = view.y;
            var bodies = WaterVolume.All;
            for (int i = 0; i < bodies.Count; i++)
            {
                Bounds bounds = bodies[i].Bounds;
                if (bounds.max.y <= surface || !bounds.Contains(view)) continue;
                surface = bounds.max.y;
                waterBounds = bounds;
            }
            return surface > view.y;
        }
    }
}

using UnityEngine;
using SpellSimulator.Player;
using SpellSimulator.Reactions;

namespace SpellSimulator.Rendering
{
    /// <summary>Determina el volumen de agua de la cámara de juego para el render de PC.</summary>
    public static class PcVisuals
    {
        private static bool proposal = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => proposal = true;

        public static void SetProposal(bool enabled) => proposal = enabled;

        public static bool TryGetWaterBounds(Camera camera, out Bounds waterBounds)
        {
            waterBounds = default;
            if (!proposal || !Application.isPlaying || PlatformDetector.IsVR
                || camera == null || camera.cameraType != CameraType.Game || camera != Camera.main)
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

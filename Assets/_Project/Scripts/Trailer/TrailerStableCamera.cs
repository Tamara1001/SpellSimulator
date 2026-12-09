using UnityEngine;

namespace SpellSimulator.Trailer
{
    /// <summary>
    /// Cámara de las tomas de VR del trailer (Docs/TRAILER_PLAN.md, parte 5): sigue la cabeza del visor suavizada y sin rolido, así el
    /// video no tiembla con los movimientos chicos de la cabeza. Se dibuja encima de la cámara del visor (más profundidad) y copia su
    /// máscara (el cuerpo propio sigue oculto). Corre después de todo lo que mueve al jugador.
    /// </summary>
    [DefaultExecutionOrder(10020)]
    public sealed class TrailerStableCamera : MonoBehaviour
    {
        /// <summary>Cuánto sigue a la cabeza por segundo: posición y giro (más alto = más pegada, más temblor).</summary>
        public const float PositionRate = 10f, RotationRate = 5f;

        private Transform head;
        private Camera source;
        private Camera cam;

        public Camera Camera => cam;

        /// <summary>Crea la cámara estabilizada que sigue a <paramref name="headCamera"/>.</summary>
        public static TrailerStableCamera Create(Camera headCamera, float fov, Transform parent)
        {
            if (headCamera == null) return null;
            var go = new GameObject("TrailerCamaraEstable");
            go.transform.SetParent(parent, false);
            var stable = go.AddComponent<TrailerStableCamera>();
            stable.head = headCamera.transform;
            stable.source = headCamera;
            stable.cam = go.AddComponent<Camera>();
            stable.cam.cullingMask = headCamera.cullingMask;
            stable.cam.nearClipPlane = headCamera.nearClipPlane;
            stable.cam.farClipPlane = headCamera.farClipPlane;
            stable.cam.clearFlags = headCamera.clearFlags;
            stable.cam.backgroundColor = headCamera.backgroundColor;
            stable.cam.fieldOfView = fov > 1f ? fov : 75f;
            stable.cam.depth = headCamera.depth + 10f;
            stable.cam.stereoTargetEye = StereoTargetEyeMask.None;
            go.transform.SetPositionAndRotation(stable.head.position, Quaternion.LookRotation(stable.head.forward, Vector3.up));
            return stable;
        }

        private void LateUpdate()
        {
            if (head == null) return;
            Pose next = TrailerMath.Stabilize(new Pose(transform.position, transform.rotation), head.position, head.rotation,
                Time.deltaTime, PositionRate, RotationRate);
            transform.SetPositionAndRotation(next.position, next.rotation);
        }
    }
}

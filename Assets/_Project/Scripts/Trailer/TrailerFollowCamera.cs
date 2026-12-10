using UnityEngine;
using UnityEngine.Rendering.Universal;
using SpellSimulator.Core;

namespace SpellSimulator.Trailer
{
    /// <summary>
    /// Cámara de tercera persona que sigue a Tamara mientras graba la partida (Docs/TRAILER_GUION.md) y dibuja en una RenderTexture de
    /// 1920×1080 que graba el Editor aparte (no toca lo que se ve en pantalla). Va sobre el hombro, un poco atrás y arriba, mira un
    /// poco adelante de la cabeza y se acerca si hay una pared entre la cabeza y ella (no atraviesa nada). Suave, para que no maree.
    /// </summary>
    [DefaultExecutionOrder(10030)]
    public sealed class TrailerFollowCamera : MonoBehaviour
    {
        public const int Width = 1920, Height = 1080;
        /// <summary>Atrás, arriba y al costado de la cabeza (m), y cuánto mira adelante.</summary>
        private const float Back = 2.6f, Up = 0.55f, Side = 0.55f, LookAhead = 2f;
        /// <summary>Radio de la esfera que busca paredes y lo que queda separado de ellas (m).</summary>
        private const float Probe = 0.3f;
        private const float PosSharpness = 6f, RotSharpness = 5f, Fov = 50f;

        public RenderTexture Texture { get; private set; }
        private Camera cam;
        private bool placed;
        private int mask;

        public static TrailerFollowCamera Create(Transform parent)
        {
            Camera main = Camera.main;
            if (main == null) return null;
            var go = new GameObject("TrailerFollowCamera");
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<TrailerFollowCamera>();
            f.cam = go.AddComponent<Camera>();
            f.cam.CopyFrom(main);
            f.cam.fieldOfView = Fov;
            f.cam.nearClipPlane = 0.05f;
            f.cam.cullingMask = main.cullingMask & ~LayerMask.GetMask("FirstPersonArms");
            f.Texture = new RenderTexture(Width, Height, 24) { name = "TrailerFollow", antiAliasing = 2 };
            f.cam.targetTexture = f.Texture;
            var data = go.GetComponent<UniversalAdditionalCameraData>();
            if (data == null) data = go.AddComponent<UniversalAdditionalCameraData>();
            var mainData = main.GetComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = mainData == null || mainData.renderPostProcessing;
            data.antialiasing = mainData != null ? mainData.antialiasing : AntialiasingMode.None;
            f.mask = ~LayerMask.GetMask("Player", "LocalAvatar", "FirstPersonArms", "Canvas", "Debris", "Ignore Raycast");
            return f;
        }

        private void OnEnable() => placed = false;

        private void OnDestroy()
        {
            if (Texture != null) { Texture.Release(); Destroy(Texture); }
        }

        private void LateUpdate()
        {
            IPlayerContext player = PlayerRegistry.Local;
            if (player == null || player.Head == null || cam == null) return;
            Transform head = player.Head;
            Quaternion yaw = Quaternion.Euler(0f, head.eulerAngles.y, 0f);
            Vector3 from = head.position;
            Vector3 want = from + yaw * new Vector3(Side, Up, -Back);
            Vector3 dir = want - from;
            float dist = dir.magnitude;
            if (Physics.SphereCast(from, Probe, dir / dist, out RaycastHit hit, dist, mask, QueryTriggerInteraction.Ignore))
                want = from + dir / dist * Mathf.Max(0.4f, hit.distance - 0.05f);
            Vector3 look = from + yaw * Vector3.forward * LookAhead - Vector3.up * 0.3f;
            Quaternion rot = Quaternion.LookRotation(look - want, Vector3.up);
            if (!placed) { transform.SetPositionAndRotation(want, rot); placed = true; return; }
            float dt = Time.deltaTime;
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-PosSharpness * dt)),
                Quaternion.Slerp(transform.rotation, rot, 1f - Mathf.Exp(-RotSharpness * dt)));
        }
    }
}

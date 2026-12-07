using SpellSimulator.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;

namespace SpellSimulator.World
{
    /// <summary>
    /// Espejo plano (espejo de pie WHA, W4; sirve también de base para «ver el otro lado» de los portales). Va en la malla de la
    /// luna, con material <c>SpellSimulator/MirrorSurface</c>; el plano es el de este transform y su normal, <c>transform.forward</c>.
    /// Dibuja el reflejo con una cámara propia por ojo (una en PC) a una RenderTexture, solo si el jugador está adelante, a menos
    /// de <see cref="maxDistance"/> m y la luna entra en su vista. En VR: resolución baja, sin sombras ni contorno por pantalla y
    /// niebla/lejanía corta (decidido con Tamara: reflejo real con ahorro en Quest). El avatar local (capa LocalAvatar, oculto
    /// para la cámara del jugador) sí se ve en el reflejo; los brazos de primera persona y la UI, no.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class PlanarMirror : MonoBehaviour
    {
        [SerializeField, Tooltip("Más lejos que esto (m) el reflejo se apaga y queda el color pintado.")]
        private float maxDistance = MirrorMath.DefaultMaxDistance;
        [SerializeField, Tooltip("Corre el plano de recorte hacia adelante (m) para que la luna y el marco no se reflejen a sí mismos.")]
        private float clipOffset = 0.02f;
        [SerializeField, Tooltip("Lejanía de la cámara del reflejo (m).")]
        private float farClip = 30f;
        [SerializeField, Tooltip("Lejanía en VR (m).")]
        private float farClipVr = 18f;

        private static readonly int MirrorTexL = Shader.PropertyToID("_MirrorTexL");
        private static readonly int MirrorTexR = Shader.PropertyToID("_MirrorTexR");
        private static readonly int MirrorOn = Shader.PropertyToID("_MirrorOn");

        private readonly Camera[] eyes = new Camera[2];
        private readonly RenderTexture[] targets = new RenderTexture[2];
        private readonly Plane[] frustum = new Plane[6];
        private Renderer pane;
        private MaterialPropertyBlock block;
        private int avatarMask, hiddenMask;
        private float fade;
        private int activeEyes;

        /// <summary>¿Se dibujó el reflejo en el último cuadro?</summary>
        public bool IsRendering => activeEyes > 0;

        /// <summary>Textura del reflejo del ojo izquierdo (o la única en PC); null si nunca se dibujó.</summary>
        public RenderTexture Texture => targets[0];

        private void Awake()
        {
            pane = GetComponent<Renderer>();
            pane.shadowCastingMode = ShadowCastingMode.Off;
            block = new MaterialPropertyBlock();
            avatarMask = MaskOf("LocalAvatar");
            hiddenMask = MaskOf("FirstPersonArms") | MaskOf("UI");
        }

        private static int MaskOf(string layer)
        {
            int i = LayerMask.NameToLayer(layer);
            return i >= 0 ? 1 << i : 0;
        }

        private void OnEnable()
        {
            Application.onBeforeRender += Prepare;
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            RenderPipelineManager.endCameraRendering += OnEndCamera;
        }

        private void OnDisable()
        {
            Application.onBeforeRender -= Prepare;
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            SetEyes(0);
            fade = 0f;
            Apply();
        }

        private void OnDestroy()
        {
            for (int i = 0; i < 2; i++)
            {
                if (eyes[i] != null) Destroy(eyes[i].gameObject);
                if (targets[i] != null) { targets[i].Release(); Destroy(targets[i]); }
            }
        }

        /// <summary>Decide y prepara el reflejo de este cuadro (lo llama Unity antes de dibujar, ya con la pose del visor).</summary>
        public void Prepare()
        {
            if (!Application.isPlaying || pane == null) return;
            Camera main = Camera.main;
            if (main == null) { SetEyes(0); return; }

            Vector3 normal = transform.forward, center = pane.bounds.center;
            GeometryUtility.CalculateFrustumPlanes(main, frustum);
            bool inView = GeometryUtility.TestPlanesAABB(frustum, pane.bounds);
            Vector3 viewer = main.transform.position;
            bool on = MirrorMath.ShouldRender(viewer, center, normal, maxDistance, inView);
            fade = MirrorMath.Fade(fade, on, Time.unscaledDeltaTime);
            bool draw = fade > 0f && inView && Vector3.Dot(viewer - center, normal) > MirrorMath.MinFrontDistance;

            bool stereo = PlatformDetector.IsVR && main.stereoEnabled;
            int count = draw ? (stereo ? 2 : 1) : 0;
            SetEyes(count);
            if (count > 0)
            {
                Matrix4x4 reflect = MirrorMath.Reflection(transform.position, normal);
                int w = stereo ? XRSettings.eyeTextureWidth : main.pixelWidth;
                int h = stereo ? XRSettings.eyeTextureHeight : main.pixelHeight;
                Vector2Int size = MirrorMath.TextureSize(w, h, PlatformDetector.IsVR);
                for (int i = 0; i < count; i++)
                {
                    Matrix4x4 view, proj;
                    if (stereo)
                    {
                        var eye = i == 0 ? Camera.StereoscopicEye.Left : Camera.StereoscopicEye.Right;
                        view = main.GetStereoViewMatrix(eye);
                        proj = main.GetStereoProjectionMatrix(eye);
                    }
                    else
                    {
                        view = main.worldToCameraMatrix;
                        proj = main.projectionMatrix;
                    }
                    RenderEye(i, main, view * reflect, proj, normal, size);
                }
            }
            Apply();
        }

        private void RenderEye(int i, Camera main, Matrix4x4 view, Matrix4x4 proj, Vector3 normal, Vector2Int size)
        {
            Camera cam = EnsureEye(i);
            RenderTexture rt = targets[i];
            if (rt == null || rt.width != size.x || rt.height != size.y)
            {
                if (rt != null) { cam.targetTexture = null; rt.Release(); Destroy(rt); }
                rt = targets[i] = new RenderTexture(size.x, size.y, 16, RenderTextureFormat.ARGB32)
                {
                    name = $"Espejo_{name}_{i}", hideFlags = HideFlags.DontSave, antiAliasing = 1,
                };
                rt.Create();
            }
            cam.targetTexture = rt;

            // Pose aproximada para LOD y niebla: el ojo reflejado. La vista real es la matriz de abajo.
            Matrix4x4 camToWorld = view.inverse;
            cam.transform.SetPositionAndRotation(camToWorld.GetColumn(3),
                Quaternion.LookRotation(-(Vector3)camToWorld.GetColumn(2), camToWorld.GetColumn(1)));
            cam.worldToCameraMatrix = view;
            cam.projectionMatrix = proj;
            cam.cullingMatrix = proj * view;
            cam.projectionMatrix = cam.CalculateObliqueMatrix(MirrorMath.CameraSpacePlane(view, transform.position, normal, clipOffset));
            cam.cullingMask = (main.cullingMask | avatarMask) & ~hiddenMask;
            cam.backgroundColor = main.backgroundColor;
            cam.clearFlags = main.clearFlags;
            cam.farClipPlane = PlatformDetector.IsVR ? farClipVr : farClip;
        }

        private Camera EnsureEye(int i)
        {
            if (eyes[i] != null) return eyes[i];
            var go = new GameObject($"EspejoCamara_{i}") { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetParent(transform, false);
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.depth = -50;
            cam.stereoTargetEye = StereoTargetEyeMask.None;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.useOcclusionCulling = false;
            cam.nearClipPlane = 0.02f;
            bool vr = PlatformDetector.IsVR;
            // En VR el tipo Reflection saltea el contorno por pantalla (OutlineRendererFeature), que pide profundidad y normales.
            cam.cameraType = vr ? CameraType.Reflection : CameraType.Game;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderShadows = !vr;
            data.renderPostProcessing = false;
            data.requiresColorOption = CameraOverrideOption.Off;
            data.requiresDepthOption = vr ? CameraOverrideOption.Off : CameraOverrideOption.UsePipelineSettings;
            data.antialiasing = AntialiasingMode.None;
            eyes[i] = cam;
            return cam;
        }

        private void SetEyes(int count)
        {
            activeEyes = count;
            for (int i = 0; i < 2; i++)
                if (eyes[i] != null) eyes[i].enabled = i < count;
        }

        private void Apply()
        {
            if (pane == null) return;
            pane.GetPropertyBlock(block);
            block.SetFloat(MirrorOn, activeEyes > 0 ? fade : 0f);
            if (targets[0] != null)
            {
                block.SetTexture(MirrorTexL, targets[0]);
                block.SetTexture(MirrorTexR, activeEyes > 1 && targets[1] != null ? targets[1] : targets[0]);
            }
            pane.SetPropertyBlock(block);
        }

        // La reflexión invierte el giro de las caras: mientras dibujan estas cámaras, se invierte el culling.
        private void OnBeginCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam == eyes[0] || cam == eyes[1]) GL.invertCulling = true;
        }

        private void OnEndCamera(ScriptableRenderContext context, Camera cam)
        {
            if (cam == eyes[0] || cam == eyes[1]) GL.invertCulling = false;
        }
    }
}

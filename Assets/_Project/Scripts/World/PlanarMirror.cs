using SpellSimulator.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpellSimulator.World
{
    /// <summary>
    /// Espejo plano (espejo de pie WHA, W4; sirve también de base para «ver el otro lado» de los portales). Va en la malla de la
    /// luna (óvalo con uv 0–1 en su caja, mirando a +Z local), con material <c>SpellSimulator/MirrorSurface</c>; el plano es el de
    /// este transform y su normal, <c>transform.forward</c>.
    /// <para>Cómo dibuja (tanda espejo, 2026-12-07; antes: reflexión de la vista entera, que en el visor se veía mal y pesaba):
    /// una cámara en el <b>ojo reflejado</b>, mirando perpendicular a la luna, con un frustum descentrado que pasa justo por la
    /// luna (<see cref="MirrorPortalMath"/>). La textura cubre solo la luna y el shader la lee con la uv de la malla: no depende
    /// de las matrices del visor, no hay culling invertido y el plano cercano es la luna misma.</para>
    /// <para>Costo: solo si el jugador está adelante, cerca y la luna entra en su vista. Calidad por distancia: en VR, un
    /// reflejo por ojo solo de cerca, de lejos una textura chica (borrosa) cada dos cuadros, nunca sombras ni contorno; en PC,
    /// más resolución. El avatar local (capa LocalAvatar, oculto para la cámara del jugador) sí se ve; los brazos de primera
    /// persona y la UI, no.</para>
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class PlanarMirror : MonoBehaviour
    {
        [SerializeField, Tooltip("Más lejos que esto (m) el reflejo se apaga y queda el color pintado (PC).")]
        private float maxDistance = MirrorMath.DefaultMaxDistance;
        [SerializeField, Tooltip("Lo mismo en VR (m).")]
        private float maxDistanceVr = MirrorPortalMath.DefaultMaxDistanceVr;
        [SerializeField, Tooltip("Corre el plano cercano hacia adelante (m) para que la luna y el marco no se reflejen a sí mismos.")]
        private float clipOffset = 0.02f;
        [SerializeField, Tooltip("Profundidad del reflejo detrás de la luna (m).")]
        private float farClip = 30f;
        [SerializeField, Tooltip("Lo mismo en VR (m): el cuarto de la torre entra entero.")]
        private float farClipVr = 10f;

        private static readonly int MirrorTexL = Shader.PropertyToID("_MirrorTexL");
        private static readonly int MirrorTexR = Shader.PropertyToID("_MirrorTexR");
        private static readonly int MirrorOn = Shader.PropertyToID("_MirrorOn");

        private readonly Camera[] eyes = new Camera[2];
        private readonly UniversalAdditionalCameraData[] eyeData = new UniversalAdditionalCameraData[2];
        private readonly RenderTexture[] targets = new RenderTexture[2];
        private readonly Plane[] frustum = new Plane[6];
        private Renderer pane;
        private MaterialPropertyBlock block;
        private Vector3 localCenter;
        private Vector2 localHalf = new Vector2(0.3f, 0.4f);
        private int avatarMask, hiddenMask;
        private float fade;
        private int activeEyes;
        private int lastRenderFrame = int.MinValue / 2;
        private MirrorTier tier = MirrorTier.Off;

        /// <summary>¿Se ve el reflejo (en el último cuadro preparado)?</summary>
        public bool IsRendering => activeEyes > 0;

        /// <summary>Textura del reflejo del ojo izquierdo (o la única); null si nunca se dibujó.</summary>
        public RenderTexture Texture => targets[0];

        /// <summary>Nivel de calidad actual (Off si no se dibuja).</summary>
        public MirrorTier Tier => tier;

        private void Awake()
        {
            pane = GetComponent<Renderer>();
            pane.shadowCastingMode = ShadowCastingMode.Off;
            block = new MaterialPropertyBlock();
            avatarMask = MaskOf("LocalAvatar");
            hiddenMask = MaskOf("FirstPersonArms") | MaskOf("UI");
            var filter = GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh != null)
            {
                Bounds b = filter.sharedMesh.bounds;
                localCenter = new Vector3(b.center.x, b.center.y, 0f);
                localHalf = new Vector2(Mathf.Max(0.01f, b.extents.x), Mathf.Max(0.01f, b.extents.y));
            }
        }

        private static int MaskOf(string layer)
        {
            int i = LayerMask.NameToLayer(layer);
            return i >= 0 ? 1 << i : 0;
        }

        private void OnEnable() => Application.onBeforeRender += Prepare;

        private void OnDisable()
        {
            Application.onBeforeRender -= Prepare;
            SetEyes(0, false);
            fade = 0f;
            tier = MirrorTier.Off;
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
            if (main == null) { SetEyes(0, false); return; }

            bool vr = PlatformDetector.IsVR;
            Vector3 normal = transform.forward;
            Vector3 center = transform.TransformPoint(localCenter);
            GeometryUtility.CalculateFrustumPlanes(main, frustum);
            bool inView = GeometryUtility.TestPlanesAABB(frustum, pane.bounds);
            Transform head = main.transform;
            Vector3 viewer = head.position;
            // Ejes y semiejes de la luna en el mundo (con la escala y la inclinación del marco).
            Vector3 rightW = transform.TransformVector(new Vector3(localHalf.x, 0f, 0f));
            Vector3 upW = transform.TransformVector(new Vector3(0f, localHalf.y, 0f));
            Vector2 half = new Vector2(rightW.magnitude, upW.magnitude);
            Vector3 right = rightW / half.x, up = upW / half.y;
            // Distancias al punto de la luna más cercano, no al centro (espejo11: la luna de cuerpo entero es alta).
            Vector3 nearest = MirrorPortalMath.NearestPointOnPane(viewer, center, right, up, half);
            bool on = MirrorMath.ShouldRender(viewer, nearest, normal, vr ? maxDistanceVr : maxDistance, inView);
            fade = MirrorMath.Fade(fade, on, Time.unscaledDeltaTime);
            bool draw = fade > 0f && inView && Vector3.Dot(viewer - center, normal) > MirrorMath.MinFrontDistance;
            tier = draw ? MirrorPortalMath.Tier(Vector3.Distance(viewer, nearest), vr, tier) : MirrorTier.Off;
            if (tier == MirrorTier.Off) { SetEyes(0, false); Apply(); return; }

            // En WebGL, las calidades del visor (textura chica, sin sombras): el navegador corre en un solo hilo.
            MirrorQuality q = MirrorPortalMath.Quality(tier, vr || PlatformDetector.IsWebGL);
            bool stereo = q.Stereo && vr && main.stereoEnabled;
            int count = stereo ? 2 : 1;
            Vector2Int size = MirrorPortalMath.PortalTextureSize(q.Height, half.x / half.y);

            bool fresh = count != activeEyes || NeedsTexture(0, size) || (stereo && NeedsTexture(1, size));
            bool render = fresh || MirrorPortalMath.ShouldRefresh(Time.frameCount, lastRenderFrame, q.Interval);
            if (render)
            {
                lastRenderFrame = Time.frameCount;
                float separation = main.stereoSeparation > 0.04f ? main.stereoSeparation : MirrorPortalMath.DefaultEyeSeparation;
                for (int i = 0; i < count; i++)
                {
                    Vector3 eye = stereo ? viewer + head.right * (i == 0 ? -0.5f : 0.5f) * separation : viewer;
                    RenderEye(i, main, MirrorPortalMath.ReflectPoint(eye, center, normal), center, right, up, normal, half, size, q.Shadows, vr);
                }
            }
            SetEyes(count, render);
            Apply();
        }

        private bool NeedsTexture(int i, Vector2Int size) => targets[i] == null || targets[i].width != size.x || targets[i].height != size.y;

        private void RenderEye(int i, Camera main, Vector3 eye, Vector3 center, Vector3 right, Vector3 up, Vector3 normal,
            Vector2 half, Vector2Int size, bool shadows, bool vr)
        {
            Camera cam = EnsureEye(i, vr);
            if (NeedsTexture(i, size))
            {
                cam.targetTexture = null;
                if (targets[i] != null) { targets[i].Release(); Destroy(targets[i]); }
                targets[i] = new RenderTexture(size.x, size.y, 16, RenderTextureFormat.ARGB32)
                {
                    name = $"Espejo_{name}_{i}", hideFlags = HideFlags.DontSave, antiAliasing = 1,
                    filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                };
                targets[i].Create();
            }
            cam.targetTexture = targets[i];

            // El ojo reflejado está detrás de la luna y mira hacia adelante (a +normal): ve el lado de acá a través de la luna.
            // Su derecha (Cross(up, normal)) es el +X local de la luna, así que la textura se lee con la uv de la malla tal cual.
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(normal, up));
            float distance = Mathf.Max(1e-3f, Vector3.Dot(center - eye, normal));
            float near = distance + clipOffset;
            float far = near + (vr ? farClipVr : farClip);
            Vector4 f = MirrorPortalMath.OffAxis(eye, center, right, up, normal, half, near);
            cam.nearClipPlane = near;
            cam.farClipPlane = far;
            cam.projectionMatrix = Matrix4x4.Frustum(f.x, f.y, f.z, f.w, near, far);
            cam.cullingMask = (main.cullingMask | avatarMask) & ~hiddenMask;
            cam.backgroundColor = main.backgroundColor;
            cam.clearFlags = main.clearFlags;
            eyeData[i].renderShadows = shadows;
        }

        private Camera EnsureEye(int i, bool vr)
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
            // En VR el tipo Reflection saltea el contorno por pantalla (OutlineRendererFeature), que pide profundidad y normales.
            cam.cameraType = vr ? CameraType.Reflection : CameraType.Game;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderShadows = !vr;
            data.renderPostProcessing = false;
            data.requiresColorOption = CameraOverrideOption.Off;
            data.requiresDepthOption = vr ? CameraOverrideOption.Off : CameraOverrideOption.UsePipelineSettings;
            data.antialiasing = AntialiasingMode.None;
            eyes[i] = cam;
            eyeData[i] = data;
            return cam;
        }

        /// <summary><paramref name="count"/> reflejos visibles; las cámaras dibujan solo si <paramref name="render"/> (si no, queda la textura anterior).</summary>
        private void SetEyes(int count, bool render)
        {
            activeEyes = count;
            for (int i = 0; i < 2; i++)
                if (eyes[i] != null) eyes[i].enabled = render && i < count;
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
    }
}

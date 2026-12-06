using UnityEngine;
using SpellSimulator.Learning;

namespace SpellSimulator.Player
{
    /// <summary>Vista FPS para PC. En VR no hace nada: el tracking del casco mueve la camara.</summary>
    [RequireComponent(typeof(PlayerInputReader))]
    public class PlayerLook : MonoBehaviour
    {
        [Header("References")]
        [SerializeField, Tooltip("Transform de la camara (o el pivot de Cinemachine).")]
        private Transform cameraTransform;

        [Header("Settings")]
        [SerializeField] private float lookSensitivity = 0.2f;
        [SerializeField, Tooltip("Multiplicador de sensibilidad mientras se dibuja, para mas precision.")]
        private float drawingSensitivityMultiplier = 0.6f;
        [SerializeField] private float topClamp = 85f;
        [SerializeField] private float bottomClamp = -85f;

        [Header("Zoom (X mantenido, PC)")]
        [SerializeField, Tooltip("Campo de vision (grados) mientras se mantiene el zoom.")]
        private float zoomFov = 22f;
        [SerializeField, Tooltip("Velocidad (grados/s) con que el campo de vision baja y vuelve.")]
        private float zoomSpeed = 160f;

        /// <summary>Grados de cada giro a saltos en VR.</summary>
        public const float VrSnapTurnDegrees = 45f;
        private const float VrSmoothTurnSpeed = 100f, VrSmoothDeadZone = 0.2f;

        private PlayerInputReader inputReader;
        private ObjectMover objectMover;
        private PlayerInteractor interactor;
        private Camera mainCamera;
        private Rigidbody body;
        private float baseFov;
        private float currentFov;
        private float pitch;

        private void Awake()
        {
            inputReader = GetComponent<PlayerInputReader>();
            objectMover = GetComponent<ObjectMover>();
            interactor = GetComponent<PlayerInteractor>();
            mainCamera = Camera.main;
            if (mainCamera != null)
            {
                baseFov = mainCamera.fieldOfView;
                currentFov = baseFov;
            }
            if (cameraTransform == null) Debug.LogWarning("[PlayerLook] Falta asignar el CameraTransform.", this);
        }

        private void Update()
        {
            if (PlatformDetector.IsVR)
            {
                HandleVrTurn();
                return;
            }
            UpdateZoom();

            if (cameraTransform == null || !PlatformDetector.IsLookCaptured) return;
            // Clic derecho + G: el mouse rota el objeto sostenido y la vista queda quieta.
            if (objectMover != null && objectMover.IsRotating) return;
            // Manipulando una perilla o deslizador: el mouse mueve el control y la vista queda quieta.
            if (interactor != null && interactor.IsManipulating) return;

            float sensitivity = inputReader.IsUsingTool ? lookSensitivity * drawingSensitivityMultiplier : lookSensitivity;
            // Con zoom la sensibilidad baja en la misma proporcion que el campo de vision (mas precision).
            if (mainCamera != null && baseFov > 0f) sensitivity *= currentFov / baseFov;
            // Opcion del jugador (0.3 a 2.5), guardada en PlayerPrefs.
            sensitivity *= PlayerSettings.LookSensitivity;
            // El delta del mouse ya depende del framerate: multiplicarlo por deltaTime agrega latencia.
            Vector2 look = inputReader.LookValue * sensitivity;

            transform.Rotate(Vector3.up * look.x);
            // Mouse hacia arriba mira hacia arriba (signo invertido respecto del delta); InvertY lo da vuelta.
            float pitchSign = PlayerSettings.InvertY ? 1f : -1f;
            pitch = Mathf.Clamp(pitch + pitchSign * look.y, bottomClamp, topClamp);
            cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        /// <summary>Vuelve a mirar al horizonte (lo usa el teletransporte del Duelo, PVP-13).</summary>
        public void ResetPitch()
        {
            pitch = 0f;
            if (cameraTransform != null && !PlatformDetector.IsVR) cameraTransform.localRotation = Quaternion.identity;
        }

        /// <summary>
        /// VR: giro con el stick derecho a los costados, a saltos (por defecto, comodo) o suave segun
        /// <see cref="PlayerSettings.VrSmoothTurn"/>. Si la mano lleva algo con paginas, el stick pasa la pagina (lo hace el interactor).
        /// </summary>
        private void HandleVrTurn()
        {
            float degrees;
            if (PlayerSettings.VrSmoothTurn)
            {
                Vector2 stick = inputReader.VrStickRight;
                float x = Mathf.Abs(stick.x);
                if (x < VrSmoothDeadZone || x < Mathf.Abs(stick.y)) return;
                degrees = Mathf.Sign(stick.x) * Mathf.InverseLerp(VrSmoothDeadZone, 1f, x) * VrSmoothTurnSpeed * Time.deltaTime;
            }
            else
            {
                if (inputReader.VrFlickX == 0) return;
                degrees = inputReader.VrFlickX * VrSnapTurnDegrees;
            }
            if ((interactor != null && (interactor.HoldsPageable || interactor.IsManipulating))
                || (Grimoire.Instance != null && Grimoire.Instance.IsOpen)) return;
            Camera cam = Camera.main;
            Vector3 pivot = cam != null ? cam.transform.position : transform.position;
            if (body == null) body = GetComponent<Rigidbody>();
            if (movement == null) movement = GetComponent<PlayerMovement>();
            // Se gira la pose fisica (no la interpolada): con giro suave, escribir la del transform frenaria la caminata.
            Vector3 physical = body != null ? body.position : transform.position;
            Quaternion physicalRotation = body != null ? body.rotation : transform.rotation;
            // Giro alrededor de la cabeza SOLO en XZ (la altura del cuerpo no cambia por girar).
            Vector3 turned = VrRigMath.RotateAroundHead(physical, pivot, degrees);
            // En terreno irregular el desplazamiento lateral puede dejar la capsula dentro de la pendiente: se la re-apoya.
            float lift = LiftAboveGround(turned) - turned.y;
            if (lift > 0f) turned.y += lift;
            Quaternion turn = Quaternion.AngleAxis(degrees, Vector3.up);
            transform.RotateAround(pivot, Vector3.up, degrees);
            if (lift > 0f) transform.position += Vector3.up * lift;
            if (body != null)
            {
                body.position = turned;
                body.rotation = turn * physicalRotation;
                body.angularVelocity = Vector3.zero;
                if (lift > 0f && body.linearVelocity.y < 0f) body.linearVelocity = new Vector3(body.linearVelocity.x, 0f, body.linearVelocity.z);
            }
        }

        private PlayerMovement movement;
        private CapsuleCollider capsule;
        private static readonly RaycastHit[] GroundHits = new RaycastHit[8];

        /// <summary>
        /// Altura minima del centro del cuerpo (en la posicion dada) para que los pies no queden bajo el piso:
        /// SphereCast hacia abajo desde un poco mas arriba del centro, sin contar los colliders del propio jugador.
        /// </summary>
        private float LiftAboveGround(Vector3 center)
        {
            if (capsule == null)
                foreach (var c in GetComponentsInChildren<CapsuleCollider>())
                    if (c.enabled && !c.isTrigger) { capsule = c; break; }
            float radius = capsule != null ? Mathf.Min(capsule.radius, 0.3f) * 0.9f : 0.25f;
            float feet = movement != null ? movement.FeetOffset : 1f;
            const float up = 0.6f;
            Vector3 origin = center + Vector3.up * up;
            int count = Physics.SphereCastNonAlloc(origin, radius, Vector3.down, GroundHits, up + feet + 0.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit h = GroundHits[i];
                if (h.collider == null || h.collider.transform.IsChildOf(transform) || h.distance <= 0f) continue;
                if (h.distance < best) best = h.distance;
            }
            if (float.IsPositiveInfinity(best)) return center.y;
            return VrRigMath.LiftAbove(center.y, VrRigMath.CenterYFromSphereHit(origin.y, best, feet, radius));
        }

        /// <summary>Baja el campo de vision mientras se mantiene X y lo devuelve al soltar. Solo PC.</summary>
        private void UpdateZoom()
        {
            if (mainCamera == null || baseFov <= 0f) return;
            float target = inputReader.IsZooming ? zoomFov : baseFov;
            currentFov = Mathf.MoveTowards(currentFov, target, zoomSpeed * Time.deltaTime);
            mainCamera.fieldOfView = currentFov;
        }
    }
}

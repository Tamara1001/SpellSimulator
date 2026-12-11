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
                // PC: el campo de vision sale de Ajustes → Video (65 por defecto); en VR lo fija el visor y este valor no se usa.
                baseFov = PlatformDetector.IsVR ? mainCamera.fieldOfView : PlayerSettings.FieldOfView;
                currentFov = baseFov;
                if (!PlatformDetector.IsVR) mainCamera.fieldOfView = baseFov;
            }
            if (cameraTransform == null) Debug.LogWarning("[PlayerLook] Falta asignar el CameraTransform.", this);
        }

        private void OnEnable() => PlayerSettings.Changed += OnSettingsChanged;
        private void OnDisable() => PlayerSettings.Changed -= OnSettingsChanged;

        /// <summary>Cambio el campo de vision en Ajustes: el zoom vuelve al valor nuevo (se ve en vivo en el menu).</summary>
        private void OnSettingsChanged()
        {
            if (mainCamera == null || PlatformDetector.IsVR) return;
            baseFov = PlayerSettings.FieldOfView;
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

        /// <summary>[PC, harness] Fija la inclinación de la mirada en grados (+ = abajo), dentro de los topes. Lo usan las capturas de manos-pc.</summary>
        internal void SetPitch(float degrees)
        {
            pitch = Mathf.Clamp(degrees, bottomClamp, topClamp);
            if (cameraTransform != null && !PlatformDetector.IsVR) cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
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
                // ui25-vr C6: «Velocidad de giro suave» (la sensibilidad de PC) escala el giro.
                degrees = Mathf.Sign(stick.x) * Mathf.InverseLerp(VrSmoothDeadZone, 1f, x) * VrSmoothTurnSpeed * PlayerSettings.LookSensitivity * Time.deltaTime;
            }
            else
            {
                if (inputReader.VrFlickX == 0) return;
                degrees = inputReader.VrFlickX * VrSnapTurnDegrees;
            }
            if ((interactor != null && (interactor.HoldsPageable || interactor.IsManipulating))
                || (Grimoire.Instance != null && Grimoire.Instance.WantsStick) || VrHeldBook.IsReading || UI.BookReaderUI.IsOpen) return;
            TurnInPlace(degrees);
        }

        /// <summary>VR: gira al jugador <paramref name="degrees"/> en el lugar (KI-189). Interno para el smoke (HarnessVrTower).</summary>
        internal void TurnInPlace(float degrees)
        {
            Camera cam = Camera.main;
            Vector3 pivot = cam != null ? cam.transform.position : transform.position;
            if (body == null) body = GetComponent<Rigidbody>();
            // KI-189: se gira en el lugar. La capsula NO se mueve (antes se la llevaba alrededor de la cabeza sin chequear colisiones
            // y, con la cabeza lejos del cuerpo, saltaba y atravesaba paredes): el jugador gira sobre su pivote y el rig (XR Origin)
            // se corre en el plano para que la cabeza quede donde estaba.
            Quaternion turn = Quaternion.AngleAxis(degrees, Vector3.up);
            Vector3 shift = VrRigMath.TurnInPlaceRigShift(transform.position, pivot, degrees);
            transform.rotation = turn * transform.rotation;
            if (rig == null) rig = GetComponentInChildren<Unity.XR.CoreUtils.XROrigin>();
            if (rig != null) rig.transform.position += shift;
            if (body != null)
            {
                body.rotation = turn * body.rotation;
                body.angularVelocity = Vector3.zero;
            }
        }

        private Unity.XR.CoreUtils.XROrigin rig;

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

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Detecta si hay un headset VR activo al inicio, activa el rig correspondiente y maneja el cursor.
    /// Es el UNICO lugar del proyecto con logica de plataforma: el resto lee IsVR.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class PlatformDetector : MonoBehaviour
    {
        [Header("Rigs")]
        [SerializeField, Tooltip("GameObject con PlayerLook y la camara de PC.")]
        private GameObject pcRig;
        [SerializeField, Tooltip("GameObject con el XR Origin y sus controladores.")]
        private GameObject vrRig;

        /// <summary>True si el juego corre en un headset VR.</summary>
        public static bool IsVR
        {
            get => isVR;
            private set { if (isVR == value) return; isVR = value; DeviceChanged?.Invoke(); }
        }
        private static bool isVR, handsActive;

        /// <summary>
        /// auditoria-quickwins (#5): cambió con qué se juega (<see cref="IsVR"/> o <see cref="HandsActive"/>). Así los carteles
        /// (<c>World.SignIcon</c>) no preguntan el dispositivo en cada cuadro.
        /// </summary>
        public static event System.Action DeviceChanged;

        /// <summary>True en el build del navegador (WebGL): perfil de video liviano. En el Editor siempre false.</summary>
#if UNITY_WEBGL && !UNITY_EDITOR
        public static bool IsWebGL => true;
#else
        public static bool IsWebGL => false;
#endif
        /// <summary>
        /// [VR] Qué visor es (quest2_27): lo usa la calidad para arrancar un Quest 2 en Bajo y el foveated para pedir el seguimiento de ojos solo
        /// si puede haberlo. <see cref="HeadsetKind.Unknown"/> en PC, en el navegador o si no se pudo saber (no cambia nada).
        /// </summary>
        public static HeadsetKind Headset { get; private set; }

        /// <summary>[VR] True si la entrada actual son las manos rastreadas (sin mandos). Lo cambia <see cref="VrHandInput"/>.</summary>
        public static bool HandsActive
        {
            get => handsActive;
            internal set { if (handsActive == value) return; handsActive = value; DeviceChanged?.Invoke(); }
        }

        private static PlatformDetector instance;

        /// <summary>
        /// [Harness, solo Editor] Simula el modo VR sin visor (smoke de la torre con rig de VR, KI-168): prende el rig de VR, apaga el de
        /// PC y marca la camara del visor como principal. No vuelve atras de forma limpia: usarlo al final de la prueba de Play.
        /// </summary>
        internal static bool SimulateVrForHarness()
        {
            if (!Application.isEditor || instance == null || instance.vrRig == null) return false;
            IsVR = true;
            if (instance.pcRig != null)
            {
                Camera pcCamera = instance.pcRig.GetComponentInChildren<Camera>(true);
                if (pcCamera != null) pcCamera.tag = "Untagged";
                instance.pcRig.SetActive(false);
            }
            instance.vrRig.SetActive(true);
            Camera vrCamera = instance.vrRig.GetComponentInChildren<Camera>(true);
            if (vrCamera != null) vrCamera.tag = "MainCamera";
            return true;
        }

        private void Awake()
        {
            instance = this;
            HandsActive = false;
            // Con Quest Link en el Editor, XRSettings.isDeviceActive puede ser false en Awake:
            // lo robusto es preguntar si XR Management termino de inicializar.
            var xr = UnityEngine.XR.Management.XRGeneralSettings.Instance;
            bool xrInitialized = xr != null && xr.Manager != null && xr.Manager.isInitializationComplete;
            IsVR = xrInitialized || XRSettings.isDeviceActive;

            if (pcRig != null) pcRig.SetActive(!IsVR);
            if (vrRig != null) vrRig.SetActive(IsVR);
            // La camara del visor no tiene el tag MainCamera (solo la de PC): sin esto Camera.main daba null en VR y fallaban el
            // avance segun la mirada, la HUD de la muñeca, agacharse, el giro y varias cosas mas.
            if (IsVR && vrRig != null)
            {
                Camera vrCamera = vrRig.GetComponentInChildren<Camera>(true);
                if (vrCamera != null) vrCamera.tag = "MainCamera";
            }
            SetCursorLocked(!IsVR);
            Headset = IsVR ? DetectHeadset() : HeadsetKind.Unknown;

            Debug.Log(IsVR ? $"[PlatformDetector] Modo: VR ({HeadsetModel.Label(Headset)}: {SystemInfo.deviceModel}, {SystemInfo.graphicsDeviceName})" : "[PlatformDetector] Modo: PC");
        }

        /// <summary>El visor, por el modelo de Android, el nombre del dispositivo de la cabeza y la GPU (ver <see cref="HeadsetModel"/>).</summary>
        private static HeadsetKind DetectHeadset()
        {
            UnityEngine.XR.InputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            return HeadsetModel.Detect(SystemInfo.deviceModel, head.isValid ? head.name : null, SystemInfo.graphicsDeviceName);
        }

        private void Update()
        {
            if (IsVR || Keyboard.current == null || FocusMode.Active) return;

            // PC: Escape libera el cursor (para el Inspector o salir), click lo vuelve a capturar.
            if (Keyboard.current.escapeKey.wasPressedThisFrame) SetCursorLocked(false);
            else if (Cursor.lockState != CursorLockMode.Locked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                SetCursorLocked(true);
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked && !IsVR;
        }

        /// <summary>True si el jugador de PC tiene el cursor capturado (vista FPS activa).</summary>
        public static bool IsLookCaptured => IsVR || Cursor.lockState == CursorLockMode.Locked;
    }
}

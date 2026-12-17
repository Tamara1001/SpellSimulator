using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// spacewarp (KI-253): Application SpaceWarp del visor (Meta Quest 2/3). El juego dibuja a la mitad de la frecuencia (72 Hz → 36) y el
    /// runtime inventa el cuadro intermedio con los vectores de movimiento y la profundidad que URP dibuja con el pase «XRMotionVectors» de
    /// los shaders (Materials/Include/SpaceWarpMotion.hlsl). Unity no lo prende solo: lo prende la feature de OpenXR «Application SpaceWarp»
    /// (paquete OpenXR 1.15+) por medio de <c>SpellSimulator.XrFeatures.SpaceWarpBackend</c>, que se registra acá como <see cref="Backend"/>.
    /// Sin backend (feature apagada en Project Settings, Vulkan no, visor sin XR_FB_space_warp, PC, WebGL) no pasa nada: la fila
    /// «SpaceWarp» de Ajustes → Rendimiento no se muestra y el visor dibuja a su frecuencia.
    /// Cada cuadro (LateUpdate) le pasa al runtime la pose del espacio de seguimiento (el padre de la cámara: se mueve con la locomoción).
    /// Un corte de cámara (<see cref="NotifyCameraCut"/>: teletransporte, reaparición, escena nueva) lo apaga <see cref="AppSpaceWarpMath.CutFrames"/>
    /// cuadros. Los objetos que saltan usan <see cref="MotionVectorReset"/>.
    /// </summary>
    public static class AppSpaceWarp
    {
        /// <summary>
        /// Argumento de prueba (adb: <c>-e unity "-aswcamara"</c>): pasa la pose de la CÁMARA en vez la del espacio de seguimiento, como el
        /// ejemplo de Unity (SpaceWarpControllerExample). Para comparar en el visor si la locomoción deja estelas con una u otra.
        /// </summary>
        public const string CameraPoseArg = "-aswcamara";

        /// <summary>Lo que sabe hablar con el visor (implementado en el ensamblado XrFeatures, que referencia OpenXR).</summary>
        public interface IBackend
        {
            /// <summary>¿El runtime tiene la extensión y la feature está prendida? (se pregunta tarde: la sesión de XR puede no existir todavía)</summary>
            bool Supported { get; }
            /// <summary>Prende o apaga SpaceWarp; false si el runtime lo rechazó.</summary>
            bool SetEnabled(bool on);
            /// <summary>Pose del espacio de la aplicación (espacio de seguimiento) en el mundo, una vez por cuadro.</summary>
            void SetAppSpacePose(Vector3 position, Quaternion rotation);
        }

        private static IBackend backend;
        private static bool wanted, failed, hooked, cameraPose;
        private static int suspensions, cutFramesLeft;
        private static GameObject runner;

        /// <summary>¿Hay SpaceWarp en este visor? (la fila de Ajustes se muestra solo entonces)</summary>
        public static bool Available => backend != null && !failed && SafeSupported();

        /// <summary>¿Está corriendo este cuadro? (el juego dibuja a la mitad de la frecuencia)</summary>
        public static bool Active { get; private set; }

        /// <summary>Lo pidió el ajuste (puede no estar corriendo: sin soporte, suspendido o en un corte).</summary>
        public static bool Wanted => wanted;

        /// <summary>La feature de OpenXR se registra al cargar el juego.</summary>
        public static void SetBackend(IBackend value)
        {
            if (Active && backend != null && value != backend) TrySet(backend, false);
            backend = value;
            failed = false;
            Active = false;
            EnsureRunner();
        }

        /// <summary>Lo pide el perfil de calidad (ajuste «SpaceWarp», solo visor).</summary>
        public static void Request(bool on)
        {
            wanted = on;
            if (on) EnsureRunner();
        }

        /// <summary>
        /// La cámara saltó (teletransporte del jugador, reaparición, portal, duelo, escena nueva): SpaceWarp se apaga unos cuadros para que el
        /// salto no se lea como movimiento.
        /// </summary>
        public static void NotifyCameraCut()
        {
            if (wanted) cutFramesLeft = AppSpaceWarpMath.CutFrames;
        }

        /// <summary>Suspende (o libera) SpaceWarp mientras dure algo que se ve mal con él; se cuenta por llamada.</summary>
        public static void Suspend(bool on) => suspensions = Mathf.Max(0, suspensions + (on ? 1 : -1));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            if (hooked) return;
            hooked = true;
            cameraPose = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), CameraPoseArg) >= 0;
            GraphicsQuality.Changed += _ => Request(GraphicsQuality.Profile.SpaceWarp);
            SceneManager.sceneLoaded += (_, __) => NotifyCameraCut();
            Request(GraphicsQuality.Profile.SpaceWarp);
        }

        private static void EnsureRunner()
        {
            if (runner != null || !Application.isPlaying || backend == null) return;
            runner = new GameObject("AppSpaceWarp") { hideFlags = HideFlags.HideAndDontSave };
            Object.DontDestroyOnLoad(runner);
            runner.AddComponent<AppSpaceWarpRunner>();
        }

        /// <summary>Una vez por cuadro (LateUpdate, después de la locomoción).</summary>
        internal static void Tick()
        {
            MotionVectorReset.Tick();
            if (backend == null) return;
            bool run = AppSpaceWarpMath.ShouldRun(!failed && SafeSupported(), wanted, suspensions, cutFramesLeft);
            cutFramesLeft = AppSpaceWarpMath.Tick(cutFramesLeft);
            if (run != Active)
            {
                if (TrySet(backend, run)) Active = run;
                else if (run)
                {
                    // Fallback: el runtime no lo acepta (otra API gráfica, visor sin la extensión): queda apagado y la fila se esconde.
                    failed = true;
                    Active = false;
                    Debug.LogWarning("[Rendimiento] El visor no aceptó Application SpaceWarp: queda apagado (se dibuja a la frecuencia del visor).");
                }
                else Active = false;
            }
            if (!Active) return;
            Camera cam = Camera.main;
            Transform space = cam == null ? null : cameraPose ? cam.transform : cam.transform.parent;
            if (space != null) backend.SetAppSpacePose(space.position, space.rotation);
            else backend.SetAppSpacePose(Vector3.zero, Quaternion.identity);
        }

        private static bool SafeSupported()
        {
            try { return backend != null && backend.Supported; }
            catch (System.Exception) { return false; }
        }

        private static bool TrySet(IBackend b, bool on)
        {
            try { return b.SetEnabled(on); }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[Rendimiento] Application SpaceWarp: " + ex.Message);
                return false;
            }
        }
    }

    /// <summary>Llama a <see cref="AppSpaceWarp.Tick"/> cada cuadro (objeto oculto, solo si hay backend).</summary>
    internal sealed class AppSpaceWarpRunner : MonoBehaviour
    {
        private void LateUpdate() => AppSpaceWarp.Tick();
    }
}

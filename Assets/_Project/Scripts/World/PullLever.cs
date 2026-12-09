using UnityEngine;
using SpellSimulator.Audio;
using SpellSimulator.Core;
using SpellSimulator.Interfaces;
using SpellSimulator.Player;

namespace SpellSimulator.World
{
    /// <summary>Lo que acciona una <see cref="PullLever"/>: saltear el tutorial, prender o apagar «sin daño».</summary>
    public interface ILeverTarget
    {
        /// <summary>True si la palanca descansa abajo (interruptor encendido). Una palanca de un solo uso siempre vuelve arriba.</summary>
        bool LeverRestsDown { get; }

        /// <summary>La palanca llego al tope de abajo (<paramref name="down"/> = true) o al de arriba (false).</summary>
        void LeverThrown(bool down);
    }

    /// <summary>
    /// Palanca que se baja con la mano (pedido de Tamara, build 15, tanda palancas17). En VR se agarra con el grip y se tira hacia abajo
    /// siguiendo el arco de la perilla. Al llegar al tope suena un clic con un pulso en el mando y se acciona; al soltarla vuelve sola a su
    /// reposo. Ya no basta con tocarla ni con apuntarle: <see cref="ILeverTarget"/> ignora el Press de VR. En PC se puede igual con
    /// <b>E</b> (IPressable, como antes) o con clic y arrastrar el mouse hacia abajo. Usa la captura de perillas de PlayerInteractor
    /// (<see cref="IManipulable"/>). La matematica esta en <see cref="PullLeverMath"/>. No aloca por frame.
    /// </summary>
    public class PullLever : MonoBehaviour, IManipulable
    {
        // textos24: el botón de agarrar se llama por su posición en el mando (ControlScheme.GripName); con manos, cerrar la mano.
        private const string VrHelp = SpellSimulator.UI.ControlScheme.GripName + ": agarrala y bajala hasta el tope";
        private const string HandsHelp = "Cerrá la mano para agarrarla y bajala hasta el tope";
        private const string PcHelp = "E, o clic y arrastrá hacia abajo";
        /// <summary>Sonido del tope (cue de la biblioteca de audio; si no existe, no suena).</summary>
        private const string StopCue = "lever";

        [SerializeField, Tooltip("Mango que gira sobre su eje X local; su pivote es el eje de la palanca.")]
        private Transform handle;
        [SerializeField, Tooltip("Angulo (grados, eje X local) del mango arriba, en reposo.")]
        private float upAngle;
        [SerializeField, Tooltip("Angulo (grados, eje X local) del mango abajo, en el tope que acciona.")]
        private float downAngle = -45f;
        [SerializeField, Tooltip("Perilla, en el espacio del mango con angulo 0 (m): da el radio y la direccion del arco.")]
        private Vector3 knobLocal = new Vector3(0f, 0.42f, 0f);

        private ILeverTarget target;
        private Quaternion baseRotation = Quaternion.identity;
        private float t, shownT = -1f;
        private bool active, firstFrame, rightHand = true;
        private float fromT;
        private Vector3 lastHand;

        /// <summary>Recorrido actual: 0 arriba, 1 abajo (harness).</summary>
        public float Travel => t;
        public Transform Handle => handle;
        public float UpAngle => upAngle;
        public float DownAngle => downAngle;
        public bool IsHeld => active;

        public string HelpText => PlatformDetector.IsVR ? (PlatformDetector.HandsActive ? HandsHelp : VrHelp) : PcHelp;

        /// <summary>Lo arma el mapa (MapTutorial, MapLab).</summary>
        public void Configure(Transform handleTransform, float up, float down, Vector3 knob)
        {
            handle = handleTransform;
            upAngle = up;
            downAngle = down;
            knobLocal = knob;
        }

        private void Awake()
        {
            target = GetComponent<ILeverTarget>();
            if (handle != null) baseRotation = handle.localRotation;
            t = PullLeverMath.Rest(target != null && target.LeverRestsDown);
            Show();
        }

        private void Update()
        {
            if (active) return;
            float rest = PullLeverMath.Rest(target != null && target.LeverRestsDown);
            if (t != rest) t = PullLeverMath.Return(t, rest, Time.deltaTime);
            Show();
        }

        /// <summary>PC con E: la palanca baja de golpe y vuelve sola (solo se ve; la accion la hace quien la llama).</summary>
        public void Kick()
        {
            if (!active) t = 1f;
            Show();
        }

        public void BeginManipulation(RaycastHit hit)
        {
            active = true;
            firstFrame = true;
            fromT = t >= 0.5f ? 1f : 0f;
            IPlayerContext local = PlayerRegistry.Local;
            PlayerInteractor interactor = local != null && local.Root != null ? local.Root.GetComponent<PlayerInteractor>() : null;
            rightHand = interactor == null || interactor.VrRayRight;
        }

        public void UpdateManipulation(in ManipulationInput input)
        {
            if (input.Wheel != 0f) return;   // la rueda no mueve palancas
            float previous = t;
            if (input.IsVR)
            {
                if (firstFrame) { lastHand = input.HandPosition; firstFrame = false; return; }
                Vector3 delta = input.HandPosition - lastHand;
                lastHand = input.HandPosition;
                t = PullLeverMath.HandStep(t, Vector3.Dot(delta, DownTangent()), ArcMeters());
            }
            else t = PullLeverMath.PcStep(t, input.PointerDelta.y);

            int thrown = PullLeverMath.Thrown(fromT, previous, t);
            if (thrown != 0)
            {
                fromT = PullLeverMath.StopOf(thrown);
                StopFeedback();
                target?.LeverThrown(thrown > 0);
            }
            Show();
        }

        public void EndManipulation() => active = false;

        private float ArcMeters() => PullLeverMath.ArcLength(new Vector2(knobLocal.y, knobLocal.z).magnitude, downAngle - upAngle);

        /// <summary>Direccion (mundo) en que se mueve la perilla al bajar, en el angulo actual.</summary>
        private Vector3 DownTangent()
        {
            if (handle == null) return Vector3.down;
            float a = PullLeverMath.Angle(upAngle, downAngle, t);
            float step = Mathf.Sign(downAngle - upAngle);
            Vector3 p0 = KnobAt(a), p1 = KnobAt(a + step);
            Vector3 d = p1 - p0;
            return d.sqrMagnitude > 1e-10f ? d.normalized : Vector3.down;
        }

        private Vector3 KnobAt(float angle)
        {
            Transform parent = handle.parent;
            Vector3 local = handle.localPosition + baseRotation * (Quaternion.AngleAxis(angle, Vector3.right) * knobLocal);
            return parent != null ? parent.TransformPoint(local) : local;
        }

        private void StopFeedback()
        {
            if (PlatformDetector.IsVR) Haptics.Pulse(rightHand ? HandType.Right : HandType.Left, 0.7f, 0.06f);
            AudioDirector director = AudioDirector.Instance;
            if (director != null) director.Play(StopCue, transform.position, 0.6f);
        }

        private void Show()
        {
            if (handle == null || t == shownT) return;
            shownT = t;
            handle.localRotation = baseRotation * Quaternion.AngleAxis(PullLeverMath.Angle(upAngle, downAngle, t), Vector3.right);
        }
    }
}

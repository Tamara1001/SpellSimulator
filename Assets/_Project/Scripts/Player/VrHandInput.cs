using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Hands;
using SpellSimulator.Interfaces;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Manos rastreadas (XR Hands). Cambia solo entre mandos y manos segun que se rastrea, escribe en los transforms de los
    /// controles una pose de «mando virtual» sacada de la mano (asi cinturon, muñeca, herramientas y lanzamiento siguen iguales),
    /// calcula el rayo de apuntado y traduce los gestos (<see cref="HandGestureMath"/>) a agarre, gatillo, joysticks virtuales y menu.
    /// Perder el rastreo nunca suelta lo agarrado. Sin allocations por cuadro.
    /// </summary>
    [DefaultExecutionOrder(-80)]
    public class VrHandInput : MonoBehaviour
    {
        /// <summary>Segundos que una fuente tiene que mandar antes de cambiar de modo.</summary>
        private const float SwitchSeconds = 0.4f;
        /// <summary>El rayo arranca esto (m) por detras del nudillo para alcanzar lo que esta pegado a la mano.</summary>
        private const float RayBack = 0.12f;
        /// <summary>Radio (m) alrededor del pellizco en el que pellizcar agarra en vez de usar.</summary>
        private const float PinchGrabRadius = 0.05f;
        private const float PoseSharpness = 30f;

        internal enum PinchUse { None, Trigger, Grab, Menu }

        public sealed class Hand
        {
            public bool Tracked;
            public HandSample Sample;
            public HandGestureState Gesture;
            /// <summary>Juntas en espacio de rastreo, por <c>XRHandJointID.ToIndex()</c>.</summary>
            public readonly Vector3[] Joints = new Vector3[JointCount];
            public bool Grip;
            public float Trigger;
            public Vector2 Stick;
            public bool StickActive;
            public Vector3 StickAnchor;
            public Vector3 AimOrigin, AimDirection = Vector3.forward;
            public Vector3 IndexTip, PinchPoint;
            internal PinchUse Pinch;
            internal bool Placed;
        }

        public static readonly int JointCount = XRHandJointID.EndMarker.ToIndex();

        private static readonly List<XRHandSubsystem> Subsystems = new List<XRHandSubsystem>(1);
        private readonly Collider[] nearHits = new Collider[24];
        private readonly Hand[] hands = { new Hand(), new Hand() };
        private readonly Transform[] controllers = new Transform[2];
        private readonly Behaviour[] drivers = new Behaviour[2];

        private PlayerInteractor interactor;
        private Transform rig;
        private XRHandSubsystem subsystem;
        private float nextSearch, wantSince;
        private bool wantHands;
        private bool menuPressed;
        private Renderer arms;

        public Hand Get(bool right) => hands[right ? 1 : 0];
        /// <summary>Transform padre comun de la camara y los controles (espacio de rastreo).</summary>
        public Transform Rig => rig;
        public Ray AimRay(bool right) => new Ray(Get(right).AimOrigin, Get(right).AimDirection);

        public bool ConsumeMenu()
        {
            bool pressed = menuPressed;
            menuPressed = false;
            return pressed;
        }

        public void Init(PlayerInteractor owner, PlayerInputReader reader, Transform left, Transform right)
        {
            interactor = owner;
            controllers[0] = left;
            controllers[1] = right;
            rig = left != null ? left.parent : null;
            for (int i = 0; i < 2; i++) drivers[i] = FindPoseDriver(controllers[i]);
            reader.Hands = this;
            gameObject.AddComponent<VrHandSkeleton>().Init(this, reader);
            var ink = gameObject.AddComponent<VrFingerInk>();
            ink.Init(owner, reader, this);
            FingerInk = ink;
            gameObject.AddComponent<VrHandButtons>().Init(owner, reader, this, ink);
        }

        public VrFingerInk FingerInk { get; private set; }

        private void OnDisable()
        {
            if (PlatformDetector.HandsActive) Apply(false);
        }

        /// <summary>El driver viejo de pose del control (sin referenciar su ensamblado).</summary>
        private static Behaviour FindPoseDriver(Transform controller)
        {
            if (controller == null) return null;
            foreach (Behaviour behaviour in controller.GetComponents<Behaviour>())
                if (behaviour.GetType().Name == "TrackedPoseDriver") return behaviour;
            return null;
        }

        private void Update()
        {
            if (!PlatformDetector.IsVR || rig == null) return;
            FindSubsystem();
            bool anyHand = subsystem != null && subsystem.running && (subsystem.leftHand.isTracked || subsystem.rightHand.isTracked);
            bool anyController = ControllerTracked(XRNode.LeftHand) || ControllerTracked(XRNode.RightHand);
            SelectMode(anyHand, anyController);
            if (!PlatformDetector.HandsActive) return;

            Camera head = Camera.main;
            if (head == null) return;
            Vector3 headLocal = rig.InverseTransformPoint(head.transform.position);
            Vector3 headForward = rig.InverseTransformDirection(head.transform.forward);
            UpdateHand(false, headLocal, headForward);
            UpdateHand(true, headLocal, headForward);
        }

        private void FindSubsystem()
        {
            if (subsystem != null && subsystem.running) return;
            if (Time.unscaledTime < nextSearch) return;
            nextSearch = Time.unscaledTime + 1f;
            SubsystemManager.GetSubsystems(Subsystems);
            for (int i = 0; i < Subsystems.Count; i++)
                if (Subsystems[i].running) { subsystem = Subsystems[i]; break; }
        }

        private static bool ControllerTracked(XRNode node)
        {
            UnityEngine.XR.InputDevice device = InputDevices.GetDeviceAtXRNode(node);
            return device.isValid && (device.characteristics & InputDeviceCharacteristics.Controller) != 0
                   && device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool tracked) && tracked;
        }

        private void SelectMode(bool anyHand, bool anyController)
        {
            // Manos si se ve alguna y ningun mando; mandos si hay alguno rastreado; sin nada, se queda como estaba.
            bool want = anyController ? false : anyHand || PlatformDetector.HandsActive;
            if (want != wantHands) { wantHands = want; wantSince = Time.unscaledTime; }
            if (want == PlatformDetector.HandsActive || Time.unscaledTime - wantSince < SwitchSeconds) return;
            Apply(want);
            Debug.Log($"[VrHandInput] Entrada: {(want ? "manos" : "mandos")} (mano rastreada {anyHand}, mando rastreado {anyController}).");
        }

        private void Apply(bool handsOn)
        {
            PlatformDetector.HandsActive = handsOn;
            for (int i = 0; i < 2; i++)
            {
                if (drivers[i] != null) drivers[i].enabled = !handsOn;
                Hand hand = hands[i];
                hand.Grip = false;
                hand.Trigger = 0f;
                hand.Stick = Vector2.zero;
                hand.StickActive = false;
                hand.Pinch = PinchUse.None;
                hand.Gesture = default;
                hand.Placed = false;
            }
            // Los brazos modelados siguen a los mandos; con manos se ve el esqueleto propio (VrHandSkeleton).
            if (arms == null)
            {
                Transform found = rig != null ? rig.Find("BrazosVR") : null;
                if (found != null) arms = found.GetComponentInChildren<SkinnedMeshRenderer>(true);
            }
            if (arms != null) arms.enabled = !handsOn;
            if (handsOn) Hud.Notify("vrhands", "Manos: pellizco = usar, puño = agarrar, pellizco con el dedo mayor y arrastrar = moverte", 10f);
        }

        private void UpdateHand(bool right, Vector3 headLocal, Vector3 headForward)
        {
            Hand hand = Get(right);
            XRHand source = right ? subsystem.rightHand : subsystem.leftHand;
            Process(right, source.isTracked && Read(source, hand), headLocal, headForward);
        }

        /// <summary>
        /// [Harness] Fuente de manos falsa: arma la instancia sin jugador ni subsistema (no cambia de modo ni toca la escena) para
        /// pasarle muestras con <see cref="Feed"/>. Ver <c>HarnessPlaySmoke.CheckVrHands</c>.
        /// </summary>
        public void InitProbe(Transform left, Transform right)
        {
            controllers[0] = left;
            controllers[1] = right;
            rig = left != null ? left.parent : null;
        }

        /// <summary>[Harness] Procesa una muestra como si viniera del visor (tracked = false simula perder el rastreo).</summary>
        public void Feed(bool right, in HandSample sample, bool tracked, Vector3 headLocal, Vector3 headForward)
        {
            if (tracked) Get(right).Sample = sample;
            Process(right, tracked, headLocal, headForward);
        }

        private void Process(bool right, bool tracked, Vector3 headLocal, Vector3 headForward)
        {
            Hand hand = Get(right);
            hand.Tracked = tracked;
            if (!hand.Tracked)
            {
                // Sin rastreo: nada se usa ni camina, pero lo agarrado se queda en la mano.
                hand.Trigger = 0f;
                hand.Stick = Vector2.zero;
                hand.StickActive = false;
                hand.Placed = false;
                return;
            }

            HandGestureState previous = hand.Gesture;
            hand.Gesture = HandGestureMath.Evaluate(hand.Sample, previous);

            // Pose de mando virtual.
            Transform controller = controllers[right ? 1 : 0];
            Vector3 palm = HandGestureMath.Palm(hand.Sample);
            Quaternion rotation = HandGestureMath.GripRotation(hand.Sample);
            float k = hand.Placed ? 1f - Mathf.Exp(-PoseSharpness * Time.unscaledDeltaTime) : 1f;
            if (controller != null)
            {
                controller.localPosition = Vector3.Lerp(controller.localPosition, palm, k);
                controller.localRotation = Quaternion.Slerp(controller.localRotation, rotation, k);
            }

            // Rayo de apuntado: suavizado fuerte quieto, casi sin retraso moviendose.
            Vector3 aim = rig.TransformDirection(HandGestureMath.AimDirection(headLocal, headForward, right, hand.Sample.IndexKnuckle));
            if (hand.Placed)
            {
                float rate = Vector3.Angle(hand.AimDirection, aim) / Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
                float sharp = Mathf.Lerp(5f, 35f, Mathf.InverseLerp(10f, 120f, rate));
                aim = Vector3.Slerp(hand.AimDirection, aim, 1f - Mathf.Exp(-sharp * Time.unscaledDeltaTime));
            }
            hand.AimDirection = aim;
            hand.AimOrigin = rig.TransformPoint(hand.Sample.IndexKnuckle) - aim * RayBack;
            hand.IndexTip = rig.TransformPoint(hand.Sample.IndexTip);
            hand.PinchPoint = rig.TransformPoint((hand.Sample.IndexTip + hand.Sample.ThumbTip) * 0.5f);
            hand.Placed = true;

            // Pellizco del indice: se decide al empezar que es y se mantiene hasta soltar.
            if (!hand.Gesture.IndexPinch) hand.Pinch = PinchUse.None;
            else if (!previous.IndexPinch)
            {
                if (!right && HandGestureMath.IsPalmFacing(hand.Sample, false, headLocal))
                {
                    hand.Pinch = PinchUse.Menu;
                    menuPressed = true;
                }
                else hand.Pinch = PinchGrabs(right, hand.PinchPoint) ? PinchUse.Grab : PinchUse.Trigger;
            }
            hand.Grip = hand.Gesture.Fist || hand.Pinch == PinchUse.Grab;
            hand.Trigger = hand.Pinch == PinchUse.Trigger ? 1f : 0f;

            // Pellizco del mayor: joystick virtual anclado donde empezo (izquierda en el plano, derecha costados + altura).
            if (hand.Gesture.MiddlePinch)
            {
                if (!hand.StickActive) { hand.StickActive = true; hand.StickAnchor = palm; }
                hand.Stick = HandGestureMath.VirtualStick(hand.StickAnchor, palm, headForward, right);
            }
            else
            {
                hand.StickActive = false;
                hand.Stick = Vector2.zero;
            }
        }

        private bool PinchGrabs(bool right, Vector3 point)
        {
            if (interactor == null) return false;
            if (interactor.VrBeltCanGrab(right)) return true;
            // Con la herramienta en la mano, el pellizco la usa.
            if (interactor.IsHandOccupied(right)) return false;
            int count = Physics.OverlapSphereNonAlloc(point, PinchGrabRadius, nearHits, ~0, QueryTriggerInteraction.Collide);
            Transform self = transform;
            for (int i = 0; i < count; i++)
            {
                Collider c = nearHits[i];
                if (c.transform.IsChildOf(self)) continue;
                if (c.GetComponentInParent<IInteractable>() != null) return true;
                if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) return true;
            }
            return false;
        }

        private static bool Read(XRHand source, Hand hand)
        {
            for (int i = 0; i < JointCount; i++)
                if (source.GetJoint(XRHandJointIDUtility.FromIndex(i)).TryGetPose(out Pose pose)) hand.Joints[i] = pose.position;
            HandSample s = default;
            bool ok = Pick(source, XRHandJointID.Wrist, out s.Wrist)
                      && Pick(source, XRHandJointID.ThumbTip, out s.ThumbTip)
                      && Pick(source, XRHandJointID.IndexTip, out s.IndexTip)
                      && Pick(source, XRHandJointID.MiddleTip, out s.MiddleTip)
                      && Pick(source, XRHandJointID.RingTip, out s.RingTip)
                      && Pick(source, XRHandJointID.LittleTip, out s.LittleTip)
                      && Pick(source, XRHandJointID.IndexProximal, out s.IndexKnuckle)
                      && Pick(source, XRHandJointID.MiddleProximal, out s.MiddleKnuckle)
                      && Pick(source, XRHandJointID.RingProximal, out s.RingKnuckle)
                      && Pick(source, XRHandJointID.LittleProximal, out s.LittleKnuckle);
            if (ok) hand.Sample = s;
            return ok;
        }

        private static bool Pick(XRHand source, XRHandJointID id, out Vector3 position)
        {
            bool ok = source.GetJoint(id).TryGetPose(out Pose pose);
            position = pose.position;
            return ok;
        }
    }
}

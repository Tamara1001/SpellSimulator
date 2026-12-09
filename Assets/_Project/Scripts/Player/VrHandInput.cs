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
        /// <summary>El rayo arranca esto (m) por detras del punto de la mano (<see cref="HandAimMath.Anchor"/>) para alcanzar lo que esta pegado.</summary>
        private const float RayBack = 0.06f;
        private const float PoseSharpness = 30f;
        /// <summary>Radio (m) alrededor de la palma en el que algo agarrable atrae el rayo (agarre cercano, KI-172).</summary>
        private const float NearRadius = HandGestureMath.NearRadius;
        /// <summary>Con agarre cercano, el rayo arranca esto (m) antes del punto mas cercano del objeto.</summary>
        private const float NearBack = 0.08f;
        /// <summary>Caminando, un pellizco que se abre por menos de esto (s) no corta la caminata (el rastreo tiembla al arrastrar).</summary>
        private const float WalkGrace = 0.2f;

        /// <summary>Grab: el pellizco agarra (lápiz, pluma o pincel al lado de la pinza, o una ranura del cinturón; manos6).</summary>
        /// <summary>Teleport: el pellizco confirmó el arco del teletransporte (manos18); se ignora hasta soltar.</summary>
        /// <summary>Reach: el pellizco acerca o aleja lo que sostiene la otra mano (manos21, <see cref="PlayerInteractor.HandReachCan"/>).</summary>
        internal enum PinchUse { None, Trigger, Menu, Walk, Grab, Teleport, Reach }

        /// <summary>Arrastrar el pellizco de acercar / alejar 1 cm mueve lo sostenido esto (cm).</summary>
        public const float ReachGain = 4f;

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
            /// <summary>Lo agarrable que tiene al lado la palma (el rayo apunta ahi); null si no hay.</summary>
            public Collider Near;
            /// <summary>Velocidad suavizada de la palma (m/s, ejes del rig: sin la caminata).</summary>
            public Vector3 PalmVelocity;
            /// <summary>Pico reciente de la velocidad de la palma (m/s): soltar es arrojar solo si es alto (manos21, <see cref="HandReleaseMath"/>).</summary>
            public float ThrowSpeed;
            internal Vector3 LastPalm;
            /// <summary>Caminando y arrastrado más allá de <see cref="HandGestureMath.RunRange"/>: corre.</summary>
            public bool Run;
            internal float PinchSeenAt;
            internal Vector3 ReachAnchor;
            internal float ReachLast;
            /// <summary>Filtro del rayo (manos18, <see cref="HandAimMath"/>).</summary>
            internal HandAimMath.AimFilter Aim = HandAimMath.AimFilter.Initial;
            /// <summary>Mano principal con el pulgar arriba: joystick de girar / saltar / agacharse (manos18). No agarra.</summary>
            public bool ThumbUp;
            /// <summary>El pellizco de esta mano camina (para el aro de <see cref="VrHandFeedback"/>).</summary>
            public bool Walking => Pinch == PinchUse.Walk && StickActive;
        }

        public static readonly int JointCount = XRHandJointID.EndMarker.ToIndex();

        private static readonly List<XRHandSubsystem> Subsystems = new List<XRHandSubsystem>(1);

        // [Trailer, Docs/TRAILER_PLAN.md parte 5] Entrada de VR grabada: mientras ReplayOn, las manos y la elección mandos/manos salen
        // de acá (las llena TrailerVrInput cada cuadro) y no del visor. Juntas en espacio de rastreo, como Hand.Joints.
        internal static bool ReplayOn;
        internal static bool ReplayAnyHand, ReplayAnyController;
        internal static readonly bool[] ReplayTracked = new bool[2];
        internal static readonly Vector3[][] ReplayJoints = { new Vector3[JointCount], new Vector3[JointCount] };
        private readonly Collider[] nearHits = new Collider[24];
        private readonly Hand[] hands = { new Hand(), new Hand() };
        private readonly Transform[] controllers = new Transform[2];
        private readonly Behaviour[] drivers = new Behaviour[2];

        private PlayerInteractor interactor;
        private PlayerInputReader reader;
        private Transform rig;
        private XRHandSubsystem subsystem;
        private float nextSearch, wantSince;
        private bool wantHands;
        private bool menuPressed;
        private TwoHandState twoHands = TwoHandState.Initial;
        private HandEvent handEvents;
        private Renderer arms;

        /// <summary>True si estan los brazos modelados (BrazosVR): con manos tambien se ven ellos, no los huesos simples.</summary>
        public bool HasArmsModel
        {
            get
            {
                if (arms == null && rig != null)
                {
                    Transform found = rig.Find("BrazosVR");
                    if (found != null) arms = found.GetComponentInChildren<SkinnedMeshRenderer>(true);
                }
                return arms != null;
            }
        }

        public Hand Get(bool right) => hands[right ? 1 : 0];
        /// <summary>Transform padre comun de la camara y los controles (espacio de rastreo).</summary>
        public Transform Rig => rig;
        /// <summary>[Trailer] Transform del control izquierdo (0) o derecho (1).</summary>
        internal Transform Controller(int index) => controllers[index];
        public Ray AimRay(bool right) => new Ray(Get(right).AimOrigin, Get(right).AimDirection);

        public bool ConsumeMenu()
        {
            bool pressed = menuPressed;
            menuPressed = false;
            return pressed;
        }

        /// <summary>
        /// Palmas juntas o recién separadas («abrir el libro»): las dos manos se mueven contra su palma y no tienen que contar como
        /// empujón o tirón (G7).
        /// </summary>
        public bool PalmsBusy => twoHands.Joined || Time.unscaledTime - palmsSeenAt < PalmsQuietSeconds;

        /// <summary>Segundos después de separar las palmas en los que no cuenta el empujón / tirón.</summary>
        private const float PalmsQuietSeconds = 1f;
        private float palmsSeenAt = -10f;

        /// <summary>[G7] El pellizco de esa mano está en uso (caminar, gatillo, menú o agarre).</summary>
        internal bool Pinching(bool right) => Get(right).Pinch != PinchUse.None;

        /// <summary>Gestos de dos manos (dorso, palmas, marco) desde la última lectura; los borra.</summary>
        public HandEvent ConsumeEvents()
        {
            HandEvent events = handEvents;
            handEvents = HandEvent.None;
            return events;
        }

        public void Init(PlayerInteractor owner, PlayerInputReader reader, Transform left, Transform right)
        {
            interactor = owner;
            this.reader = reader;
            controllers[0] = left;
            controllers[1] = right;
            rig = left != null ? left.parent : null;
            for (int i = 0; i < 2; i++) drivers[i] = FindPoseDriver(controllers[i]);
            reader.Hands = this;
            gameObject.AddComponent<VrHandSkeleton>().Init(this, reader);
            var ink = gameObject.AddComponent<VrFingerInk>();
            ink.Init(owner, reader, this);
            FingerInk = ink;
            teleport = gameObject.AddComponent<VrHandTeleport>();
            teleport.Init(this, reader);
            gameObject.AddComponent<VrHandFeedback>().Init(this);
            gameObject.AddComponent<VrHandHints>().Init(this, owner, reader);
            gameObject.AddComponent<VrHandPush>().Init(this, owner);
            gameObject.AddComponent<VrHandShake>().Init(this, owner, reader);
        }

        public VrFingerInk FingerInk { get; private set; }

        // manos21: paso lento cerca de lienzos y atriles (acomodarse para dibujar).
        /// <summary>Radio (m) alrededor de la cabeza en el que un lienzo activa el paso lento, y cuánto se achica el joystick de caminar.</summary>
        public const float SlowNearCanvasRadius = 1.6f, SlowNearCanvasScale = 0.6f;
        private readonly Collider[] canvasHits = new Collider[32];
        private float nextCanvasCheck;
        /// <summary>Hay un lienzo o atril cerca: caminar con el pellizco va más lento (<see cref="SlowNearCanvasScale"/>).</summary>
        public bool NearCanvas { get; private set; }

        private void UpdateNearCanvas(Vector3 head)
        {
            if (Time.unscaledTime < nextCanvasCheck) return;
            nextCanvasCheck = Time.unscaledTime + 0.25f;
            int n = Physics.OverlapSphereNonAlloc(head, SlowNearCanvasRadius, canvasHits, ~0, QueryTriggerInteraction.Collide);
            bool found = false;
            for (int i = 0; i < n && !found; i++)
                found = canvasHits[i].GetComponentInParent<SpellSimulator.Canvas.DrawingCanvas>() != null;
            NearCanvas = found;
        }
        private VrHandTeleport teleport;

        // Giro del torso para el hombro del rayo (manos18): se calcula una vez por cuadro.
        private float torsoYaw;
        private int torsoFrame = -1;
        private bool torsoReady;

        private float TorsoYaw(Vector3 headForward)
        {
            if (torsoFrame == Time.frameCount) return torsoYaw;
            torsoFrame = Time.frameCount;
            float head = HandAimMath.Yaw(headForward);
            torsoYaw = torsoReady ? HandAimMath.StepTorsoYaw(torsoYaw, head, Time.unscaledDeltaTime) : head;
            torsoReady = true;
            return torsoYaw;
        }

        /// <summary>
        /// Mientras sea true (p. ej. leyendo un libro en la mano), el pellizco de la mano libre no camina: llega como gatillo para
        /// pellizcar la esquina de la hoja o apretar botones. Lo pone quien lo necesita; se lee al empezar cada pellizco.
        /// </summary>
        public static bool WalkBlocked { get; set; }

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

        /// <summary>[Diagnóstico, manos13] Último cuadro: el visor rastrea alguna mano / algún mando (el modo manos exige que no haya mando).</summary>
        public bool AnyHandSeen { get; private set; }
        public bool AnyControllerSeen { get; private set; }

        private void Update()
        {
            if (!PlatformDetector.IsVR || rig == null) return;
            bool anyHand, anyController;
            if (ReplayOn)
            {
                anyHand = ReplayAnyHand;
                anyController = ReplayAnyController;
                ControllersSeenResting = false;
            }
            else
            {
                FindSubsystem();
                anyHand = subsystem != null && subsystem.running && (subsystem.leftHand.isTracked || subsystem.rightHand.isTracked);
                anyController = ControllerTracked(XRNode.LeftHand) || ControllerTracked(XRNode.RightHand);
                // Mando apoyado que el visor sigue rastreando (Quest 3): si se ven manos y los mandos no se movieron en un rato, mandan
                // las manos (manos13). Con los mandos en la mano el visor no rastrea manos, así que en ese caso no cambia nada.
                ControllersSeenResting = anyController && anyHand && ControllersResting(Time.unscaledTime);
                if (ControllersSeenResting) anyController = false;
            }
            AnyHandSeen = anyHand;
            AnyControllerSeen = anyController;
            SelectMode(anyHand, anyController);
            if (!PlatformDetector.HandsActive) return;

            Camera head = Camera.main;
            if (head == null) return;
            UpdateNearCanvas(head.transform.position);
            Vector3 headLocal = rig.InverseTransformPoint(head.transform.position);
            Vector3 headForward = rig.InverseTransformDirection(head.transform.forward);
            UpdateHand(false, headLocal, headForward);
            UpdateHand(true, headLocal, headForward);
            StepTwoHands();
        }

        /// <summary>Gestos de dos manos (opción B): tocar el dorso con el índice de la otra mano, juntar y separar las palmas, el marco.</summary>
        private const HandEvent BackTaps = HandEvent.Undo | HandEvent.Reload | HandEvent.InkCycle | HandEvent.Throw | HandEvent.NextOrPin;

        private void StepTwoHands()
        {
            Hand left = Get(false), right = Get(true);
            HandEvent events = HandGestureMath.StepTwoHands(left.Sample, left.Tracked, right.Sample, right.Tracked, ref twoHands, Time.unscaledTime);
            // Con el panel de la muñeca a la vista, el índice que aprieta sus botones pasa cerca del dorso: los toques en el dorso no cuentan
            // (manos21, pedido de hud-ui para munecas21).
            if (VrWristGesture.IsOpen(false) || VrWristGesture.IsOpen(true)) events &= ~BackTaps; // munecas21: las dos muñecas
            handEvents |= events;
            if (twoHands.Joined) palmsSeenAt = Time.unscaledTime;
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

        /// <summary>Segundos y metros: un mando que no se movió más que esto en ese tiempo cuenta como apoyado.</summary>
        public const float ControllerRestSeconds = 1.5f, ControllerRestMeters = 0.01f;
        private readonly Vector3[] controllerRestAt = new Vector3[2];
        private float controllersStillSince;

        /// <summary>[Diagnóstico, manos13] Hay mandos rastreados pero quietos y se ven manos: se usan las manos.</summary>
        public bool ControllersSeenResting { get; private set; }

        private bool ControllersResting(float now)
        {
            for (int i = 0; i < 2; i++)
            {
                UnityEngine.XR.InputDevice device = InputDevices.GetDeviceAtXRNode(i == 0 ? XRNode.LeftHand : XRNode.RightHand);
                if (!device.isValid || !device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.devicePosition, out Vector3 position)) continue;
                if ((position - controllerRestAt[i]).sqrMagnitude > ControllerRestMeters * ControllerRestMeters)
                {
                    controllerRestAt[i] = position;
                    controllersStillSince = now;
                }
            }
            return now - controllersStillSince >= ControllerRestSeconds;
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
                hand.Run = false;
                hand.Pinch = PinchUse.None;
                hand.Gesture = default;
                hand.Placed = false;
                hand.Near = null;
                hand.ThumbUp = false;
                hand.Aim.Ready = false;
            }
            torsoReady = false;
            twoHands = TwoHandState.Initial;
            handEvents = HandEvent.None;
            // Los brazos modelados siguen a los mandos o, con manos, a la muñeca y los dedos reales (VrArmsRig, KI-172).
            if (HasArmsModel) arms.enabled = true;
            // ui25-textos (B4): el reloj se abre girando la muñeca como para mirar la hora (dorso a los ojos); la palma a la cara es el menú.
            if (handsOn) Hud.Notify("vrhands", "Manos: apuntá con la mano · pellizco = usar · puño = agarrar · mano izquierda: pellizco y arrastrar = caminar · pulgar arriba y golpe al costado = girar · girá la muñeca como para mirar la hora = reloj", 10f);
            World.VrTutorialTexts.Refresh(); // ui25-textos (B1): los carteles del tutorial pasan a los gestos (o vuelven a los mandos)
        }

        private void UpdateHand(bool right, Vector3 headLocal, Vector3 headForward)
        {
            Hand hand = Get(right);
            if (ReplayOn)
            {
                int i = right ? 1 : 0;
                Process(right, ReplayTracked[i] && FromJoints(ReplayJoints[i], hand), headLocal, headForward);
                return;
            }
            if (subsystem == null) { Process(right, false, headLocal, headForward); return; }
            XRHand source = right ? subsystem.rightHand : subsystem.leftHand;
            Process(right, source.isTracked && Read(source, hand), headLocal, headForward);
        }

        /// <summary>[Trailer] Juntas grabadas → <see cref="Hand.Joints"/> y la muestra de gestos (las mismas juntas que <see cref="Read"/>).</summary>
        private static bool FromJoints(Vector3[] joints, Hand hand)
        {
            System.Array.Copy(joints, hand.Joints, JointCount);
            hand.Sample = new HandSample
            {
                Wrist = joints[XRHandJointID.Wrist.ToIndex()],
                ThumbTip = joints[XRHandJointID.ThumbTip.ToIndex()],
                IndexTip = joints[XRHandJointID.IndexTip.ToIndex()],
                MiddleTip = joints[XRHandJointID.MiddleTip.ToIndex()],
                RingTip = joints[XRHandJointID.RingTip.ToIndex()],
                LittleTip = joints[XRHandJointID.LittleTip.ToIndex()],
                IndexKnuckle = joints[XRHandJointID.IndexProximal.ToIndex()],
                MiddleKnuckle = joints[XRHandJointID.MiddleProximal.ToIndex()],
                RingKnuckle = joints[XRHandJointID.RingProximal.ToIndex()],
                LittleKnuckle = joints[XRHandJointID.LittleProximal.ToIndex()],
                MiddleMid = joints[XRHandJointID.MiddleIntermediate.ToIndex()],
            };
            return true;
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
                hand.Run = false;
                hand.PinchSeenAt = -10f; // el margen de caminar no cruza una perdida de rastreo: si vuelve abierta, no camina
                hand.Placed = false;
                hand.Near = null;
                hand.ThumbUp = false;
                return;
            }

            HandGestureState previous = hand.Gesture;
            // Al lado de algo agarrable el puño cuenta antes (los dedos no cierran del todo sobre una caja o la mesa; manos6).
            hand.Gesture = HandGestureMath.Evaluate(hand.Sample, previous, hand.Near != null);

            // Pose de mando virtual.
            Transform controller = controllers[right ? 1 : 0];
            Vector3 palm = HandGestureMath.Palm(hand.Sample);
            float dt = Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
            Vector3 velocity = hand.Placed ? (palm - hand.LastPalm) / dt : Vector3.zero;
            hand.PalmVelocity = hand.Placed ? Vector3.Lerp(hand.PalmVelocity, velocity, 1f - Mathf.Exp(-20f * dt)) : Vector3.zero;
            hand.LastPalm = palm;
            hand.ThrowSpeed = hand.Placed ? HandReleaseMath.StepPeak(hand.ThrowSpeed, hand.PalmVelocity.magnitude, dt) : 0f;

            // «Soltar un ave»: abrir la mano con la palma hacia arriba subiendola suave deja flotando lo agarrado. Va antes que el
            // interactor (orden -80), asi el soltar de siempre ya no encuentra nada que dejar caer o arrojar.
            if (previous.Fist && !hand.Gesture.Fist && interactor != null && interactor.VrHandHoldsOther(right)
                && HandGestureMath.IsFloatRelease(rig.TransformDirection(HandGestureMath.PalmNormal(hand.Sample, right)),
                    rig.TransformDirection(hand.PalmVelocity)))
            {
                if (interactor.ReleaseFloating(right)) Debug.Log("[VrHandInput] Soltar un ave: queda flotando.");
            }
            Quaternion rotation = HandGestureMath.GripRotation(hand.Sample);
            float k = hand.Placed ? 1f - Mathf.Exp(-PoseSharpness * Time.unscaledDeltaTime) : 1f;
            // Con pluma, lápiz o pincel el mando virtual (donde agarre pone el punto de pinza de la herramienta) va entre las yemas del
            // pulgar y el índice, no en la palma: la herramienta queda en la pinza de los dedos reales (manos5).
            Vector3 hold = HoldsPen(right) ? HandGestureMath.PenPinch(hand.Sample) : palm;
            if (controller != null)
            {
                controller.localPosition = Vector3.Lerp(controller.localPosition, hold, k);
                controller.localRotation = Quaternion.Slerp(controller.localRotation, rotation, k);
            }

            // Rayo de apuntado como el aim de Meta / XRI (manos18): sale de la mano (entre la muñeca y los nudillos, que no se mueven al
            // pellizcar) en la dirección hombro → mano; el hombro sigue al torso, no a la cabeza. One Euro + zona muerta + congelado del clic.
            Vector3 anchor = HandAimMath.Anchor(hand.Sample);
            Vector3 shoulder = HandAimMath.Shoulder(headLocal, TorsoYaw(headForward), right);
            Vector3 rawAim = HandAimMath.RawDirection(shoulder, anchor, headForward);
            if (!hand.Placed) hand.Aim.Ready = false;
            float pinchGap = Vector3.Distance(hand.Sample.ThumbTip, hand.Sample.IndexTip);
            Vector3 aimLocal = HandAimMath.Step(ref hand.Aim, rawAim, pinchGap, hand.Gesture.IndexPinch, Time.unscaledTime, Time.unscaledDeltaTime);
            Vector3 aim = rig.TransformDirection(aimLocal);
            hand.AimDirection = aim;
            hand.AimOrigin = rig.TransformPoint(anchor) - aim * RayBack;
            hand.IndexTip = rig.TransformPoint(hand.Sample.IndexTip);
            hand.PinchPoint = rig.TransformPoint((hand.Sample.IndexTip + hand.Sample.ThumbTip) * 0.5f);
            hand.Placed = true;
            bool main = right == MainRight;
            bool busy = interactor != null && interactor.IsHandOccupied(right);
            // Pulgar arriba en la mano principal libre (manos18): es el joystick de girar, no un puño que agarra.
            hand.ThumbUp = main && !busy && hand.Near == null && HandGestureMath.IsThumbUp(hand.Sample, hand.Gesture.Fist, hand.ThumbUp);

            // Pellizco del indice: se decide al empezar que es y se mantiene hasta soltar. Agarrar es solo cerrar la mano
            // (KI-179); en la mano que no es la principal el pellizco es el joystick de caminar (KI-174).
            if (hand.Gesture.IndexPinch) hand.PinchSeenAt = Time.unscaledTime;
            if (!hand.Gesture.IndexPinch)
            {
                if (hand.Pinch != PinchUse.Walk || Time.unscaledTime - hand.PinchSeenAt > WalkGrace) hand.Pinch = PinchUse.None;
            }
            else if (!previous.IndexPinch && hand.Pinch != PinchUse.Walk)
            {
                if (!right && HandGestureMath.IsPalmFacing(hand.Sample, false, headLocal))
                {
                    hand.Pinch = PinchUse.Menu;
                    menuPressed = true;
                }
                // La otra mano sostiene una hoja (o algo a distancia): pellizcar y arrastrar la aleja o la acerca (manos21).
                else if (interactor != null && interactor.HandReachCan(right, hand.PinchPoint))
                {
                    hand.Pinch = PinchUse.Reach;
                    hand.ReachAnchor = palm;
                    hand.ReachLast = 0f;
                    interactor.HandReachBegin();
                }
                // Mano libre con el arco del teletransporte recién a la vista: el pellizco lleva ahí (manos18; el toque del pulgar sigue).
                else if (!main && !busy && teleport != null && teleport.ConfirmByPinch()) hand.Pinch = PinchUse.Teleport;
                else if (!busy && TryPinchGrab(right, hand)) hand.Pinch = PinchUse.Grab;
                else if (!main && !busy && !WalkBlocked) hand.Pinch = PinchUse.Walk;
                else hand.Pinch = PinchUse.Trigger;
            }
            if (hand.Pinch == PinchUse.Reach && interactor != null)
            {
                Vector3 flat = new Vector3(headForward.x, 0f, headForward.z);
                float along = flat.sqrMagnitude > 1e-6f ? Vector3.Dot(palm - hand.ReachAnchor, flat.normalized) : 0f;
                interactor.HandReachMove((along - hand.ReachLast) * ReachGain);
                hand.ReachLast = along;
            }
            // Puño = agarrar (KI-179); el pellizco solo agarra lo que se toma así de verdad: un lápiz o una ranura del cinturón.
            hand.Grip = (hand.Gesture.Fist && !hand.ThumbUp) || hand.Pinch == PinchUse.Grab;
            hand.Trigger = hand.Pinch == PinchUse.Trigger ? 1f : 0f;

            // Joysticks virtuales anclados donde empezo el gesto: caminar = pellizco del indice en el aire (mano libre);
            // girar / saltar / agacharse = pulgar arriba de la mano principal y golpe al costado o arriba / abajo (manos18; el pellizco del
            // mayor sigue andando, ya no está en el cartel). Caminar tiene más margen que girar (WalkStick).
            bool walk = hand.Pinch == PinchUse.Walk;
            if (walk || (main && (hand.Gesture.MiddlePinch || hand.ThumbUp)))
            {
                if (!hand.StickActive) { hand.StickActive = true; hand.StickAnchor = palm; }
                hand.Stick = walk ? HandGestureMath.WalkStick(hand.StickAnchor, palm, headForward)
                                  : HandGestureMath.VirtualStick(hand.StickAnchor, palm, headForward, true);
                if (walk && NearCanvas) hand.Stick *= SlowNearCanvasScale; // al lado de un lienzo: paso corto (manos21)
                hand.Run = walk && HandGestureMath.WalkRun(hand.StickAnchor, palm);
            }
            else
            {
                hand.StickActive = false;
                hand.Stick = Vector2.zero;
                hand.Run = false;
            }

            // Agarre cercano: si la palma esta al lado de algo agarrable, el rayo de esa mano apunta ahi (asi el puño lo agarra
            // por el camino de siempre y se ve resaltado). Antes el rayo salia del nudillo hacia adelante
            // y casi nunca pasaba por lo que tocaba la mano (KI-172).
            bool keep = hand.Grip && hand.Near != null && !busy;
            // La búsqueda va un poco hacia donde cierran los dedos (del lado de la palma): agarrando de arriba algo apoyado en la mesa,
            // la palma queda varios cm por encima y antes no lo encontraba (manos6).
            Vector3 probe = palm + HandGestureMath.PalmNormal(hand.Sample, right) * HandGestureMath.NearReach;
            if (!keep) hand.Near = busy || walk || hand.Gesture.Point || hand.ThumbUp ? null : FindNear(rig.TransformPoint(probe));
            if (hand.Near != null && hand.Near.enabled && hand.Near.gameObject.activeInHierarchy)
            {
                Vector3 from = rig.TransformPoint(palm);
                Vector3 target = NearestPoint(hand.Near, from);
                Vector3 toward = target - from;
                Vector3 dir = toward.sqrMagnitude > 1e-6f ? toward.normalized : hand.AimDirection;
                hand.AimDirection = dir;
                hand.AimOrigin = target - dir * NearBack;
                // El aviso «Cerrá la mano para agarrar» ahora es una pista de primeras veces (VrHandHints, manos21).
            }
            else hand.Near = null;
        }

        private readonly GameObject[] penItem = new GameObject[2];
        private readonly bool[] penHeld = new bool[2];

        /// <summary>[manos21] Para las pistas: esa mano lleva una herramienta de dibujo.</summary>
        internal bool HoldsPenIn(bool right) => HoldsPen(right);

        /// <summary>True si esa mano lleva una herramienta de dibujo (pluma, lápiz, pincel). Se mira una vez por objeto.</summary>
        private bool HoldsPen(bool right)
        {
            if (interactor == null) return false;
            interactor.GetVrGripVisual(right, out GameObject item, out bool remote, out _);
            int i = right ? 1 : 0;
            if (item != penItem[i])
            {
                penItem[i] = item;
                penHeld[i] = item != null && item.TryGetComponent(out World.PhysicalTool tool) && tool.Kind == World.PhysicalTool.ToolKind.Pen;
            }
            return penHeld[i] && !remote;
        }

        /// <summary>True si la mano derecha es la principal (la de la herramienta); la otra camina y se teletransporta.</summary>
        public bool MainRight => reader == null || reader.VrMainRight;

        /// <summary>Lo agarrable mas cercano a la palma dentro de <see cref="NearRadius"/> (null si no hay).</summary>
        private VrInventoryBelt belt;

        /// <summary>
        /// Pellizco que agarra (manos6, pedido de Tamara): un lápiz, pluma o pincel al lado de la pinza se toma con los dedos (con el puño
        /// no se puede: la mano choca con la mesa), y en el cinturón el pellizco saca la herramienta como el puño (abajo el visor
        /// rastrea peor y el puño cuesta). Deja el rayo apuntando a la herramienta para que el agarre de siempre la tome.
        /// </summary>
        private bool TryPinchGrab(bool right, Hand hand)
        {
            if (interactor == null) return false;
            if (belt == null) belt = interactor.GetComponent<VrInventoryBelt>();
            if (belt != null && belt.CanGrab(right)) return true;
            Vector3 point = hand.PinchPoint;
            int count = Physics.OverlapSphereNonAlloc(point, HandGestureMath.PenGrabRadius, nearHits, ~0, QueryTriggerInteraction.Collide);
            Collider best = null;
            float bestDistance = float.MaxValue;
            Transform player = interactor.transform.root;
            for (int i = 0; i < count; i++)
            {
                Collider c = nearHits[i];
                World.PhysicalTool tool = c.GetComponentInParent<World.PhysicalTool>();
                if (tool == null || tool.Kind != World.PhysicalTool.ToolKind.Pen || tool.transform.root == player) continue;
                float distance = (NearestPoint(c, point) - point).sqrMagnitude;
                if (distance < bestDistance) { bestDistance = distance; best = c; }
            }
            if (best == null) return false;
            hand.Near = best;
            return true;
        }

        private Collider FindNear(Vector3 point)
        {
            int count = Physics.OverlapSphereNonAlloc(point, NearRadius, nearHits, ~0, QueryTriggerInteraction.Collide);
            Transform self = transform;
            Collider best = null;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider c = nearHits[i];
                if (c.transform.IsChildOf(self)) continue;
                bool grabbable = c.GetComponentInParent<IInteractable>() != null
                                 || (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic && !c.isTrigger);
                if (!grabbable) continue;
                float distance = (NearestPoint(c, point) - point).sqrMagnitude;
                if (distance < bestDistance) { bestDistance = distance; best = c; }
            }
            return best;
        }

        private static Vector3 NearestPoint(Collider c, Vector3 point)
        {
            bool exact = c is BoxCollider || c is SphereCollider || c is CapsuleCollider || (c is MeshCollider mesh && mesh.convex);
            return exact ? c.ClosestPoint(point) : c.bounds.ClosestPoint(point);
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
                      && Pick(source, XRHandJointID.LittleProximal, out s.LittleKnuckle)
                      && Pick(source, XRHandJointID.MiddleIntermediate, out s.MiddleMid);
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

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Hands;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Modelo local de brazos VR. Sigue la cabeza y los mandos sin participar en la física del agarre. Con manos rastreadas
    /// (<see cref="VrHandInput"/>) el mismo modelo sigue la muñeca real y cada dedo apunta como el dedo real (KI-172).
    /// </summary>
    public sealed class VrArmsRig : MonoBehaviour
    {
        public const string FirstPersonLayer = "FirstPersonArms";
        /// <summary>Manos con el estilo del juego (manos32, elegidas por Tamara). Las realistas de antes: «VR/FPS_Arms_VR» (mismos huesos, pose y clip).</summary>
        public const string ModelResource = "VR/FPS_Arms_VR_Cartoon";
        public const string GripClip = "VR_Grip_Reference";
        private const float ShoulderDrop = 0.22f;
        private const float ShoulderBack = 0.09f;
        private static readonly Vector3 ControllerToWrist = new Vector3(0f, 0.07f, -0.036f);

        private PlayerInteractor interactor;
        private Transform head;
        private Arm left;
        private Arm right;
        private Quaternion modelToBody;
        private VrHandInput hands;

        /// <summary>[VR] True si se ven solo las manos (manitos flotantes, KI-186) en vez de los brazos.</summary>
        public bool FloatingHands { get; private set; }

        /// <summary>[VR] Las manos del jugador local (lo que se manda por red a los demás). Null en PC.</summary>
        public static VrArmsRig LocalVr { get; private set; }

        /// <summary>[PC] Los brazos de primera persona del jugador local (espejo30: el cuerpo del espejo sigue sus muñecas). Null en VR.</summary>
        public static VrArmsRig LocalPc { get; private set; }

        /// <summary>[PC] Muñeca (mundo) de una mano de primera persona, como se ve ahora. False en VR o sin brazos.</summary>
        public bool TryGetPcWrist(bool isRight, out Vector3 position)
        {
            Arm arm = isRight ? right : left;
            position = arm != null && pc ? arm.BodyWrist : Vector3.zero;
            return arm != null && pc && isActiveAndEnabled;
        }

        /// <summary>Juntas de XR Hands por dedo (pulgar..meñique) y segmento (3 falanges + yema), en el orden de VrGripPose.</summary>
        private static readonly int[,] HandChain =
        {
            { XRHandJointID.ThumbMetacarpal.ToIndex(), XRHandJointID.ThumbProximal.ToIndex(), XRHandJointID.ThumbDistal.ToIndex(), XRHandJointID.ThumbTip.ToIndex() },
            { XRHandJointID.IndexProximal.ToIndex(), XRHandJointID.IndexIntermediate.ToIndex(), XRHandJointID.IndexDistal.ToIndex(), XRHandJointID.IndexTip.ToIndex() },
            { XRHandJointID.MiddleProximal.ToIndex(), XRHandJointID.MiddleIntermediate.ToIndex(), XRHandJointID.MiddleDistal.ToIndex(), XRHandJointID.MiddleTip.ToIndex() },
            { XRHandJointID.RingProximal.ToIndex(), XRHandJointID.RingIntermediate.ToIndex(), XRHandJointID.RingDistal.ToIndex(), XRHandJointID.RingTip.ToIndex() },
            { XRHandJointID.LittleProximal.ToIndex(), XRHandJointID.LittleIntermediate.ToIndex(), XRHandJointID.LittleDistal.ToIndex(), XRHandJointID.LittleTip.ToIndex() },
        };
        private static readonly int WristJoint = XRHandJointID.Wrist.ToIndex();

        // --- Modo PC (primera persona): el objetivo de cada muneca sale de las manos de la camara, no de mandos.
        private bool pc;
        private Transform rightHold;
        private Transform leftHold;
        // Posición local original (respecto de la cámara) de los puntos de agarre de PC: ahora es respecto del cuerpo (manos-pc), más balanceo.
        private Vector3 leftHoldBase, rightHoldBase;
        private Vector3 lastHeadPos;
        private float bobPhase;
        private float bobSpeed;
        private float retract;
        private float reachShift;
        private float wantShift;
        private readonly RaycastHit[] castHits = new RaycastHit[6];
        internal const float PcShoulderDrop = 0.20f;
        internal const float PcShoulderBack = 0.10f;
        /// <summary>Tope (m) para adelantar los hombros cuando lo agarrado queda fuera del alcance del brazo.</summary>
        private const float PcMaxShift = 0.22f;
        internal const float PcRestGrip = 0.3f;
        private const float PcReach = 0.97f;
        private const float PcCastLength = 0.85f;
        private const float PcCastRadius = 0.12f;
        /// <summary>Cierre de los dedos (0..1) en el que se mide el punto de pinza (medio entre las yemas del pulgar y el índice).</summary>
        private const float PenPinchClose = 0.55f;
        internal static readonly Vector3 PcRestRight = new Vector3(0.22f, -0.22f, 0.46f);
        internal static readonly Vector3 PcRestLeft = new Vector3(-0.22f, -0.22f, 0.46f);
        private static readonly Vector3 PcRetracted = new Vector3(0.14f, -0.42f, 0.16f);

        /// <summary>Manos de PC: reutiliza el modelo de VR colgado de la camara y lo lleva a los puntos de agarre.</summary>
        internal static void MountPc(PlayerInteractor interactor, Transform camera, Transform leftHold, Transform rightHold)
        {
            if (camera == null || leftHold == null || rightHold == null) return;
            GameObject asset = Resources.Load<GameObject>(ModelResource);
            if (asset == null || !VrGripBake.Available)
            {
                Debug.LogWarning("[VrArmsRig] Falta el modelo de brazos o su pose horneada: en PC no se ven las manos.", interactor);
                return;
            }

            GameObject model = Instantiate(asset, camera.parent != null ? camera.parent : camera);
            model.name = "BrazosPC";
            VrArmsRig rig = model.AddComponent<VrArmsRig>();
            rig.pc = true;
            rig.leftHold = leftHold;
            rig.rightHold = rightHold;
            rig.leftHoldBase = leftHold.localPosition;
            rig.rightHoldBase = rightHold.localPosition;
            rig.leftHoldRot = leftHold.localRotation;
            rig.rightHoldRot = rightHold.localRotation;
            if (!rig.Bind(interactor, camera, null, null))
            {
                Debug.LogWarning("[VrArmsRig] El esqueleto de manos está incompleto: en PC no se ven las manos.", interactor);
                model.SetActive(false);
                Destroy(model);
                return;
            }
            LocalPc = rig;
        }

        internal static void Mount(PlayerInteractor interactor, Transform leftController, Transform rightController)
        {
            Transform parent = leftController != null ? leftController.parent : null;
            if (parent == null || rightController == null) return;
            Camera camera = parent.GetComponentInChildren<Camera>();
            if (camera == null) return;

            GameObject asset = Resources.Load<GameObject>(ModelResource);
            if (asset == null || !VrGripBake.Available)
            {
                Debug.LogWarning("[VrArmsRig] Falta el modelo o la pose de agarre horneada. Se muestran los mandos.", interactor);
                return;
            }

            GameObject model = Instantiate(asset, parent);
            model.name = "BrazosVR";
            VrArmsRig rig = model.AddComponent<VrArmsRig>();
            if (!rig.Bind(interactor, camera.transform, leftController, rightController))
            {
                Debug.LogWarning("[VrArmsRig] El esqueleto de manos está incompleto. Se muestran los mandos.", interactor);
                model.SetActive(false);
                Destroy(model);
                return;
            }

            leftController.GetComponent<VrHandVisual>()?.ReplaceController();
            rightController.GetComponent<VrHandVisual>()?.ReplaceController();
        }

        private static Material skinMaterial;
        private static readonly Color SkinTint = new Color(0.97f, 0.76f, 0.69f, 1f);

        /// <summary>Piel lisa rosada (sin la textura del modelo, que la dejaba opaca y con unas muy marcadas).</summary>
        internal static Material SkinMaterial()
        {
            if (skinMaterial != null) return skinMaterial;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return null;
            skinMaterial = new Material(shader) { name = "ManosPiel", hideFlags = HideFlags.HideAndDontSave };
            skinMaterial.SetColor("_BaseColor", SkinTint);
            skinMaterial.SetFloat("_Smoothness", 0.38f);
            skinMaterial.SetFloat("_Metallic", 0f);
            skinMaterial.EnableKeyword("_EMISSION");
            skinMaterial.SetColor("_EmissionColor", new Color(0.16f, 0.06f, 0.05f, 1f));
            return skinMaterial;
        }

        private bool Bind(PlayerInteractor owner, Transform camera, Transform leftController, Transform rightController)
        {
            var bones = new Dictionary<string, Transform>();
            foreach (Transform bone in GetComponentsInChildren<Transform>(true)) bones[bone.name] = bone;
            var skin = GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin == null) return false;

            var leftArm = new Arm(leftController, false);
            var rightArm = new Arm(rightController, true);
            // Pose horneada (KI-172): en la build clip.SampleAnimation no anda sin Animator y dejaba la palma izquierda girada.
            if (!VrGripBake.Apply(bones, false)) return false;
            if (!leftArm.Bind(bones, "L") || !rightArm.Bind(bones, "R")) return false;
            VrGripBake.Apply(bones, true);
            leftArm.CaptureClosed();
            rightArm.CaptureClosed();
            VrGripBake.Apply(bones, false);
            if (TryGetComponent(out Animator animator)) animator.enabled = false;

            Vector3 across = transform.InverseTransformDirection(rightArm.Shoulder - leftArm.Shoulder);
            modelToBody = Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(across, Vector3.up), Vector3.up));
            skin.localBounds = new Bounds(skin.localBounds.center, Vector3.one * 3f);
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Material skinMaterial = SkinMaterial();
            if (skinMaterial != null) skin.sharedMaterial = skinMaterial;
            interactor = owner;
            head = camera;
            int layer = LayerMask.NameToLayer(FirstPersonLayer);
            if (layer >= 0)
            {
                skin.gameObject.layer = layer;
                if (camera.TryGetComponent(out Camera view)) view.cullingMask |= 1 << layer;
            }
            // KI-186 (Tamara): solo las manos, con puño de manga. manos31 (Tamara): en PC también, con la manga más larga y cada mano a la
            // vista solo mientras agarra algo; antes el brazo entero se veía cortado por la cámara al mirar para abajo.
            lookCuffs = VrFloatingHands.Apply(skin, bones, layer, pc ? VrFloatingHands.PcSleeveLength : VrFloatingHands.CuffLength);
            if (lookCuffs != null) { leftArm.Sleeve = SleeveRenderer(lookCuffs[0]); rightArm.Sleeve = SleeveRenderer(lookCuffs[1]); }
            if (!pc)
            {
                LocalVr = this;
                FloatingHands = lookCuffs != null;
                // brazos25: estas manitos NO van al espejo (son de tamaño real, chicas para el cuerpo): PlayerAvatar arma una copia en proporción
                // al cuerpo que solo ve el espejo (antes, avatar23, se reflejaban estas).
                if (!FloatingHands) Debug.LogWarning("[VrArmsRig] No se pudieron armar las manitos flotantes (¿FBX sin Read/Write?): quedan los brazos.", owner);
            }
            // Piel y mangas con el color del vestidor, y que lo sigan si se cambia en el ropero (manos13).
            lookSkin = skin;
            ApplyLocalLook();
            AvatarAppearance.Changed += ApplyLocalLook;
            left = leftArm;
            right = rightArm;
            lastHeadPos = camera.position;
            if (pc) FollowPc(0f); else FollowTracking();
            return true;
        }

        private static Renderer SleeveRenderer(Transform cuff) => cuff != null ? cuff.GetComponent<Renderer>() : null;

        private void OnDestroy()
        {
            if (LocalVr == this) LocalVr = null;
            if (LocalPc == this) LocalPc = null;
            AvatarAppearance.Changed -= ApplyLocalLook;
        }

        private Renderer lookSkin;
        private Transform[] lookCuffs;

        private void ApplyLocalLook()
        {
            VrFloatingHands.TintLook(lookSkin, lookCuffs, AvatarAppearance.Current(AvatarOption.Skin), AvatarAppearance.Current(AvatarOption.Tunic));
            World.MirrorSubjects.Touch();
        }

        // ---- Diagnóstico de manos (manos13): un renglón en el log cuando cambia el modo o el rastreo de una mano, para el logcat del Quest.
        private int diagState = -1;

        private void LogHandsState()
        {
            if (hands == null && interactor != null) hands = interactor.GetComponent<VrHandInput>(); // con mandos quedaba null: un GetComponent por cuadro
            VrHandInput source = hands;
            if (source == null) return;
            VrHandInput.Hand l = source.Get(false), r = source.Get(true);
            int state = (PlatformDetector.HandsActive ? 1 : 0) | (source.AnyHandSeen ? 2 : 0) | (source.AnyControllerSeen ? 4 : 0)
                        | (l.Tracked ? 8 : 0) | (l.Placed ? 16 : 0) | (r.Tracked ? 32 : 0) | (r.Placed ? 64 : 0) | (HandsDriving ? 128 : 0) | (source.ControllersSeenResting ? 256 : 0);
            if (state == diagState) return;
            diagState = state;
            float errL = HandFollowError(false, out float wristL), errR = HandFollowError(true, out float wristR);
            Debug.Log($"[VrArmsRig] manos: modo {(PlatformDetector.HandsActive ? "manos" : "mandos")}, mano vista {source.AnyHandSeen}, " +
                      $"mando rastreado {source.AnyControllerSeen} (apoyado {source.ControllersSeenResting}), brazos siguen manos {HandsDriving}; " +
                      $"izq rastreada {l.Tracked} colocada {l.Placed} (dedo {errL:0}°, muñeca {wristL * 100f:0.0} cm); " +
                      $"der rastreada {r.Tracked} colocada {r.Placed} (dedo {errR:0}°, muñeca {wristR * 100f:0.0} cm)");
        }

        /// <summary>
        /// [Red] Muñeca (mundo) y cierre de cada dedo (0..1, pulgar..meñique) de una mano, como se ve ahora. False en PC o sin brazos.
        /// <paramref name="curls"/> tiene que tener <see cref="VrGripPose.DigitCount"/> lugares.
        /// </summary>
        public bool TryGetHand(bool isRight, out Vector3 position, out Quaternion rotation, float[] curls)
        {
            position = Vector3.zero;
            rotation = Quaternion.identity;
            Arm arm = isRight ? right : left;
            if (pc || arm == null || !isActiveAndEnabled) return false;
            position = arm.WristPosition;
            rotation = arm.WristRotation;
            for (int digit = 0; digit < VrGripPose.DigitCount; digit++) curls[digit] = arm.Grip.MeasuredCurl(digit);
            return true;
        }

        /// <summary>fisica31: centro del puño (mundo) de una mano de VR, como se ve ahora: con lo que se pega y se agarra. False en PC o sin brazos.</summary>
        public bool TryGetFist(bool isRight, out Vector3 center)
        {
            Arm arm = isRight ? right : left;
            bool ok = !pc && arm != null && isActiveAndEnabled;
            center = ok ? arm.FistCenter : Vector3.zero;
            return ok;
        }

        /// <summary>
        /// brazos25: hacia dónde mira la palma de una mano (mundo, unitario), como se ve ahora. False en PC o sin brazos. Lo usa el cuerpo
        /// (PlayerAvatar) para sacar el codo y el giro del antebrazo.
        /// </summary>
        public bool TryGetPalmUp(bool isRight, out Vector3 palmUp)
        {
            palmUp = Vector3.zero;
            Arm arm = isRight ? right : left;
            if (pc || arm == null || !isActiveAndEnabled) return false;
            palmUp = arm.PalmUp;
            return true;
        }

        private void OnEnable() => Application.onBeforeRender += FollowTracking;
        private void OnDisable() => Application.onBeforeRender -= FollowTracking;

        private void LateUpdate()
        {
            if (left == null) return;
            if (pc)
            {
                if (PlatformDetector.IsVR) return;
                FollowPc(Time.deltaTime);
                return;
            }
            if (!PlatformDetector.IsVR) return;
            FollowTracking();
            LogHandsState();
            // Con manos rastreadas los dedos los pone FollowTracking (copian los reales); la pose de agarre es solo de mandos.
            if (HandsDriving) return;
            UpdateGrip(left, false);
            UpdateGrip(right, true);
        }

        [BeforeRenderOrder(100)]
        private void FollowTracking()
        {
            if (pc || left == null || right == null || head == null) return;
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude > 0.0001f) forward.Normalize();
            else forward = transform.rotation * Quaternion.Inverse(modelToBody) * Vector3.forward;
            Quaternion body = Quaternion.LookRotation(forward, Vector3.up);
            transform.SetPositionAndRotation(head.position - Vector3.up * ShoulderDrop - forward * ShoulderBack,
                body * modelToBody);

            Vector3 bodyRight = body * Vector3.right;
            if (HandsDriving)
            {
                // Mano sin rastreo: queda quieta en la ultima pose (no salta al mando virtual).
                FollowHand(left, false, -bodyRight, forward);
                FollowHand(right, true, bodyRight, forward);
            }
            else
            {
                left.FollowController(-bodyRight, forward);
                right.FollowController(bodyRight, forward);
            }
            Pulled(left, false, -bodyRight, forward);
            Pulled(right, true, bodyRight, forward);
        }

        /// <summary>fisica31: lo máximo (m) que la mano que se ve se separa de la real cuando otro jugador la mueve; más allá, arrastra el cuerpo.</summary>
        private const float VrPullMax = 0.3f;

        /// <summary>[VR] Otro jugador le agarró el brazo (<see cref="ArmReach"/>): la mano que se ve va hacia donde la llevan.</summary>
        private static void Pulled(Arm arm, bool isRight, Vector3 outward, Vector3 forward)
        {
            if (!ArmReach.TryGet(isRight, out Vector3 point, out float weight)) return;
            Vector3 wrist = arm.WristPosition;
            arm.Follow(wrist + Vector3.ClampMagnitude(point - wrist, VrPullMax) * weight, arm.PalmRotation,
                outward * 0.6f - Vector3.up - forward * 0.2f, forward, false);
        }

        /// <summary>True si los brazos siguen manos rastreadas en vez de mandos.</summary>
        private bool HandsDriving
        {
            get
            {
                if (!PlatformDetector.HandsActive) return false;
                if (hands == null && interactor != null) hands = interactor.GetComponent<VrHandInput>();
                return hands != null && hands.Rig != null;
            }
        }

        private void FollowHand(Arm arm, bool isRight, Vector3 outward, Vector3 forward)
        {
            VrHandInput.Hand hand = hands.Get(isRight);
            if (!hand.Tracked || !hand.Placed) return;
            Transform rig = hands.Rig;
            Vector3 wrist = rig.TransformPoint(hand.Joints[WristJoint]);
            Vector3 along = rig.TransformPoint(hand.Sample.MiddleKnuckle) - wrist;
            Vector3 palmNormal = rig.TransformDirection(HandGestureMath.PalmNormal(hand.Sample, isRight));
            if (along.sqrMagnitude < 1e-6f || palmNormal.sqrMagnitude < 1e-6f) return;
            arm.Follow(wrist, Quaternion.LookRotation(along, palmNormal), outward * 0.6f - Vector3.up - forward * 0.2f, forward, false);
            Vector3[] joints = hand.Joints;
            for (int digit = 0; digit < VrGripPose.DigitCount; digit++)
                arm.Grip.Retarget(digit, rig.TransformPoint(joints[HandChain[digit, 0]]), rig.TransformPoint(joints[HandChain[digit, 1]]),
                    rig.TransformPoint(joints[HandChain[digit, 2]]), rig.TransformPoint(joints[HandChain[digit, 3]]));
        }

        /// <summary>
        /// [Harness] Error (grados) entre la direccion de la falange media del indice del modelo y la real, y distancia (m) de la
        /// muñeca del modelo a la real, tras seguir la mano una vez. -1 si no hay mano rastreada o brazos de VR.
        /// </summary>
        public float HandFollowError(bool isRight, out float wristMeters)
        {
            wristMeters = -1f;
            if (pc || left == null || !HandsDriving) return -1f;
            VrHandInput.Hand hand = hands.Get(isRight);
            if (!hand.Tracked || !hand.Placed) return -1f;
            FollowTracking();
            Arm arm = isRight ? right : left;
            Transform rig = hands.Rig;
            wristMeters = Vector3.Distance(arm.WristPosition, rig.TransformPoint(hand.Joints[WristJoint]));
            Vector3 real = rig.TransformPoint(hand.Joints[HandChain[1, 2]]) - rig.TransformPoint(hand.Joints[HandChain[1, 1]]);
            Vector3 model = arm.Grip.Joint(1, 2).position - arm.Grip.Joint(1, 1).position;
            return Vector3.Angle(real, model);
        }

        /// <summary>
        /// [Harness] Con mandos: tras seguirlos una vez, grados entre la palma del modelo (medida en los huesos de los nudillos) y la
        /// de la mano real que sostiene el mando, y entre sus nudillos (<paramref name="knucklesDegrees"/>). -1 en PC, con manos
        /// rastreadas o sin brazos de VR. Ver <c>Tools/pendiente/manos2/ManosPalma.RunCommand.cs</c>.
        /// </summary>
        public float ControllerPalmError(bool isRight, out float knucklesDegrees)
        {
            knucklesDegrees = -1f;
            if (pc || left == null || right == null || HandsDriving) return -1f;
            FollowTracking();
            return (isRight ? right : left).PalmError(out knucklesDegrees);
        }

        /// <summary>
        /// [Harness] Con mandos y <paramref name="item"/> en esa mano (sin interactor): sigue al mando una vez, cierra los dedos sobre lo
        /// agarrado y devuelve la distancia (m) del punto de pinza de la mano al mando (donde agarre pone el punto de pinza de la pluma).
        /// <paramref name="curls"/> (5 lugares, pulgar..meñique) recibe cuánto cerró cada dedo. -1 si no hay brazos de VR o hay manos.
        /// Ver <c>Tools/pendiente/manos5/ManosPinza.RunCommand.cs</c>.
        /// </summary>
        public float ControllerPinchError(bool isRight, GameObject item, float[] curls)
        {
            if (pc || left == null || right == null || HandsDriving) return -1f;
            Arm arm = isRight ? right : left;
            arm.PenInHand = item != null && arm.HoldsPen(item);
            FollowTracking();
            arm.Grip.Update(item, false, true, 0f, 10f);
            for (int digit = 0; digit < VrGripPose.DigitCount && curls != null && digit < curls.Length; digit++) curls[digit] = arm.Grip.MeasuredCurl(digit);
            return Vector3.Distance(arm.PenInHand ? arm.PinchPoint : arm.FistCenter, arm.ControllerPosition);
        }

        // manos-pc: marco del cuerpo (giro con inercia y solo una parte de la inclinación de la mirada) e idle sutil.
        private bool bodyReady;
        private float bodyYaw, bodyPitch, yawVelocity, pitchVelocity, idleTime;
        private Quaternion leftHoldRot = Quaternion.identity, rightHoldRot = Quaternion.identity;

        /// <summary>[Harness] Manos pegadas a la cámara como antes de manos-pc (solo para las capturas de «antes»).</summary>
        internal static bool HarnessCameraAnchored;

        /// <summary>[PC] Marco del cuerpo de este cuadro (lo usan los brazos y los puntos de agarre). Para el harness.</summary>
        public Quaternion PcBodyFrame => HandToolPoseMath.BodyFrame(bodyYaw, bodyPitch);

        /// <summary>
        /// PC (manos-pc): los brazos y lo agarrado cuelgan del CUERPO, no de la cámara: siguen el giro con un poco de retraso y solo
        /// una parte de la inclinación de la mirada (mirar arriba las saca de la vista, mirar abajo las muestra). Encima, balanceo al
        /// caminar, respiración y dedos que se relajan de a poco. Antes iban pegadas a la cámara (Tamara: «un png pegado en el HUD»).
        /// </summary>
        private void FollowPc(float dt)
        {
            if (left == null || right == null || head == null || interactor == null) return;
            Vector3 euler = head.rotation.eulerAngles;
            float wantPitch = HarnessCameraAnchored ? euler.x : HandToolPoseMath.BodyPitch(euler.x);
            if (!bodyReady || dt <= 0f || HarnessCameraAnchored)
            {
                bodyReady = true;
                bodyYaw = euler.y;
                bodyPitch = wantPitch;
                yawVelocity = pitchVelocity = 0f;
            }
            else
            {
                bodyYaw = HandToolPoseMath.LagAngle(bodyYaw, euler.y, ref yawVelocity, HandToolPoseMath.YawLagTime, HandToolPoseMath.MaxYawLag, dt);
                bodyPitch = Mathf.SmoothDamp(bodyPitch, wantPitch, ref pitchVelocity, HandToolPoseMath.PitchLagTime, Mathf.Infinity, dt);
            }
            Quaternion frame = HandToolPoseMath.BodyFrame(bodyYaw, bodyPitch);
            Quaternion yawOnly = Quaternion.Euler(0f, bodyYaw, 0f);

            Vector3 headPos = head.position;
            float speed = dt > 0.0001f ? Vector3.ProjectOnPlane(headPos - lastHeadPos, Vector3.up).magnitude / dt : 0f;
            lastHeadPos = headPos;
            bobSpeed = Mathf.Lerp(bobSpeed, Mathf.Clamp01(speed / 5f), PcArmsMath.Smoothing(8f, dt));
            bobPhase += dt * (4f + 6f * bobSpeed);
            Vector2 bob = PcArmsMath.Bob(bobPhase, bobSpeed, 0.012f);
            idleTime += dt;

            retract = Mathf.Lerp(retract, WallRetraction(), PcArmsMath.Smoothing(12f, dt));

            // Hombros adelantados lo que haga falta para que la mano llegue a lo agarrado (medido el cuadro anterior).
            reachShift = Mathf.Lerp(reachShift, wantShift, PcArmsMath.Smoothing(10f, dt));
            if (dt <= 0f) reachShift = wantShift;
            wantShift = 0f;
            // Lo agarrado cuelga de estos puntos: van con el cuerpo y llevan el mismo balanceo que la mano (mismo offset y ritmo).
            PlaceHold(leftHold, leftHoldBase, leftHoldRot, headPos, frame, bob, HandToolPoseMath.Idle(idleTime, -1f));
            PlaceHold(rightHold, rightHoldBase, rightHoldRot, headPos, frame, bob, HandToolPoseMath.Idle(idleTime, 1f));
            transform.SetPositionAndRotation(headPos + yawOnly * new Vector3(0f, -PcShoulderDrop, -PcShoulderBack + reachShift),
                yawOnly * modelToBody);
            Vector3 camRight = frame * Vector3.right;
            Vector3 camForward = frame * Vector3.forward;
            Vector3 camDown = frame * Vector3.down;

            UpdatePcArm(left, false, frame, bob, camRight, camForward, camDown, dt);
            UpdatePcArm(right, true, frame, bob, camRight, camForward, camDown, dt);
            bool any = left.Shown > 0f || right.Shown > 0f;
            if (lookSkin != null && lookSkin.enabled != any) lookSkin.enabled = any;
        }

        /// <summary>
        /// [PC] manos31: la mano se ve solo mientras agarra algo (o la estira para empujar o agarrar a otro jugador, o se la agarran). Sube
        /// desde abajo de la vista al agarrar y vuelve a bajar al soltar.
        /// </summary>
        private static void ShowPcHand(Arm arm, bool wanted, float dt)
        {
            arm.Shown = PcArmsMath.StepShown(arm.Shown, wanted, dt);
            arm.SetVisible(arm.Shown > 0f);
        }

        /// <summary>Punto de agarre en el marco del cuerpo (su posición original respecto de la cámara) más balanceo e idle.</summary>
        private void PlaceHold(Transform hold, Vector3 baseLocal, Quaternion baseRot, Vector3 headPos, Quaternion frame, Vector2 bob, Vector3 idle)
        {
            if (hold == null) return;
            hold.SetPositionAndRotation(headPos + frame * (baseLocal + new Vector3(bob.x, bob.y, 0f) + idle), frame * baseRot);
        }

        private void UpdatePcArm(Arm arm, bool isRight, Quaternion frame, Vector2 bob, Vector3 camRight, Vector3 camForward,
            Vector3 camDown, float dt)
        {
            interactor.GetPcGripVisual(isRight, out GameObject item, out bool remote, out Transform dragged);
            Transform hold = isRight ? rightHold : leftHold;
            Vector3 headPos = head.position;
            float side = isRight ? 1f : -1f;
            Vector3 retracted = headPos + frame * new Vector3(PcRetracted.x * side, PcRetracted.y, PcRetracted.z);
            Vector3 bend = camRight * (side * 0.6f) + camDown - camForward * 0.2f;
            Vector3 sway = frame * (new Vector3(bob.x, bob.y, 0f) + HandToolPoseMath.Idle(idleTime, side));
            bool reaching = ArmReach.TryGet(isRight, out Vector3 reachPoint, out float reachWeight); // fisica31
            ShowPcHand(arm, item != null || remote || reaching, dt);
            // Guardada: baja al costado, fuera de la vista. Con algo en la mano sube en un instante.
            float away = Mathf.Max(retract, 1f - Mathf.SmoothStep(0f, 1f, arm.Shown));

            // manos-pc: herramienta con pose de agarre (data): la muñeca va donde dice la pose y la herramienta, a la mano.
            World.ToolGripPose pose = item != null ? arm.GripPoseOf(item) : null;
            if (pose != null)
            {
                Vector3 wristLocal = pose.pcWristPosition;
                Quaternion palmLocal = pose.PcWristRotation;
                if (!isRight) HandToolPoseMath.Mirror(ref wristLocal, ref palmLocal);
                Vector3 wristTarget = Vector3.Lerp(headPos + frame * wristLocal, retracted, away) + sway;
                if (reaching) wristTarget = Vector3.Lerp(wristTarget, reachPoint, reachWeight);
                arm.BodyWrist = wristTarget;
                arm.Follow(wristTarget, frame * palmLocal, bend, camForward, true);
                for (int digit = 0; digit < VrGripPose.DigitCount; digit++) arm.Grip.Drive(digit, pose.Curl(digit), dt);
                ToolInHand(pose, isRight, arm, out Vector3 toolPos, out Quaternion toolRot);
                item.transform.SetPositionAndRotation(toolPos, toolRot);
                return;
            }

            Vector3 target;
            if (item != null)
                target = hold.position;
            else if (remote && dragged != null)
                target = dragged.position;
            else
                target = headPos + frame * (isRight ? PcRestRight : PcRestLeft);
            // Con algo agarrado el balanceo ya viene en el punto de agarre (PlaceHold): no se suma dos veces.
            // El cuerpo del espejo sigue la mano como si estuviera a la vista (espejo30), aunque en primera persona esté guardada.
            arm.BodyWrist = Vector3.Lerp(target, retracted, retract);
            target = Vector3.Lerp(target, retracted, away);
            if (item == null) target += sway;
            if (reaching)
            {
                target = Vector3.Lerp(target, reachPoint, reachWeight);
                arm.BodyWrist = Vector3.Lerp(arm.BodyWrist, reachPoint, reachWeight);
            }

            Vector3 handForward = (camForward - camDown * 0.30f - camRight * (0.12f * side)).normalized;
            Vector3 palmNormal = (-camRight * side - camDown * -0.25f).normalized;
            Quaternion palm = Quaternion.LookRotation(handForward, palmNormal);
            if (item != null)
            {
                // El centro del puño va al punto de agarre; si el brazo no llega, se adelanta el hombro.
                target -= arm.FistOffset(palm);
                wantShift = Mathf.Max(wantShift, arm.ReachShift(target, reachShift));
            }
            arm.Follow(target, palm, bend, camForward, true);
            if (item == null && !remote)
            {
                // Mano libre: dedos relajados que se mueven apenas, cada uno a su ritmo (idle sutil).
                for (int digit = 0; digit < VrGripPose.DigitCount; digit++)
                    arm.Grip.Drive(digit, reaching ? 0.9f : HandToolPoseMath.IdleCurl(PcRestGrip, idleTime, digit), dt); // empujar o agarrar a otro: puño
                return;
            }
            // Mientras la mano sube todavía no toca el objeto: los dedos se ajustan a él al llegar.
            arm.Grip.Update(item, remote || arm.Shown < 1f, false, Time.unscaledTime, dt, PcRestGrip);
        }

        /// <summary>Dónde va la herramienta según su pose, sobre la muñeca y la palma como están ahora (la izquierda, en espejo).</summary>
        private static void ToolInHand(World.ToolGripPose pose, bool isRight, Arm arm, out Vector3 position, out Quaternion rotation)
        {
            Vector3 local = pose.toolPosition;
            Quaternion localRot = pose.ToolRotation;
            if (!isRight) HandToolPoseMath.Mirror(ref local, ref localRot);
            HandToolPoseMath.ToWorld(arm.WristPosition, arm.PalmRotation, local, localRot, out position, out rotation);
        }

        /// <summary>
        /// [Harness] PC: acomoda los brazos ya (sin esperar LateUpdate) y devuelve la distancia (m) entre el centro del puño y el punto
        /// de agarre de esa mano; -1 si no hay brazos de PC o la mano esta vacia.
        /// </summary>
        public float PcGripError(bool isRight)
        {
            if (!pc || left == null || interactor == null) return -1f;
            interactor.GetPcGripVisual(isRight, out GameObject item, out _, out _);
            if (item == null) return -1f;
            for (int i = 0; i < 3; i++) FollowPc(0f);
            Transform hold = isRight ? rightHold : leftHold;
            Arm arm = isRight ? right : left;
            World.ToolGripPose pose = arm.GripPoseOf(item);
            if (pose != null)
            {
                // manos-pc: la herramienta va donde dice su pose, medida sobre la muñeca real.
                ToolInHand(pose, isRight, arm, out Vector3 want, out _);
                return Vector3.Distance(item.transform.position, want);
            }
            return Vector3.Distance(arm.HoldsPen(item) ? arm.PinchPoint : arm.FistCenter, hold.position);
        }

        /// <summary>
        /// [Harness] PC (manos-pc): acomoda los brazos ya, sin retraso (como el primer cuadro), y cuenta cuántas manos (el medio de los dedos) caen dentro de
        /// la vista de <paramref name="view"/> (0..2). -1 si no hay brazos de PC.
        /// </summary>
        public int PcHandsInView(Camera view)
        {
            if (!pc || left == null || interactor == null || view == null) return -1;
            for (int i = 0; i < 3; i++) FollowPc(0f);
            int seen = 0;
            Vector3 l = view.WorldToViewportPoint(left.FistCenter), r = view.WorldToViewportPoint(right.FistCenter);
            if (left.Shown > 0f && l.z > 0f && l.x > 0f && l.x < 1f && l.y > 0f && l.y < 1f) seen++;
            if (right.Shown > 0f && r.z > 0f && r.x > 0f && r.x < 1f && r.y > 0f && r.y < 1f) seen++;
            return seen;
        }

        private float WallRetraction()
        {
            int count = Physics.SphereCastNonAlloc(head.position, PcCastRadius, head.forward, castHits, PcCastLength,
                ~0, QueryTriggerInteraction.Ignore);
            float nearest = PcCastLength;
            Transform owner = interactor.transform;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = castHits[i];
                if (hit.distance <= 0f || hit.collider.transform.IsChildOf(owner)) continue;
                Rigidbody body = hit.collider.attachedRigidbody;
                if (body != null && !body.isKinematic) continue;
                if (hit.distance < nearest) nearest = hit.distance;
            }
            return PcArmsMath.Retraction(nearest, PcCastLength, 0.25f);
        }

        private void UpdateGrip(Arm arm, bool isRight)
        {
            interactor.GetVrGripVisual(isRight, out GameObject item, out bool remote, out float grip, out float index);
            // Pluma, lápiz o pincel: la mano los toma en pinza (pulgar, índice y mayor), no en puño (manos5). FollowController lo lee.
            arm.PenInHand = item != null && !remote && arm.HoldsPen(item);
            arm.Grip.Update(item, remote, grip, index, Time.unscaledTime, Time.unscaledDeltaTime);
        }

        internal sealed class Arm
        {
            internal readonly VrGripPose Grip = new VrGripPose();
            private readonly Transform controller;
            internal readonly bool IsRight;
            private Transform upper;
            private Transform forearm;
            private Transform wrist;
            private Transform indexTip;
            private Vector3 openTip;
            private Vector3 handForward;
            private Vector3 palmNormal;
            private Quaternion upperOffset;
            private Quaternion forearmOffset;
            private Quaternion wristOffset;
            private float upperLength;
            private float forearmLength;
            private readonly Transform[] fingers = new Transform[4];
            private Vector3 fistLocal;
            private Transform thumbTip;
            private Vector3 openPinch;
            private Vector3 pinchLocal;
            private Transform indexKnuckle, pinkyKnuckle;
            private float palmSign = 1f;

            internal Arm(Transform controller, bool isRight)
            {
                this.controller = controller;
                IsRight = isRight;
            }

            internal Vector3 Shoulder => upper.position;
            internal Vector3 WristPosition => wrist.position;
            /// <summary>[PC] Muñeca para el cuerpo del espejo (aunque la mano esté guardada).</summary>
            internal Vector3 BodyWrist;
            /// <summary>[PC] Cuánto está a la vista (0 = guardada, 1 = en su lugar).</summary>
            internal float Shown;
            internal Renderer Sleeve;
            private bool visible = true;
            private Vector3 wristScale;

            /// <summary>[PC] Muestra o esconde esta mano. Las dos comparten la malla: la guardada se encoge a nada en su muñeca.</summary>
            internal void SetVisible(bool on)
            {
                if (visible == on) return;
                visible = on;
                if (wristScale == Vector3.zero) wristScale = wrist.localScale;
                wrist.localScale = on ? wristScale : wristScale * 1e-4f;
                if (Sleeve != null) Sleeve.enabled = on;
            }
            internal Quaternion WristRotation => wrist.rotation;
            /// <summary>brazos25: hacia dónde mira la palma (mundo).</summary>
            internal Vector3 PalmUp => wrist.rotation * Quaternion.Inverse(wristOffset) * Vector3.up;

            private GameObject penItem;
            private bool penHeld;

            /// <summary>True si lo agarrado es una herramienta de dibujo (pluma, lápiz, pincel). Se mira una vez por objeto.</summary>
            internal bool HoldsPen(GameObject item)
            {
                if (item != penItem)
                {
                    penItem = item;
                    penHeld = item.TryGetComponent(out World.PhysicalTool tool) && tool.Kind == World.PhysicalTool.ToolKind.Pen;
                }
                return penHeld;
            }

            private GameObject poseItem;
            private World.ToolGripPose poseOfItem;

            /// <summary>manos-pc: la pose de agarre (data) de lo agarrado, si es una herramienta que la tiene. Se mira una vez por objeto.</summary>
            internal World.ToolGripPose GripPoseOf(GameObject item)
            {
                if (item != poseItem)
                {
                    poseItem = item;
                    poseOfItem = item != null && item.TryGetComponent(out World.PhysicalTool tool) ? tool.GripPose : null;
                }
                return poseOfItem;
            }

            /// <summary>Marco de la palma (mundo): +Z hacia los nudillos, +Y saliendo de la palma. Es el marco de <see cref="World.ToolGripPose"/>.</summary>
            internal Quaternion PalmRotation => wrist.rotation * Quaternion.Inverse(wristOffset);

            /// <summary>Punto de pinza de la mano (entre las yemas del pulgar y el índice a medio cerrar), en mundo.</summary>
            internal Vector3 PinchPoint => wrist.position + wrist.rotation * pinchLocal;

            /// <summary>Del punto de pinza a la muneca, para una orientacion de palma dada.</summary>
            internal Vector3 PinchOffset(Quaternion palm) => palm * wristOffset * pinchLocal;

            internal bool Bind(Dictionary<string, Transform> bones, string side)
            {
                if (!bones.TryGetValue("upper_arm." + side, out upper) ||
                    !bones.TryGetValue("forearm." + side, out forearm) ||
                    !bones.TryGetValue("hand." + side, out wrist) || !Grip.Bind(bones, side)) return false;
                Grip.Capture(false);
                Vector3 a = forearm.position - upper.position;
                Vector3 b = wrist.position - forearm.position;
                Vector3 normal = Vector3.Cross(a, b).normalized;
                upperLength = a.magnitude;
                forearmLength = b.magnitude;
                upperOffset = Quaternion.Inverse(Quaternion.LookRotation(a, normal)) * upper.rotation;
                forearmOffset = Quaternion.Inverse(Quaternion.LookRotation(b, normal)) * forearm.rotation;

                indexTip = bones["tip_index." + side];
                openTip = indexTip.position;
                if (!bones.TryGetValue("tip_thumb." + side, out thumbTip)) return false;
                openPinch = Quaternion.Inverse(wrist.rotation) * ((thumbTip.position + indexTip.position) * 0.5f - wrist.position);
                indexKnuckle = bones["f_index.01." + side];
                pinkyKnuckle = bones["f_pinky.01." + side];
                Vector3 index = indexKnuckle.position;
                Vector3 pinky = pinkyKnuckle.position;
                handForward = ((index + pinky) * 0.5f - wrist.position).normalized;
                palmNormal = Vector3.Cross(index - pinky, handForward).normalized;
                string[] names = { "f_index.02.", "f_middle.02.", "f_ring.02.", "f_pinky.02." };
                for (int i = 0; i < names.Length; i++)
                    if (!bones.TryGetValue(names[i] + side, out fingers[i])) return false;
                return true;
            }

            internal void CaptureClosed()
            {
                Grip.Capture(true);
                if (Vector3.Dot(indexTip.position - openTip, palmNormal) < 0f) { palmNormal = -palmNormal; palmSign = -1f; }
                wristOffset = Quaternion.Inverse(Quaternion.LookRotation(handForward, palmNormal)) * wrist.rotation;
                // Centro del puño cerrado (falanges medias) relativo a la muneca, en metros del mundo.
                fistLocal = Quaternion.Inverse(wrist.rotation) * (FistCenter - wrist.position);
                Vector3 closedPinch = Quaternion.Inverse(wrist.rotation) * ((thumbTip.position + indexTip.position) * 0.5f - wrist.position);
                pinchLocal = Vector3.Lerp(openPinch, closedPinch, PenPinchClose);
            }

            internal Vector3 FistCenter
            {
                get
                {
                    Vector3 center = Vector3.zero;
                    for (int i = 0; i < fingers.Length; i++) center += fingers[i].position;
                    return center / fingers.Length;
                }
            }

            /// <summary>Del centro del puño a la muneca, para una orientacion de palma dada.</summary>
            internal Vector3 FistOffset(Quaternion palm) => palm * wristOffset * fistLocal;

            /// <summary>Cuanto adelantar el hombro (ya adelantado <paramref name="current"/>) para llegar a la muneca objetivo (PC).</summary>
            internal float ReachShift(Vector3 target, float current) =>
                PcArmsMath.ReachShift(upper.position, target, upperLength + forearmLength, PcReach, PcMaxShift, current);

            /// <summary>Lleva una herramienta de dibujo (lo pone UpdateGrip): la mano va en pinza sobre su punto de agarre.</summary>
            internal bool PenInHand;

            internal void FollowController(Vector3 outward, Vector3 forward)
            {
                if (controller == null) return;
                Vector3 bend = outward * 0.6f - Vector3.up - forward * 0.2f;
                // Palma hacia el cuerpo (+X del mando izquierdo, -X del derecho) y nudillos de la muñeca al puño. Antes la palma
                // iba al eje del mango en las dos manos: cada mano quedaba girada 90° hacia un lado distinto.
                Quaternion palm = VrArmMath.ControllerPalm(controller.rotation, IsRight, ControllerToWrist);
                // Con pluma (KI-163 en VR): agarre pone su punto de pinza (a 3,5 cm de la punta) en el mando; acá va ahí el punto de pinza
                // de la mano (entre las yemas del pulgar y el índice), como en PC. Antes iba el puño y la pluma salía de adentro de la
                // mano, tomada como un puñal. Los dedos se cierran solos hasta tocarla (VrGripPose): pulgar, índice y mayor la apoyan,
                // anular y meñique quedan doblados.
                Vector3 target = PenInHand ? controller.position - PinchOffset(palm) : controller.TransformPoint(ControllerToWrist);
                Follow(target, palm, bend, forward, false);
            }

            /// <summary>Posición del mando (con pluma, ahí va su punto de pinza).</summary>
            internal Vector3 ControllerPosition => controller != null ? controller.position : Vector3.zero;

            /// <summary>
            /// [Harness] Ángulos (grados) entre la palma y los nudillos del modelo y los de la mano real que sostiene el mando
            /// (convención grip de OpenXR, ver <see cref="VrArmMath.ControllerPalm"/>). Medido sobre los huesos, no sobre la cuenta.
            /// </summary>
            internal float PalmError(out float knucklesDegrees)
            {
                Vector3 realPalm = controller.rotation * (IsRight ? Vector3.left : Vector3.right);
                Vector3 realKnuckles = controller.rotation * -ControllerToWrist;
                Vector3 across = indexKnuckle.position - pinkyKnuckle.position;
                Vector3 modelKnuckles = ((indexKnuckle.position + pinkyKnuckle.position) * 0.5f - wrist.position).normalized;
                Vector3 modelPalm = Vector3.Cross(across, modelKnuckles).normalized * palmSign;
                knucklesDegrees = Vector3.Angle(Vector3.ProjectOnPlane(modelKnuckles, realPalm), realKnuckles);
                return Vector3.Angle(modelPalm, realPalm);
            }

            /// <summary>Lleva el brazo a una muneca y orientacion de palma. clamp = recorta el objetivo al alcance (PC).</summary>
            internal void Follow(Vector3 target, Quaternion palm, Vector3 bend, Vector3 forward, bool clamp)
            {
                Vector3 shoulder = upper.position;
                if (clamp) target = PcArmsMath.ClampReach(shoulder, target, upperLength + forearmLength, PcReach);
                Vector3 elbow = VrArmMath.Elbow(shoulder, target, bend, forward, upperLength, forearmLength, out Vector3 normal);
                upper.rotation = Quaternion.LookRotation(elbow - shoulder, normal) * upperOffset;
                forearm.SetPositionAndRotation(elbow, Quaternion.LookRotation(target - elbow, normal) * forearmOffset);
                wrist.SetPositionAndRotation(target, palm * wristOffset);
            }
        }
    }
}

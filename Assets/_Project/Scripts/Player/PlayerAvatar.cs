using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>Representación del jugador local para la cámara de escena y otras cámaras del mundo.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMovement))]
    [DefaultExecutionOrder(100)]
    public sealed class PlayerAvatar : MonoBehaviour
    {
        public const string VisualLayer = "LocalAvatar";
        public const string VisualName = "AvatarLocal";

        /// <summary>Cuerpo liviano (3 mallas: cuerpo, cara y pelo) con los mismos huesos que <see cref="modelAsset"/>.</summary>
        internal const string LightModelResource = "Avatar/AvatarLiviano";
        // Aire de los límites de la malla (m del modelo): el cuerpo es una sola pieza y las manos pueden quedar a un brazo del torso.
        private const float BoundsMargin = 1.2f;

        [SerializeField, Tooltip("Modelo por piezas con rig de cuerpo completo. Se usa si falta Resources/Avatar/AvatarLiviano y para el sombrerito del Brushbuddy.")]
        private GameObject modelAsset;

        [SerializeField, Min(0.01f), Tooltip("Escala uniforme del cuerpo visual. Se aplica antes de medir el rig.")]
        private float visualScale = 1.35f;

        private const float LowBend = 0.23f;
        private const float IdleBreathHz = 0.27f;
        private const float WalkingSpeed = 0.2f;
        private const float SettleThreshold = 0.105f;
        private const float FloorRayHeight = 0.43f;
        private readonly RaycastHit[] floorHits = new RaycastHit[8];
        private readonly Leg[] legs = new Leg[2];
        private readonly Arm[] arms = new Arm[2];

        private PlayerMovement movement;
        private Camera view;
        private Camera[] playerCameras;
        private int[] cameraMasks;
        private int bodyLayerMask;
        private Transform model;
        private AvatarAppearance appearance;
        // multiplayer6: pivote del cuerpo, hijo de la raíz. Gira en Y para acompañar a la cabeza (BodyTurnMath): toda la pose (piernas,
        // pasos, brazos, torso) se arma en su marco. En PC la cámara gira con la raíz y el pivote queda en 0.
        private Transform frame;
        private BodyTurnMath.State turn;
        // multiplayer22: IK de cuerpo completo liviano (FullBodyIkMath). El torso sigue a la cabeza con retardo y los brazos van a las manos
        // (VR: las muñecas seguidas; PC: el punto de agarre de la mano que sostiene algo).
        private FullBodyIkMath.Torso torso;
        private PlayerInteractor interactor;
        private LocalPlayerContext context;
        private Transform rightHold, leftHold;
        private readonly float[] reachWeight = new float[2];
        private readonly bool[] hideHand = new bool[2]; // avatar23: en VR se ven (y se reflejan) las manitos; la mano del modelo se esconde
        private readonly Vector3[] reachTarget = new Vector3[2];
        private readonly float[] wristCurls = new float[VrGripPose.DigitCount];
        // brazos25: palma de cada mano de VR (codo y giro del antebrazo), altura de los ojos calibrada (largo del brazo) y manitos del espejo.
        private readonly Vector3[] palmUp = new Vector3[2];
        private float eyeHeight;
        private float armScale = 1f;
        private float avatarHandLength;
        private VrRemoteHands mirrorHands;
        private bool mirrorHandsTried;

        // altura25: la escala del prefab (visualScale antes de ajustarla a los ojos) y la altura de ojos de pie del jugador local.
        private float configuredScale = -1f;
        private float ConfiguredScale { get { if (configuredScale < 0f) configuredScale = visualScale; return configuredScale; } }

        /// <summary>
        /// altura25: altura de los ojos de pie (m sobre los pies) para la que se armó el cuerpo del jugador local: en VR la altura fija del
        /// personaje (<see cref="VrHeadHeight.StandEye"/>, KI-171), en PC la de la cámara. 0 hasta que se arma. La manda Net.NetPlayer.
        /// </summary>
        internal static float LocalStandingEye { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => LocalStandingEye = 0f;

        /// <summary>Modelo por piezas (asset, sin instanciar). Lo usa el sombrerito del Brushbuddy, que necesita el sombrero suelto.</summary>
        internal GameObject ModelAsset => modelAsset;

        private GameObject body;
        /// <summary>Modelo que se ve: el liviano; si falta, el de piezas.</summary>
        private GameObject Body
        {
            get
            {
                if (body == null) body = Resources.Load<GameObject>(LightModelResource);
                return body != null ? body : modelAsset;
            }
        }

        /// <summary>Copia del cuerpo. Cada vértice sigue a un solo hueso: se lo dice al motor para que no mezcle cuatro.</summary>
        private Transform InstantiateBody(Transform parent)
        {
            Transform copy = Instantiate(Body, parent, false).transform;
            foreach (var skin in copy.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                skin.quality = SkinQuality.Bone1;
                Bounds bounds = skin.localBounds;
                bounds.Expand(BoundsMargin);
                skin.localBounds = bounds;
            }
            return copy;
        }
        private Transform pelvis;
        private Transform spine;
        private Transform chest;
        private Transform head;
        private Vector3 basePelvis;
        private Quaternion basePelvisRotation;
        private Quaternion baseSpine;
        private Quaternion baseChest;
        private Quaternion headInPlayer;
        private Vector3 previousPosition;
        private Vector3 previousForward;
        private Vector3 velocity;
        private Vector3 torsoLean;
        private Vector3 stepDirection;
        private float lowerBody;
        private float armSwing;
        private float weightShift;
        private float supportDrop;
        private float lateralSupportOffset;
        private float idleTime;
        private float stepSpeed;
        private int stepping = -1;
        private int nextLeg;
        private bool wasGrounded;

        private void Start()
        {
            movement = GetComponent<PlayerMovement>();
            interactor = GetComponent<PlayerInteractor>();
            context = GetComponent<LocalPlayerContext>();
            int layer = LayerMask.NameToLayer(VisualLayer);
            if (Body == null || layer < 0)
            {
                Debug.LogWarning("[PlayerAvatar] Falta el modelo o la capa LocalAvatar.", this);
                return;
            }

            frame = new GameObject("CuerpoGiro").transform;
            frame.SetParent(transform, false);
            model = InstantiateBody(frame);
            model.name = VisualName;
            float applied = ConfiguredScale;
            model.localScale *= applied;
            Dictionary<string, Transform> bones = MapRig(model, layer);
            // altura25: el cuerpo se agranda o achica para que sus ojos queden a la altura de la cámara (antes la vista de VR quedaba en el
            // cuello). Se escala antes de medir el rig; visualScale pasa a ser esa escala (la marcha la usa como medida del cuerpo).
            float eye = StandingEyeHeight();
            visualScale = FitToEye(model, bones, applied, eye);
            if (eye > 0f) LocalStandingEye = eye;
            if (!Bind(bones))
            {
                Debug.LogWarning("[PlayerAvatar] El modelo no trae los huesos y anclajes de la pose.", model);
                model.gameObject.SetActive(false);
                Destroy(model.gameObject);
                model = null;
                return;
            }
            bones.TryGetValue("HairMount", out Transform hairMount);
            appearance = new AvatarAppearance(model, hairMount);
            appearance.Apply();
            AvatarAppearance.Changed += appearance.Apply;
            World.MirrorSubjects.Register(model);   // espejo18: el espejo falso refleja el propio cuerpo
            avatarHandLength = FullBodyIkMath.AvatarHandLength(HandLength(model), arms[0].ForearmLength);

            bodyLayerMask = 1 << layer;
            playerCameras = GetComponentsInChildren<Camera>(true);
            cameraMasks = new int[playerCameras.Length];
            ConfigureCameras();
            previousPosition = transform.position;
            previousForward = transform.forward;
            lowerBody = AvatarPoseMath.PelvisLowering(0f) * visualScale;
            Pose(0f);
        }

        private void OnDestroy()
        {
            if (appearance != null) AvatarAppearance.Changed -= appearance.Apply;
            AvatarAppearance.Changed -= ApplyMirrorHandsLook;
            LocalBodyPose.Current.Valid = false; // sin cuerpo: el remoto vuelve a derivar el andar
        }

        /// <summary>Identificador de rig compartido por la fuente de Blender y el FBX exportado.</summary>
        public static string RigNodeName(string name)
        {
            int suffix = name.IndexOf(" · ", StringComparison.Ordinal);
            return suffix < 0 ? name : name.Substring(0, suffix);
        }

        private static Dictionary<string, Transform> MapRig(Transform root, int layer)
        {
            var bones = new Dictionary<string, Transform>();
            foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
            {
                node.gameObject.layer = layer;
                bones.TryAdd(RigNodeName(node.name), node);
            }
            return bones;
        }

        internal AvatarAppearance CreatePreview(Transform stage, out float headHeight)
        {
            headHeight = 0f;
            if (model == null) return null;
            Transform copy = InstantiateBody(stage);
            copy.localRotation = model.localRotation;
            copy.localScale = model.localScale;
            if (copy.TryGetComponent(out Animator animator)) animator.enabled = false;
            foreach (var skin in copy.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                skin.updateWhenOffscreen = true;
            Dictionary<string, Transform> bones = MapRig(copy, model.gameObject.layer);
            Vector3 floor = bones["Root"].position;
            floor.y = (bones["Sole_L"].position.y + bones["Sole_R"].position.y) * 0.5f;
            copy.position += stage.position - floor;
            headHeight = bones["HeadAnchor"].position.y - stage.position.y;
            Arm.Bind(bones, "L").Pose(stage.rotation, Vector2.zero, 0f, 1f);
            Arm.Bind(bones, "R").Pose(stage.rotation, Vector2.zero, 0f, 1f);
            bones.TryGetValue("HairMount", out Transform mount);
            return new AvatarAppearance(copy, mount);
        }

        /// <summary>
        /// Copia del cuerpo para el avatar de OTRO jugador en red (<c>Net.NetPlayer</c>): mismo modelo y escala, en la capa del padre (los
        /// demás lo ven), parado con los pies donde irían los del jugador remoto. Lo anima <paramref name="pose"/> (<see cref="RemoteAvatarPose"/>: marcha,
        /// brazos hacia las manos sincronizadas y cabeza), que el que llama avanza cada cuadro.
        /// Null si falta el modelo o el rig. No depende de que este componente haya corrido su Start (en VR puede estar apagado).
        /// </summary>
        internal AvatarAppearance CreateRemote(Transform parent, out Transform copyRoot, out RemoteAvatarPose pose) =>
            CreateRemote(parent, 0f, out copyRoot, out pose);

        /// <summary>
        /// altura25: igual, con el cuerpo escalado para que sus ojos queden a <paramref name="standingEye"/> (m sobre los pies: la altura de
        /// ojos de pie de ESE jugador, que llega por red). 0 = la escala del prefab.
        /// </summary>
        internal AvatarAppearance CreateRemote(Transform parent, float standingEye, out Transform copyRoot, out RemoteAvatarPose pose)
        {
            copyRoot = null;
            pose = null;
            if (Body == null || parent == null) return null;
            Transform copy = InstantiateBody(parent);
            copy.name = "AvatarRemoto";
            float applied = ConfiguredScale;
            copy.localScale *= applied;
            if (standingEye > 0f)
            {
                Dictionary<string, Transform> unit = MapRig(copy, parent.gameObject.layer);
                FitToEye(copy, unit, applied, standingEye);
            }
            if (copy.TryGetComponent(out Animator animator)) animator.enabled = false;
            Dictionary<string, Transform> bones = MapRig(copy, parent.gameObject.layer);
            if (!bones.TryGetValue("Root", out Transform root) || !bones.TryGetValue("Head", out Transform headBone) ||
                !bones.TryGetValue("HeadAnchor", out Transform anchor) || !bones.TryGetValue("Sole_L", out Transform leftSole) ||
                !bones.TryGetValue("Sole_R", out Transform rightSole))
            {
                copy.gameObject.SetActive(false);
                Destroy(copy.gameObject);
                return null;
            }
            // Mismo frente y altura que el cuerpo local (ver Bind).
            Vector3 forward = Vector3.ProjectOnPlane(anchor.position - headBone.position, Vector3.up);
            if (forward.sqrMagnitude > 0.0001f)
                copy.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(forward, parent.forward, Vector3.up), Vector3.up) * copy.rotation;
            PlayerMovement body = movement != null ? movement : GetComponent<PlayerMovement>();
            float feetOffset = body != null ? body.FeetOffset : 0.85f;
            Vector3 origin = root.position;
            origin.y = (leftSole.position.y + rightSole.position.y) * 0.5f;
            copy.position += parent.position - Vector3.up * feetOffset - origin;
            copyRoot = copy;
            pose = RemoteAvatarPose.Bind(bones, parent);
            World.MirrorSubjects.Register(copy);    // espejo18: y el de los demás jugadores
            bones.TryGetValue("HairMount", out Transform mount);
            return new AvatarAppearance(copy, mount);
        }

        /// <summary>
        /// altura25: altura de los ojos de pie del jugador local (m sobre los pies). VR: la altura fija del personaje (la cámara la sostiene
        /// ahí, KI-171; el cuerpo se adapta, no la cámara). PC: la de la cámara principal ahora (al aparecer, de pie). 0 si no hay cámara.
        /// </summary>
        private float StandingEyeHeight()
        {
            // altura25b (Tamara: «los jugadores se ven gigantes, en multijugador y en los espejos»): en PC se leía la cámara en el mundo al
            // empezar, cuando el menú principal la tiene orbitando la torre a varios metros: el cuerpo salía gigante, y por red también para
            // los demás. Ahora todos los cuerpos son de la altura del personaje (la de VR, KI-171): a escala humana y, frente a frente, con los
            // ojos a la misma altura. La cámara de PC no se mueve.
            return VrHeadHeight.StandEye;
        }

        /// <summary>
        /// altura25: re-escala <paramref name="root"/> (ya multiplicado por <paramref name="applied"/>, en su pose de reposo) para que, parado,
        /// el anclaje del visor quede a <paramref name="targetEye"/> sobre las suelas (<see cref="FullBodyIkMath.BodyScale"/>). Devuelve el
        /// multiplicador final (el mismo si falta algún hueso o no hay altura).
        /// </summary>
        private static float FitToEye(Transform root, Dictionary<string, Transform> bones, float applied, float targetEye)
        {
            targetEye = FullBodyIkMath.PlausibleEye(targetEye); // altura25b: una altura no creíble deja la escala del prefab
            if (targetEye <= 0f || applied <= 0f || !bones.TryGetValue("HeadAnchor", out Transform anchor) ||
                !bones.TryGetValue("Sole_L", out Transform leftSole) || !bones.TryGetValue("Sole_R", out Transform rightSole))
                return applied;
            float measured = anchor.position.y - (leftSole.position.y + rightSole.position.y) * 0.5f;
            float scale = FullBodyIkMath.BodyScale(targetEye, measured / applied, AvatarPoseMath.PelvisLowering(0f), applied);
            if (!Mathf.Approximately(scale, applied)) root.localScale *= scale / applied;
            return scale;
        }

        private bool Bind(Dictionary<string, Transform> bones)
        {
            if (!bones.TryGetValue("Root", out Transform root) ||
                !bones.TryGetValue("Pelvis", out pelvis) ||
                !bones.TryGetValue("Spine", out spine) ||
                !bones.TryGetValue("Chest", out chest) ||
                !bones.TryGetValue("Head", out head) ||
                !bones.TryGetValue("HeadAnchor", out Transform anchor) ||
                !bones.TryGetValue("Sole_L", out Transform leftSole) ||
                !bones.TryGetValue("Sole_R", out Transform rightSole))
                return false;

            // Se deriva el frente del anclaje para tolerar las dos opciones de conversión del FBX.
            Vector3 forward = Vector3.ProjectOnPlane(anchor.position - head.position, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) return false;
            float turn = Vector3.SignedAngle(forward, frame.forward, Vector3.up);
            model.rotation = Quaternion.AngleAxis(turn, Vector3.up) * model.rotation;
            Vector3 origin = root.position;
            origin.y = (leftSole.position.y + rightSole.position.y) * 0.5f;
            Vector3 feet = frame.position - Vector3.up * movement.FeetOffset;
            model.position += feet - origin;

            legs[0] = Leg.Bind(bones, "L", frame, leftSole);
            legs[1] = Leg.Bind(bones, "R", frame, rightSole);
            arms[0] = Arm.Bind(bones, "L");
            arms[1] = Arm.Bind(bones, "R");
            basePelvis = pelvis.localPosition;
            basePelvisRotation = pelvis.localRotation;
            baseSpine = spine.localRotation;
            baseChest = chest.localRotation;
            headInPlayer = Quaternion.Inverse(frame.rotation) * head.rotation;

            if (model.TryGetComponent(out Animator animator)) animator.enabled = false;
            return legs[0] != null && legs[1] != null && arms[0] != null && arms[1] != null;
        }

        private void OnEnable()
        {
            if (playerCameras == null || model == null) return;
            model.gameObject.SetActive(true);
            ConfigureCameras();
            wasGrounded = false;
        }

        private void ConfigureCameras()
        {
            view = null;
            for (int i = 0; i < playerCameras.Length; i++)
            {
                Camera camera = playerCameras[i];
                cameraMasks[i] = camera.cullingMask;
                camera.cullingMask &= ~bodyLayerMask;
                if (camera.CompareTag("MainCamera") && (view == null || camera.isActiveAndEnabled))
                    view = camera;
            }
        }

        private void OnDisable()
        {
            if (playerCameras == null) return;
            for (int i = 0; i < playerCameras.Length; i++)
            {
                Camera camera = playerCameras[i];
                if (camera != null)
                    camera.cullingMask = (camera.cullingMask & ~bodyLayerMask) | (cameraMasks[i] & bodyLayerMask);
            }
            if (model != null) model.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (model != null) Pose(Time.deltaTime);
        }

        private void Pose(float dt)
        {
            UpdateBodyTurn(dt);
            Vector3 displacement = frame.position - previousPosition;
            bool movedAbruptly = displacement.sqrMagnitude > 1f || Vector3.Dot(previousForward, frame.forward) < 0.5f;
            previousPosition = frame.position;
            previousForward = frame.forward;
            Vector3 planar = dt > 0f ? Vector3.ProjectOnPlane(displacement, Vector3.up) / dt : Vector3.zero;
            velocity = movedAbruptly ? Vector3.zero : Vector3.Lerp(velocity, planar, 1f - Mathf.Exp(-15f * dt));

            bool grounded = movement.IsGrounded && !movement.IsHeld;
            Vector3 intent = grounded && !movedAbruptly ? movement.MoveIntent : Vector3.zero;
            Vector3 localVelocity = grounded ? frame.InverseTransformDirection(velocity) : Vector3.zero;
            float speed = localVelocity.magnitude;
            float upright = grounded ? AvatarPoseMath.UprightWeight(idleTime) : 0f;
            float bend = movement.IsLow ? LowBend : Mathf.Lerp(AvatarPoseMath.PelvisLowering(speed), 0.004f, upright);
            lowerBody = Mathf.MoveTowards(lowerBody, bend * visualScale, 1.4f * dt * visualScale);
            UpdateContacts(dt, intent, grounded, movedAbruptly);
            float gaitWeight = Mathf.InverseLerp(WalkingSpeed, 1f, speed);
            float bodyBlend = movedAbruptly ? 1f : 1f - Mathf.Exp(-18f * dt);
            float supportSide = stepping >= 0 ? Mathf.Sign(legs[1 - stepping].RestSole.x) : 0f;
            weightShift = Mathf.Lerp(weightShift, supportSide * gaitWeight, bodyBlend);

            float lateralWeight = Mathf.InverseLerp(0.35f, 2.4f, Mathf.Abs(localVelocity.x));
            Vector3 right = frame.right;
            float offset = grounded && !movedAbruptly
                ? AvatarPoseMath.LateralSupportOffset(FootLead(legs[0], right), FootLead(legs[1], right), visualScale)
                : 0f;
            lateralSupportOffset = Mathf.Lerp(lateralSupportOffset, offset * lateralWeight, bodyBlend);

            float stepProgress = stepping >= 0 ? legs[stepping].Progress : 0f;
            float midStep = 4f * stepProgress * (1f - stepProgress);
            pelvis.localPosition = basePelvis;
            pelvis.localRotation = basePelvisRotation;
            pelvis.position += right * (weightShift * 0.022f * visualScale + lateralSupportOffset
                    + AvatarBodyMath.IdleSway(Time.time, upright) * visualScale)
                - Vector3.up * (lowerBody + midStep * gaitWeight * 0.015f * visualScale);

            // El apoyo conserva su objetivo; se baja solo la pelvis visual si falta alcance.
            float requiredDrop = 0f;
            if (grounded)
            {
                for (int i = 0; i < legs.Length; i++)
                    if (i != stepping) requiredDrop = Mathf.Max(requiredDrop, legs[i].SupportDrop(frame));
            }
            supportDrop = movedAbruptly || !grounded ? 0f
                : Mathf.Max(Mathf.Min(requiredDrop, 0.12f * visualScale), supportDrop - dt * visualScale);
            pelvis.position -= Vector3.up * supportDrop;

            float leftFootLead = Vector3.Dot(legs[0].Contact.Position - legs[1].Contact.Position, frame.forward)
                - (legs[0].RestSole.z - legs[1].RestSole.z);
            float targetSwing = AvatarPoseMath.ArmSwing(leftFootLead, localVelocity.z, speed, visualScale) * gaitWeight;
            armSwing = Mathf.Lerp(armSwing, targetSwing, bodyBlend);
            Vector3 targetLean = AvatarPoseMath.TorsoLean(localVelocity, frame.InverseTransformDirection(intent));
            torsoLean = Vector3.Lerp(torsoLean, targetLean, bodyBlend);
            float breathAmount = Mathf.Lerp(Mathf.Lerp(1.5f, 0.45f, speed / 2f), 0.85f, upright);
            float breath = Mathf.Sin(Time.time * (2f * Mathf.PI * IdleBreathHz)) * breathAmount;
            Quaternion chestMotion = AvatarPoseMath.ChestMotion(torsoLean, armSwing, breath, localVelocity.z);
            // manos13: los hombros giran un poco más con el paso y la cadera al revés (antes la cadera no giraba: se veía rígido).
            Quaternion armFrame = frame.rotation * AvatarBodyMath.ChestCounter(armSwing) * chestMotion;
            Quaternion pelvisTwist = frame.rotation * AvatarBodyMath.PelvisTwist(armSwing, weightShift) * Quaternion.Inverse(frame.rotation);
            pelvis.rotation = pelvisTwist * pelvis.rotation;
            float pitch = AvatarPoseMath.TorsoPitch(torsoLean, localVelocity.z);
            Quaternion spineMotion = Quaternion.AngleAxis(pitch * 0.6f, frame.right);
            spine.localRotation = baseSpine;
            // La columna deshace el giro de la cadera (la torsión queda en la cintura) y suma su inclinación.
            spine.rotation = spineMotion * Quaternion.Inverse(pelvisTwist) * spine.rotation;
            chest.localRotation = baseChest;
            chest.rotation = armFrame * Quaternion.Inverse(frame.rotation) * Quaternion.Inverse(spineMotion) * chest.rotation;
            // multiplayer22: el torso acompaña a la cabeza con retardo (la columna una parte, el pecho el resto) y los brazos con él.
            Quaternion torsoTurn = FollowHead(dt);
            armFrame = torsoTurn * armFrame;
            float armBalance = Mathf.Clamp(torsoLean.x * 0.88f + localVelocity.x * 0.08f, -1f, 1f);
            float forearmBlend = movedAbruptly ? 1f : 1f - Mathf.Exp(-13f * dt);
            arms[0].Pose(armFrame, new Vector2(armSwing, armBalance), gaitWeight, forearmBlend);
            arms[1].Pose(armFrame, new Vector2(-armSwing, armBalance), gaitWeight, forearmBlend);
            UpdateReach(dt);
            // avatar23: la mano suelta se aparta del torso (estaba pegada) antes de ir, con su peso, hacia la mano real.
            float shoulderHalf = 0.5f * Vector3.Distance(arms[0].Shoulder, arms[1].Shoulder);
            // brazos25: con el largo calibrado a la altura (VR) y el codo según la mano y su palma; el brazo llega siempre a la muñeca.
            arms[0].Reach(reachTarget[0], reachWeight[0], armFrame, chest.position, shoulderHalf, hideHand[0], armScale, palmUp[0]);
            arms[1].Reach(reachTarget[1], reachWeight[1], armFrame, chest.position, shoulderHalf, hideHand[1], armScale, palmUp[1]);
            UpdateMirrorHands();
            foreach (Leg leg in legs) leg.Solve(frame);
            WriteBodyPose();

            if (view != null)
            {
                Quaternion aim = AvatarPoseMath.HeadAim(frame.InverseTransformDirection(view.transform.forward));
                head.rotation = frame.rotation * aim * headInPlayer;
            }
        }

        /// <summary>
        /// multiplayer6: el cuerpo acompaña a la cabeza (VR: giro real de la cabeza; el stick gira la raíz y todo con ella). Pasado el tope gira
        /// enseguida; mirando un rato hacia un lado, se va girando hacia ahí; caminando se alinea rápido. En PC la cabeza no gira respecto de la raíz.
        /// </summary>
        private void UpdateBodyTurn(float dt)
        {
            float head = view != null ? BodyTurnMath.YawOf(transform.InverseTransformDirection(view.transform.forward), turn.BodyYaw) : 0f;
            float gait = Mathf.InverseLerp(WalkingSpeed, 1f, velocity.magnitude);
            frame.localRotation = Quaternion.Euler(0f, BodyTurnMath.Step(ref turn, head, gait, dt), 0f);
        }

        /// <summary>
        /// multiplayer22: gira la columna y el pecho una parte del giro y del cabeceo de la cabeza respecto de la cadera, con retardo y tope
        /// (<see cref="FullBodyIkMath.StepTorso"/>). Devuelve el giro total del torso en Y, para que los brazos lo acompañen.
        /// </summary>
        private Quaternion FollowHead(float dt)
        {
            if (view != null)
            {
                Quaternion headInBody = Quaternion.Inverse(frame.rotation) * view.transform.rotation;
                FullBodyIkMath.StepTorso(ref torso, RemoteGaitMath.Yaw(headInBody, 0f), RemoteGaitMath.Pitch(headInBody), dt);
            }
            float spineShare = FullBodyIkMath.SpineShare, chestShare = 1f - FullBodyIkMath.SpineShare;
            Vector3 right = frame.right;
            spine.rotation = Quaternion.AngleAxis(torso.Twist * spineShare, Vector3.up) * Quaternion.AngleAxis(torso.Bow * spineShare, right) * spine.rotation;
            right = Quaternion.AngleAxis(torso.Twist * spineShare, Vector3.up) * right;
            chest.rotation = Quaternion.AngleAxis(torso.Twist * chestShare, Vector3.up) * Quaternion.AngleAxis(torso.Bow * chestShare, right) * chest.rotation;
            return Quaternion.AngleAxis(torso.Twist, Vector3.up);
        }

        /// <summary>
        /// multiplayer22: a dónde va cada mano del modelo y con cuánto peso. VR: a la muñeca seguida. PC: al punto de agarre si esa mano
        /// sostiene algo (la principal lo de la barra, la secundaria lo agarrado con E); si no, el brazo queda suelto (balanceo de la marcha).
        /// </summary>
        private void UpdateReach(float dt)
        {
            VrArmsRig rig = VrArmsRig.LocalVr;
            bool mainRight = PlayerSettings.MainHandRight;
            // brazos25: en VR el brazo se alarga al largo del de un jugador de esa altura (ojos sobre los pies, calibrado); en PC, el del modelo.
            // Los pies: el apoyo más bajo de las piernas (la raíz del jugador está en el medio de la cápsula, no en el piso).
            if (rig != null && view != null)
            {
                float floor = Mathf.Min(legs[0].Contact.Position.y, legs[1].Contact.Position.y);
                eyeHeight = FullBodyIkMath.TrackEyeHeight(eyeHeight, view.transform.position.y - floor, dt);
                armScale = FullBodyIkMath.ArmScale(eyeHeight, arms[0].ModelReach);
            }
            else armScale = 1f;
            bool mirror = rig != null && rig.FloatingHands && EnsureMirrorHands();
            for (int i = 0; i < 2; i++)
            {
                bool isRight = i == 1;
                bool reaching = false;
                hideHand[i] = false;
                palmUp[i] = Vector3.zero;
                if (rig != null && rig.TryGetHand(isRight, out Vector3 wrist, out Quaternion wristRotation, wristCurls))
                {
                    reachTarget[i] = wrist;
                    reaching = true;
                    hideHand[i] = rig.FloatingHands; // las manitos se dibujan ahí (y en el espejo, su copia en proporción al cuerpo)
                    if (rig.TryGetPalmUp(isRight, out Vector3 palm)) palmUp[i] = palm;
                    if (mirror) mirrorHands.SetTarget(isRight, true, transform.InverseTransformPoint(wrist),
                        Quaternion.Inverse(transform.rotation) * wristRotation, wristCurls);
                }
                else if (mirror) mirrorHands.SetTarget(isRight, false, Vector3.zero, Quaternion.identity, wristCurls);
                else if (interactor != null)
                {
                    bool isMain = isRight == mainRight;
                    Transform hold = HoldPoint(isRight);
                    if (hold != null && (isMain ? interactor.MainItem != null : interactor.SecondaryItem != null))
                    {
                        reachTarget[i] = hold.position;
                        reaching = true;
                    }
                    // espejo30: en PC la mano del cuerpo va siempre a la muñeca de los brazos de primera persona (vacía también: antes colgaba
                    // al costado y el espejo no mostraba la mano levantada).
                    else if (VrArmsRig.LocalPc != null && VrArmsRig.LocalPc.TryGetPcWrist(isRight, out Vector3 pcWrist))
                    {
                        reachTarget[i] = pcWrist;
                        reaching = true;
                    }
                }
                // espejo30: lo agarrado no cuelga del cuerpo: el espejo lo refleja aparte.
                GameObject heldItem = interactor != null ? (isRight == mainRight ? interactor.MainItem : interactor.SecondaryItem) : null;
                World.MirrorSubjects.SetHeld(i, heldItem != null ? heldItem.transform : null);
                reachWeight[i] = FullBodyIkMath.StepReach(reachWeight[i], reaching, dt);
            }
        }

        /// <summary>
        /// brazos25: manitos del espejo del jugador de VR. Las de primera persona son de tamaño real y en el cuerpo (más grande, de dibujito) se
        /// veían chicas: el espejo refleja esta copia (<see cref="VrRemoteHands"/>, la misma de los remotos), en la capa del cuerpo (la cámara
        /// propia no la ve) y en proporción a la mano del cuerpo. Se arma una vez, la primera vez que hay manitos.
        /// </summary>
        private bool EnsureMirrorHands()
        {
            if (mirrorHands != null) return true;
            if (mirrorHandsTried) return false;
            mirrorHandsTried = true;
            mirrorHands = VrRemoteHands.Mount(transform);
            if (mirrorHands == null) return false;
            mirrorHands.name = "ManosEspejo";
            mirrorHands.SetSmoothing(false);
            int layer = model != null ? model.gameObject.layer : LayerMask.NameToLayer(VisualLayer);
            foreach (Transform part in mirrorHands.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = layer;
            ApplyMirrorHandsLook();
            AvatarAppearance.Changed += ApplyMirrorHandsLook;
            return true;
        }

        private void ApplyMirrorHandsLook()
        {
            if (mirrorHands != null)
                mirrorHands.ApplyLook(AvatarAppearance.Current(AvatarOption.Skin), AvatarAppearance.Current(AvatarOption.Tunic));
        }

        /// <summary>brazos25: las manitos del espejo van ya a las muñecas de este cuadro, con el tamaño de la mano del cuerpo (y del brazo alargado).</summary>
        private void UpdateMirrorHands()
        {
            if (mirrorHands == null) return;
            mirrorHands.SetHandScale(FullBodyIkMath.HandScale(avatarHandLength * armScale, mirrorHands.HandLength));
            mirrorHands.ApplyNow();
        }

        /// <summary>
        /// brazos25: largo de la mano del modelo (m del mundo), con la escala del modelo: el ancla HandTip_L/R del cuerpo liviano, que está a ese
        /// largo del hueso de la mano; en el modelo por piezas, el lado mayor de la malla de la mano (HandShell_L/R).
        /// 0 si el modelo no la trae (se usa la proporción de una persona, <see cref="FullBodyIkMath.AvatarHandLength"/>).
        /// </summary>
        internal static float HandLength(Transform modelRoot)
        {
            float best = 0f;
            if (modelRoot == null) return best;
            foreach (Transform node in modelRoot.GetComponentsInChildren<Transform>(true))
            {
                // Con la escala del antebrazo: la del hueso de la mano se achica cuando se esconde.
                if (!node.name.StartsWith("HandTip", StringComparison.Ordinal) || node.parent == null || node.parent.parent == null) continue;
                best = Mathf.Max(best, node.localPosition.magnitude * Mathf.Abs(node.parent.parent.lossyScale.x));
            }
            if (best > 0f) return best;
            foreach (var skin in modelRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skin.sharedMesh == null || !skin.name.StartsWith("HandShell", StringComparison.Ordinal)) continue;
                Vector3 size = Vector3.Scale(skin.sharedMesh.bounds.size, skin.transform.lossyScale);
                best = Mathf.Max(best, Mathf.Max(Mathf.Abs(size.x), Mathf.Max(Mathf.Abs(size.y), Mathf.Abs(size.z))));
            }
            return best;
        }

        /// <summary>Punto de agarre de una mano (PC). Se lee una vez del contexto (reflexión) y se guarda.</summary>
        private Transform HoldPoint(bool isRight)
        {
            if (context == null) return null;
            if (rightHold == null || leftHold == null)
            {
                bool mainRight = PlayerSettings.MainHandRight;
                Transform main = context.MainHand, secondary = context.SecondaryHand;
                rightHold = mainRight ? main : secondary;
                leftHold = mainRight ? secondary : main;
            }
            return isRight ? rightHold : leftHold;
        }

        /// <summary>[Red, manos13] Deja cadera, columna y pecho en <see cref="LocalBodyPose"/> para que el cuerpo remoto se mueva igual.</summary>
        private void WriteBodyPose()
        {
            float yaw = transform.eulerAngles.y; // marco de la raíz (el del contrato), no el del pivote: el giro del cuerpo va adentro
            Vector3 root = transform.position;
            AvatarBodyMath.ToPlayerFrame(root, yaw, pelvis.position, pelvis.rotation, out Vector3 pelvisLocal, out Quaternion pelvisRot);
            AvatarBodyMath.ToPlayerFrame(root, yaw, spine.position, spine.rotation, out _, out Quaternion spineRot);
            AvatarBodyMath.ToPlayerFrame(root, yaw, chest.position, chest.rotation, out _, out Quaternion chestRot);
            LocalBodyPose.Current = new BodyPose
            {
                PelvisLocal = pelvisLocal, PelvisLocalRot = pelvisRot, SpineLocalRot = spineRot, ChestLocalRot = chestRot,
                BodyYaw = turn.BodyYaw, Valid = true,
            };
        }

        private void UpdateContacts(float dt, Vector3 intent, bool grounded, bool reset)
        {
            bool plantBoth = !grounded || reset || !wasGrounded;
            wasGrounded = grounded;
            if (plantBoth)
            {
                stepping = -1;
                idleTime = 0f;
                foreach (Leg leg in legs)
                {
                    Vector3 rest = frame.TransformPoint(leg.RestSole);
                    leg.Plant(grounded ? SampleFloor(rest) : new GroundPoint(rest, Vector3.up));
                }
                return;
            }

            float speed = velocity.magnitude;
            bool walking = speed > WalkingSpeed;
            Vector3 requested = intent.normalized;
            bool hasIntent = requested != Vector3.zero;
            idleTime = walking || hasIntent ? 0f : idleTime + dt;

            if (stepping >= 0)
            {
                Leg swing = legs[stepping];
                bool reversing = hasIntent && Vector3.Dot(stepDirection, requested) < -0.35f;
                bool stopping = !hasIntent && stepSpeed > WalkingSpeed && speed < stepSpeed * 0.65f;
                if (reversing || stopping)
                {
                    Vector3 rest = frame.TransformPoint(swing.RestSole);
                    Vector3 supportPoint = legs[1 - stepping].Contact.Position;
                    Vector3 close = swing.Contact.Position;
                    if (reversing)
                        close = AvatarPoseMath.KeepReversalStance(close, swing.LiftOff, supportPoint,
                            rest, requested, 0.17f * visualScale);
                    float recoveryReach = swing.HorizontalReach(lowerBody + supportDrop);
                    Vector3 landing = AvatarPoseMath.ReplantPoint(close, rest, recoveryReach);
                    Vector3 right = frame.right;
                    if (Mathf.Abs(Vector3.Dot(reversing ? requested : stepDirection, right)) > 0.75f)
                        landing = AvatarPoseMath.SeparateLateralReplant(landing, rest, supportPoint,
                            right * Mathf.Sign(swing.RestSole.x), recoveryReach, 0.10f * visualScale);
                    swing.Begin(SampleFloor(landing), 0.11f, 0f);
                    stepDirection = Vector3.zero;
                    stepSpeed = 0f;
                }
                if (!swing.Advance(dt)) return;
                stepping = -1;
            }

            // Durante el frenado quedan disponibles las huellas hacia el nuevo sentido.
            if (hasIntent && (!walking || Vector3.Dot(velocity, requested) < 0f)) return;
            if (!walking && idleTime < 0.18f) return;

            Vector3 direction = walking ? velocity / speed : Vector3.zero;
            float leftLead = FootLead(legs[0], direction);
            float rightLead = FootLead(legs[1], direction);
            bool needsSeparation = walking && Mathf.Max(leftLead, rightLead) < 0f
                && Mathf.Abs(leftLead - rightLead) < 0.14f * visualScale;
            float strideThreshold = needsSeparation ? 0.085f : Mathf.Lerp(0.085f, 0.23f, speed / 4.2f);
            int candidate = AvatarPoseMath.TrailingFoot(leftLead, rightLead, nextLeg, 0.035f * visualScale);
            Vector3 restSole = frame.TransformPoint(legs[candidate].RestSole);
            if (!NeedsStep(restSole - legs[candidate].Contact.Position, direction, strideThreshold))
            {
                candidate = 1 - candidate;
                restSole = frame.TransformPoint(legs[candidate].RestSole);
                if (!NeedsStep(restSole - legs[candidate].Contact.Position, direction, strideThreshold)) return;
            }

            Leg support = legs[1 - candidate];
            Vector3 supportOffset = support.Contact.Position - frame.TransformPoint(support.RestSole);
            supportOffset.y = 0f;
            float supportLead = Vector3.Dot(supportOffset, direction);
            float supportLateralSqr = supportOffset.sqrMagnitude - supportLead * supportLead;
            float reach = support.HorizontalReach(lowerBody);
            // El destino se calcula desde donde estará el cuerpo al terminar el paso.
            float duration = walking ? AvatarPoseMath.StepDuration(speed, supportLead, supportLateralSqr, reach) : 0.22f;
            Vector3 lead = walking ? AvatarPoseMath.StepLead(velocity, duration, reach) : Vector3.zero;
            float lift = Mathf.Lerp(0.045f, 0.105f, speed / 4.2f) * visualScale;
            legs[candidate].Begin(SampleFloor(restSole + lead), duration, lift);
            stepDirection = hasIntent ? requested : direction;
            stepSpeed = speed;
            stepping = candidate;
            nextLeg = 1 - candidate;
        }

        private float FootLead(Leg leg, Vector3 direction)
        {
            return Vector3.Dot(leg.Contact.Position - frame.TransformPoint(leg.RestSole), direction);
        }

        private bool NeedsStep(Vector3 delta, Vector3 direction, float strideThreshold)
        {
            float trail = Vector3.Dot(delta, direction);
            Vector3 lateral = new Vector3(delta.x, 0f, delta.z) - direction * trail;
            bool settling = direction == Vector3.zero;
            float threshold = (settling && idleTime >= 0.5f ? 0.045f : SettleThreshold) * visualScale;
            if (trail < -threshold) return false;
            return trail > strideThreshold * visualScale
                || lateral.sqrMagnitude > threshold * threshold
                || (!settling && Mathf.Abs(delta.y) > 0.19f);
        }

        private GroundPoint SampleFloor(Vector3 near)
        {
            int count = Physics.RaycastNonAlloc(near + Vector3.up * FloorRayHeight, Vector3.down, floorHits,
                FloorRayHeight + 0.38f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            GroundPoint result = new GroundPoint(near, Vector3.up);
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = floorHits[i];
                if (hit.distance >= nearest || hit.normal.y < 0.53f || hit.collider.transform.IsChildOf(transform))
                    continue;
                nearest = hit.distance;
                result = new GroundPoint(hit.point, hit.normal);
            }
            return result;
        }

        private readonly struct GroundPoint
        {
            internal readonly Vector3 Position;
            internal readonly Vector3 Normal;

            internal GroundPoint(Vector3 position, Vector3 normal)
            {
                Position = position;
                Normal = normal;
            }
        }

        private sealed class Leg
        {
            private readonly Transform thigh;
            private readonly Transform shin;
            private readonly Transform foot;
            private readonly Quaternion restThigh;
            private readonly Quaternion restShin;
            private readonly Quaternion restFootInPlayer;
            private readonly Vector3 soleFromFoot;
            private readonly float thighLength;
            private readonly float shinLength;
            private readonly float restLegHeight;
            private GroundPoint start;
            private GroundPoint end;
            private float progress;
            private float duration;
            private float lift;

            internal Vector3 RestSole { get; }
            internal GroundPoint Contact { get; private set; }
            internal Vector3 LiftOff => start.Position;
            internal float Progress => progress;

            private Leg(Transform thigh, Transform shin, Transform foot, Transform sole, Transform owner)
            {
                this.thigh = thigh;
                this.shin = shin;
                this.foot = foot;
                restThigh = thigh.localRotation;
                restShin = shin.localRotation;
                restFootInPlayer = Quaternion.Inverse(owner.rotation) * foot.rotation;
                soleFromFoot = Quaternion.Inverse(foot.rotation) * (sole.position - foot.position);
                RestSole = owner.InverseTransformPoint(sole.position);
                thighLength = Vector3.Distance(thigh.position, shin.position);
                shinLength = Vector3.Distance(shin.position, foot.position);
                restLegHeight = thigh.position.y - foot.position.y;
            }

            internal static Leg Bind(Dictionary<string, Transform> bones, string side, Transform owner, Transform sole)
            {
                if (!bones.TryGetValue("Thigh_" + side, out Transform thigh) ||
                    !bones.TryGetValue("Shin_" + side, out Transform shin) ||
                    !bones.TryGetValue("Foot_" + side, out Transform foot))
                    return null;
                return new Leg(thigh, shin, foot, sole, owner);
            }

            internal void Plant(GroundPoint point) => Contact = point;

            internal float HorizontalReach(float lowering)
            {
                float vertical = Mathf.Max(0f, restLegHeight - lowering);
                float reach = thighLength + shinLength;
                return Mathf.Sqrt(Mathf.Max(0f, reach * reach - vertical * vertical)) * 0.94f;
            }

            internal void Begin(GroundPoint point, float stepDuration, float stepLift)
            {
                start = Contact;
                end = point;
                progress = 0f;
                duration = stepDuration;
                lift = stepLift;
            }

            internal bool Advance(float dt)
            {
                progress = Mathf.Min(1f, progress + dt / duration);
                Vector3 position = AvatarPoseMath.Swing(start.Position, end.Position, progress, lift);
                Contact = new GroundPoint(position, Vector3.Slerp(start.Normal, end.Normal, progress));
                return progress >= 1f;
            }

            internal void Solve(Transform owner)
            {
                thigh.localRotation = restThigh;
                shin.localRotation = restShin;
                Vector3 target = AnkleTarget(owner, out Quaternion rotation);
                AvatarPoseMath.SolveLeg(thigh.position, target, owner.forward, thighLength, shinLength, out var knee, out var ankle);
                AimBone(thigh, shin, knee);
                AimBone(shin, foot, ankle);
                foot.rotation = rotation;
            }

            internal float SupportDrop(Transform owner)
            {
                Vector3 hipFromAnkle = thigh.position - AnkleTarget(owner, out _);
                return AvatarPoseMath.SupportDrop(hipFromAnkle, thighLength + shinLength - 0.003f);
            }

            private Vector3 AnkleTarget(Transform owner, out Quaternion rotation)
            {
                rotation = Quaternion.FromToRotation(Vector3.up, Contact.Normal) * owner.rotation * restFootInPlayer;
                return Contact.Position - rotation * soleFromFoot;
            }
        }

        private sealed class Arm
        {
            private readonly Transform upper;
            private readonly Transform forearm;
            private readonly Transform hand;
            private readonly Quaternion upperRest;
            private readonly Quaternion forearmRest;
            private readonly Vector3 handScale;
            private readonly Vector3 forearmRestPosition, handRestPosition; // brazos25: el brazo se estira moviendo estos huesos; se vuelven cada cuadro
            private readonly float upperLength, forearmLength;
            private readonly float side;
            private Vector2 forearmMotion;

            private Arm(Transform upper, Transform forearm, Transform hand, float side)
            {
                this.upper = upper;
                this.forearm = forearm;
                this.hand = hand;
                upperRest = upper.localRotation;
                forearmRest = forearm.localRotation;
                handScale = hand.localScale;
                forearmRestPosition = forearm.localPosition;
                handRestPosition = hand.localPosition;
                upperLength = Vector3.Distance(upper.position, forearm.position);
                forearmLength = Vector3.Distance(forearm.position, hand.position);
                this.side = side;
            }

            /// <summary>Hombro (posición del brazo), para medir el ancho de hombros.</summary>
            internal Vector3 Shoulder => upper.position;

            /// <summary>brazos25: largo del brazo del modelo (brazo + antebrazo, m del mundo, ya con la escala del cuerpo).</summary>
            internal float ModelReach => upperLength + forearmLength;

            /// <summary>brazos25: largo del antebrazo del modelo (m del mundo).</summary>
            internal float ForearmLength => forearmLength;

            internal static Arm Bind(Dictionary<string, Transform> bones, string side)
            {
                if (!bones.TryGetValue("UpperArm_" + side, out Transform upper) ||
                    !bones.TryGetValue("Forearm_" + side, out Transform forearm) ||
                    !bones.TryGetValue("Hand_" + side, out Transform hand))
                    return null;
                return new Arm(upper, forearm, hand, side == "L" ? -1f : 1f);
            }

            internal void Pose(Quaternion frame, Vector2 motion, float gaitWeight, float forearmBlend)
            {
                upper.localRotation = upperRest;
                forearm.localRotation = forearmRest;
                forearm.localPosition = forearmRestPosition;
                hand.localPosition = handRestPosition;
                // El hombro responde primero y el antebrazo sigue con su propio amortiguamiento.
                forearmMotion = Vector2.Lerp(forearmMotion, motion, forearmBlend);
                AvatarPoseMath.ArmDirections(side, motion, forearmMotion, gaitWeight,
                    out Vector3 shoulderAim, out Vector3 elbowAim);
                AimBone(upper, forearm, upper.position + frame * shoulderAim);
                AimBone(forearm, hand, forearm.position + frame * elbowAim);
            }

            /// <summary>
            /// multiplayer22: IK de dos huesos hacia <paramref name="target"/>, mezclado con la pose de la marcha según <paramref name="weight"/>
            /// (la muñeca va de donde la dejó el balanceo a la mano).
            /// brazos25: el brazo se alarga a <paramref name="scale"/> (calibrado a la altura) y, si igual no alcanza, se estira: el antebrazo
            /// termina SIEMPRE en la muñeca (antes quedaba corto, hacia abajo y separado de la mano). El codo sale según dónde está la mano y hacia
            /// dónde mira la palma (<paramref name="palm"/>, mundo; cero = sin dato) y el giro de la muñeca se reparte entre antebrazo y mano.
            /// </summary>
            internal void Reach(Vector3 target, float weight, Quaternion frame, Vector3 bodyCenter, float shoulderHalf, bool hide, float scale, Vector3 palm)
            {
                hand.localScale = hide ? handScale * 0.001f : handScale;
                // avatar23: la muñeca suelta (la de la marcha) se aparta del torso; con peso, va hacia la mano real tal cual (KeepClear no la toca).
                Vector3 free = Quaternion.Inverse(frame) * (hand.position - bodyCenter);
                Vector3 cleared = FullBodyIkMath.KeepClear(free, side, shoulderHalf);
                bool pushed = (cleared - free).sqrMagnitude > 1e-6f;
                if (weight <= 0f && !pushed) return;
                float w = FullBodyIkMath.Ease(weight);
                Vector3 shoulder = upper.position;
                Vector3 wrist = Vector3.Lerp(bodyCenter + frame * cleared, target, w);
                float k = Mathf.Lerp(1f, scale, w);
                Quaternion toBody = Quaternion.Inverse(frame);
                Vector3 palmInBody = toBody * palm * w;
                Vector3 pole = FullBodyIkMath.ElbowPole(toBody * (wrist - shoulder), palmInBody, side, (upperLength + forearmLength) * k);
                Vector3 elbow = FullBodyIkMath.SolveArm(shoulder, wrist, frame * pole, upperLength, forearmLength, k, out _);
                AimBone(upper, forearm, elbow);
                forearm.position = elbow;
                AimBone(forearm, hand, wrist);
                hand.position = wrist;
                if (w <= 0f || palm.sqrMagnitude < 1e-6f) return;
                Vector3 axis = wrist - elbow;
                float roll = FullBodyIkMath.ForearmRoll(axis, palm, frame * new Vector3(-side, 0f, 0f)) * w;
                forearm.rotation = Quaternion.AngleAxis(roll * FullBodyIkMath.ForearmTwistShare, axis) * forearm.rotation;
                hand.rotation = Quaternion.AngleAxis(roll * (1f - FullBodyIkMath.ForearmTwistShare), axis) * hand.rotation;
            }
        }

        internal static void AimBone(Transform bone, Transform tip, Vector3 target)
        {
            bone.rotation = Quaternion.FromToRotation(tip.position - bone.position, target - bone.position) * bone.rotation;
        }
    }
}

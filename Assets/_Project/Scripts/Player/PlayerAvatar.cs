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

        [SerializeField, Tooltip("Modelo con rig de cuerpo completo.")]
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
        private Transform pelvis;
        private Transform chest;
        private Transform head;
        private Vector3 basePelvis;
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
        private float idleTime;
        private float stepSpeed;
        private int stepping = -1;
        private int nextLeg;
        private bool wasGrounded;

        private void Start()
        {
            movement = GetComponent<PlayerMovement>();
            int layer = LayerMask.NameToLayer(VisualLayer);
            if (modelAsset == null || layer < 0)
            {
                Debug.LogWarning("[PlayerAvatar] Falta el modelo o la capa LocalAvatar.", this);
                return;
            }

            model = Instantiate(modelAsset, transform, false).transform;
            model.name = VisualName;
            model.localScale *= visualScale;
            var bones = new Dictionary<string, Transform>();
            foreach (Transform node in model.GetComponentsInChildren<Transform>(true))
            {
                node.gameObject.layer = layer;
                bones.TryAdd(RigNodeName(node.name), node);
            }
            if (!Bind(bones))
            {
                Debug.LogWarning("[PlayerAvatar] El modelo no trae los huesos y anclajes de la pose.", model);
                model.gameObject.SetActive(false);
                Destroy(model.gameObject);
                model = null;
                return;
            }

            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Bounds bounds = skin.localBounds;
                bounds.Expand(0.45f);
                skin.localBounds = bounds;
            }

            bodyLayerMask = 1 << layer;
            playerCameras = GetComponentsInChildren<Camera>(true);
            cameraMasks = new int[playerCameras.Length];
            ConfigureCameras();
            previousPosition = transform.position;
            previousForward = transform.forward;
            lowerBody = AvatarPoseMath.PelvisLowering(0f) * visualScale;
            Pose(0f);
        }

        /// <summary>Identificador de rig compartido por la fuente de Blender y el FBX exportado.</summary>
        public static string RigNodeName(string name)
        {
            int suffix = name.IndexOf(" · ", StringComparison.Ordinal);
            return suffix < 0 ? name : name.Substring(0, suffix);
        }

        private bool Bind(Dictionary<string, Transform> bones)
        {
            if (!bones.TryGetValue("Root", out Transform root) ||
                !bones.TryGetValue("Pelvis", out pelvis) ||
                !bones.TryGetValue("Chest", out chest) ||
                !bones.TryGetValue("Head", out head) ||
                !bones.TryGetValue("HeadAnchor", out Transform anchor) ||
                !bones.TryGetValue("Sole_L", out Transform leftSole) ||
                !bones.TryGetValue("Sole_R", out Transform rightSole))
                return false;

            // Se deriva el frente del anclaje para tolerar las dos opciones de conversión del FBX.
            Vector3 forward = Vector3.ProjectOnPlane(anchor.position - head.position, Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) return false;
            float turn = Vector3.SignedAngle(forward, transform.forward, Vector3.up);
            model.rotation = Quaternion.AngleAxis(turn, Vector3.up) * model.rotation;
            Vector3 origin = root.position;
            origin.y = (leftSole.position.y + rightSole.position.y) * 0.5f;
            Vector3 feet = transform.position - Vector3.up * movement.FeetOffset;
            model.position += feet - origin;

            legs[0] = Leg.Bind(bones, "L", transform, leftSole);
            legs[1] = Leg.Bind(bones, "R", transform, rightSole);
            arms[0] = Arm.Bind(bones, "L");
            arms[1] = Arm.Bind(bones, "R");
            basePelvis = pelvis.localPosition;
            baseChest = chest.localRotation;
            headInPlayer = Quaternion.Inverse(transform.rotation) * head.rotation;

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
            Vector3 displacement = transform.position - previousPosition;
            bool movedAbruptly = displacement.sqrMagnitude > 1f || Vector3.Dot(previousForward, transform.forward) < 0.5f;
            previousPosition = transform.position;
            previousForward = transform.forward;
            Vector3 planar = dt > 0f ? Vector3.ProjectOnPlane(displacement, Vector3.up) / dt : Vector3.zero;
            velocity = movedAbruptly ? Vector3.zero : Vector3.Lerp(velocity, planar, 1f - Mathf.Exp(-15f * dt));

            bool grounded = movement.IsGrounded && !movement.IsHeld;
            Vector3 intent = grounded && !movedAbruptly ? movement.MoveIntent : Vector3.zero;
            Vector3 localVelocity = grounded ? transform.InverseTransformDirection(velocity) : Vector3.zero;
            float speed = localVelocity.magnitude;
            float bend = movement.IsLow ? LowBend : AvatarPoseMath.PelvisLowering(speed);
            lowerBody = Mathf.MoveTowards(lowerBody, bend * visualScale, 1.4f * dt * visualScale);
            UpdateContacts(dt, intent, grounded, movedAbruptly);
            float gaitWeight = Mathf.InverseLerp(WalkingSpeed, 1f, speed);
            float bodyBlend = movedAbruptly ? 1f : 1f - Mathf.Exp(-18f * dt);
            float supportSide = stepping >= 0 ? Mathf.Sign(legs[1 - stepping].RestSole.x) : 0f;
            weightShift = Mathf.Lerp(weightShift, supportSide * gaitWeight, bodyBlend);

            float stepProgress = stepping >= 0 ? legs[stepping].Progress : 0f;
            float midStep = 4f * stepProgress * (1f - stepProgress);
            pelvis.localPosition = basePelvis;
            pelvis.position += transform.right * (weightShift * 0.022f * visualScale)
                - Vector3.up * (lowerBody + midStep * gaitWeight * 0.015f * visualScale);

            // El apoyo conserva su objetivo; se baja solo la pelvis visual si falta alcance.
            float requiredDrop = 0f;
            if (grounded)
            {
                for (int i = 0; i < legs.Length; i++)
                    if (i != stepping) requiredDrop = Mathf.Max(requiredDrop, legs[i].SupportDrop(transform));
            }
            supportDrop = movedAbruptly || !grounded ? 0f
                : Mathf.Max(Mathf.Min(requiredDrop, 0.12f * visualScale), supportDrop - dt * visualScale);
            pelvis.position -= Vector3.up * supportDrop;

            float leftFootLead = Vector3.Dot(legs[0].Contact.Position - legs[1].Contact.Position, transform.forward)
                - (legs[0].RestSole.z - legs[1].RestSole.z);
            float targetSwing = AvatarPoseMath.ArmSwing(leftFootLead, localVelocity.z, speed, visualScale) * gaitWeight;
            armSwing = Mathf.Lerp(armSwing, targetSwing, bodyBlend);
            Vector3 targetLean = AvatarPoseMath.TorsoLean(localVelocity, transform.InverseTransformDirection(intent));
            torsoLean = Vector3.Lerp(torsoLean, targetLean, bodyBlend);
            float breath = Mathf.Sin(Time.time * (2f * Mathf.PI * IdleBreathHz)) * Mathf.Lerp(1.5f, 0.45f, speed / 2f);
            Quaternion chestMotion = AvatarPoseMath.ChestMotion(torsoLean, armSwing, breath);
            Quaternion armFrame = transform.rotation * chestMotion;
            chest.localRotation = baseChest;
            chest.rotation = armFrame * Quaternion.Inverse(transform.rotation) * chest.rotation;
            arms[0].Pose(armFrame, armSwing, gaitWeight);
            arms[1].Pose(armFrame, -armSwing, gaitWeight);
            foreach (Leg leg in legs) leg.Solve(transform);

            if (view != null)
            {
                Quaternion aim = AvatarPoseMath.HeadAim(transform.InverseTransformDirection(view.transform.forward));
                head.rotation = transform.rotation * aim * headInPlayer;
            }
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
                    Vector3 rest = transform.TransformPoint(leg.RestSole);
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
                    Vector3 rest = transform.TransformPoint(swing.RestSole);
                    Vector3 close = swing.Contact.Position;
                    if (reversing)
                        close = AvatarPoseMath.KeepReversalStance(close, swing.LiftOff, legs[1 - stepping].Contact.Position,
                            rest, requested, 0.17f * visualScale);
                    Vector3 landing = AvatarPoseMath.ReplantPoint(close, rest,
                        swing.HorizontalReach(lowerBody + supportDrop));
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
            Vector3 restSole = transform.TransformPoint(legs[candidate].RestSole);
            if (!NeedsStep(restSole - legs[candidate].Contact.Position, direction, strideThreshold))
            {
                candidate = 1 - candidate;
                restSole = transform.TransformPoint(legs[candidate].RestSole);
                if (!NeedsStep(restSole - legs[candidate].Contact.Position, direction, strideThreshold)) return;
            }

            Leg support = legs[1 - candidate];
            Vector3 supportOffset = support.Contact.Position - transform.TransformPoint(support.RestSole);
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
            return Vector3.Dot(leg.Contact.Position - transform.TransformPoint(leg.RestSole), direction);
        }

        private bool NeedsStep(Vector3 delta, Vector3 direction, float strideThreshold)
        {
            float trail = Vector3.Dot(delta, direction);
            Vector3 lateral = new Vector3(delta.x, 0f, delta.z) - direction * trail;
            float threshold = SettleThreshold * visualScale;
            if (trail < -threshold) return false;
            return trail > strideThreshold * visualScale
                || lateral.sqrMagnitude > threshold * threshold
                || Mathf.Abs(delta.y) > 0.19f;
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
            private readonly float side;

            private Arm(Transform upper, Transform forearm, Transform hand, float side)
            {
                this.upper = upper;
                this.forearm = forearm;
                this.hand = hand;
                upperRest = upper.localRotation;
                forearmRest = forearm.localRotation;
                this.side = side;
            }

            internal static Arm Bind(Dictionary<string, Transform> bones, string side)
            {
                if (!bones.TryGetValue("UpperArm_" + side, out Transform upper) ||
                    !bones.TryGetValue("Forearm_" + side, out Transform forearm) ||
                    !bones.TryGetValue("Hand_" + side, out Transform hand))
                    return null;
                return new Arm(upper, forearm, hand, side == "L" ? -1f : 1f);
            }

            internal void Pose(Quaternion frame, float swing, float gaitWeight)
            {
                upper.localRotation = upperRest;
                forearm.localRotation = forearmRest;
                Vector3 shoulderAim = frame * new Vector3(side * 0.15f, -1f, swing - 0.11f);
                AimBone(upper, forearm, upper.position + shoulderAim);
                float elbowFlex = Mathf.Lerp(0.18f, 0.32f, gaitWeight) + Mathf.Abs(swing) * 0.15f;
                Vector3 elbowAim = frame * new Vector3(side * 0.035f, -1f, swing + elbowFlex);
                AimBone(forearm, hand, forearm.position + elbowAim);
            }
        }

        private static void AimBone(Transform bone, Transform tip, Vector3 target)
        {
            bone.rotation = Quaternion.FromToRotation(tip.position - bone.position, target - bone.position) * bone.rotation;
        }
    }
}

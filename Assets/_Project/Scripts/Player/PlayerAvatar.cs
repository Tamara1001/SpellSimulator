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

        private const float StandBend = 0.046f;
        private const float LowBend = 0.23f;
        private const float IdleBreathHz = 0.27f;
        private const float StepThreshold = 0.17f;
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
        private float lowerBody;
        private float gaitPhase;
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
            lowerBody = StandBend;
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
            float speed = velocity.magnitude;

            pelvis.localPosition = basePelvis;
            lowerBody = Mathf.MoveTowards(lowerBody, movement.IsLow ? LowBend : StandBend, dt);
            pelvis.position -= Vector3.up * lowerBody;

            float breath = Mathf.Sin(Time.time * (2f * Mathf.PI * IdleBreathHz)) * Mathf.Lerp(1.5f, 0.45f, speed / 2f);
            chest.localRotation = baseChest;
            chest.rotation = Quaternion.AngleAxis(breath, transform.right) * chest.rotation;
            if (view != null)
            {
                Quaternion aim = AvatarPoseMath.HeadAim(transform.InverseTransformDirection(view.transform.forward));
                head.rotation = transform.rotation * aim * headInPlayer;
            }

            gaitPhase = Mathf.Repeat(gaitPhase + speed * dt * 4f, 2f * Mathf.PI);
            float armSwing = Mathf.Sin(gaitPhase) * Mathf.Min(speed * 0.08f, 0.32f);
            arms[0].Pose(transform, armSwing);
            arms[1].Pose(transform, -armSwing);
            PlaceFeet(dt, speed, movement.IsGrounded && !movement.IsHeld, movedAbruptly);
        }

        private void PlaceFeet(float dt, float speed, bool grounded, bool reset)
        {
            if (!grounded || reset || !wasGrounded)
            {
                stepping = -1;
                foreach (Leg leg in legs)
                {
                    Vector3 rest = transform.TransformPoint(leg.RestSole);
                    leg.Plant(grounded ? SampleFloor(rest) : new GroundPoint(rest, Vector3.up));
                }
            }
            else if (stepping >= 0)
            {
                if (legs[stepping].Advance(dt)) stepping = -1;
            }
            else
            {
                Vector3 rest = transform.TransformPoint(legs[nextLeg].RestSole);
                int candidate = nextLeg;
                if (!NeedsStep(rest, legs[candidate]))
                {
                    candidate = 1 - candidate;
                    rest = transform.TransformPoint(legs[candidate].RestSole);
                }

                if (NeedsStep(rest, legs[candidate]))
                {
                    Vector3 lead = Vector3.ClampMagnitude(velocity * 0.085f, 0.35f);
                    GroundPoint target = SampleFloor(rest + lead);
                    float duration = Mathf.Lerp(0.23f, 0.095f, speed / 6f);
                    legs[candidate].Begin(target, duration);
                    stepping = candidate;
                    nextLeg = 1 - candidate;
                }
            }

            foreach (Leg leg in legs) leg.Solve(transform);
            wasGrounded = grounded;
        }

        private static bool NeedsStep(Vector3 rest, Leg leg)
        {
            Vector3 delta = rest - leg.Contact.Position;
            return delta.x * delta.x + delta.z * delta.z > StepThreshold * StepThreshold || Mathf.Abs(delta.y) > 0.19f;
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
            private GroundPoint start;
            private GroundPoint end;
            private float progress;
            private float duration;

            internal Vector3 RestSole { get; }
            internal GroundPoint Contact { get; private set; }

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

            internal void Begin(GroundPoint point, float stepDuration)
            {
                start = Contact;
                end = point;
                progress = 0f;
                duration = stepDuration;
            }

            internal bool Advance(float dt)
            {
                progress = Mathf.Min(1f, progress + dt / duration);
                Vector3 position = AvatarPoseMath.Swing(start.Position, end.Position, progress, 0.105f);
                Contact = new GroundPoint(position, Vector3.Slerp(start.Normal, end.Normal, progress));
                return progress >= 1f;
            }

            internal void Solve(Transform owner)
            {
                thigh.localRotation = restThigh;
                shin.localRotation = restShin;
                Quaternion rotation = Quaternion.FromToRotation(Vector3.up, Contact.Normal) * owner.rotation * restFootInPlayer;
                Vector3 target = Contact.Position - rotation * soleFromFoot;
                AvatarPoseMath.SolveLeg(thigh.position, target, owner.forward, thighLength, shinLength, out var knee, out var ankle);
                AimBone(thigh, shin, knee);
                AimBone(shin, foot, ankle);
                foot.rotation = rotation;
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

            internal void Pose(Transform owner, float swing)
            {
                upper.localRotation = upperRest;
                forearm.localRotation = forearmRest;
                Vector3 outwards = owner.right * side;
                Vector3 shoulderAim = -Vector3.up + outwards * 0.15f + owner.forward * (swing - 0.11f);
                AimBone(upper, forearm, upper.position + shoulderAim);
                Vector3 elbowAim = -Vector3.up + outwards * 0.035f + owner.forward * (swing + 0.18f);
                AimBone(forearm, hand, forearm.position + elbowAim);
            }
        }

        private static void AimBone(Transform bone, Transform tip, Vector3 target)
        {
            bone.rotation = Quaternion.FromToRotation(tip.position - bone.position, target - bone.position) * bone.rotation;
        }
    }
}

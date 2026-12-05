using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>Modelo local de brazos VR. Sigue la cabeza y los mandos sin participar en la física del agarre.</summary>
    public sealed class VrArmsRig : MonoBehaviour
    {
        internal const string ModelResource = "VR/FPS_Arms_VR";
        internal const string GripClip = "VR_Grip_Reference";
        private const float ShoulderDrop = 0.22f;
        private const float ShoulderBack = 0.09f;
        private static readonly Vector3 ControllerToWrist = new Vector3(0f, 0.07f, -0.036f);

        private PlayerInteractor interactor;
        private Transform head;
        private Arm left;
        private Arm right;
        private Quaternion modelToBody;

        internal static void Mount(PlayerInteractor interactor, Transform leftController, Transform rightController)
        {
            Transform parent = leftController != null ? leftController.parent : null;
            if (parent == null || rightController == null) return;
            Camera camera = parent.GetComponentInChildren<Camera>();
            if (camera == null) return;

            GameObject asset = Resources.Load<GameObject>(ModelResource);
            AnimationClip clip = null;
            foreach (var candidate in Resources.LoadAll<AnimationClip>(ModelResource))
                if (candidate.name == GripClip) clip = candidate;
            if (asset == null || clip == null)
            {
                Debug.LogWarning("[VrArmsRig] Falta el modelo o el clip de agarre. Se muestran los mandos.", interactor);
                return;
            }

            GameObject model = Instantiate(asset, parent);
            model.name = "BrazosVR";
            VrArmsRig rig = model.AddComponent<VrArmsRig>();
            if (!rig.Bind(interactor, camera.transform, leftController, rightController, clip))
            {
                Debug.LogWarning("[VrArmsRig] El esqueleto de manos está incompleto. Se muestran los mandos.", interactor);
                model.SetActive(false);
                Destroy(model);
                return;
            }

            leftController.GetComponent<VrHandVisual>()?.ReplaceController();
            rightController.GetComponent<VrHandVisual>()?.ReplaceController();
        }

        private bool Bind(PlayerInteractor owner, Transform camera, Transform leftController, Transform rightController,
            AnimationClip clip)
        {
            var bones = new Dictionary<string, Transform>();
            foreach (Transform bone in GetComponentsInChildren<Transform>(true)) bones[bone.name] = bone;
            var skin = GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin == null) return false;

            var leftArm = new Arm(leftController);
            var rightArm = new Arm(rightController);
            clip.SampleAnimation(gameObject, 0f);
            if (!leftArm.Bind(bones, "L") || !rightArm.Bind(bones, "R")) return false;
            clip.SampleAnimation(gameObject, clip.length);
            leftArm.CaptureClosed();
            rightArm.CaptureClosed();
            clip.SampleAnimation(gameObject, 0f);
            if (TryGetComponent(out Animator animator)) animator.enabled = false;

            Vector3 across = transform.InverseTransformDirection(rightArm.Shoulder - leftArm.Shoulder);
            modelToBody = Quaternion.Inverse(Quaternion.LookRotation(Vector3.Cross(across, Vector3.up), Vector3.up));
            skin.localBounds = new Bounds(skin.localBounds.center, Vector3.one * 3f);
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            interactor = owner;
            head = camera;
            left = leftArm;
            right = rightArm;
            FollowTracking();
            return true;
        }

        private void OnEnable() => Application.onBeforeRender += FollowTracking;
        private void OnDisable() => Application.onBeforeRender -= FollowTracking;

        private void LateUpdate()
        {
            if (left == null || !PlatformDetector.IsVR) return;
            FollowTracking();
            UpdateGrip(left, false);
            UpdateGrip(right, true);
        }

        [BeforeRenderOrder(100)]
        private void FollowTracking()
        {
            if (left == null || right == null || head == null) return;
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude > 0.0001f) forward.Normalize();
            else forward = transform.rotation * Quaternion.Inverse(modelToBody) * Vector3.forward;
            Quaternion body = Quaternion.LookRotation(forward, Vector3.up);
            transform.SetPositionAndRotation(head.position - Vector3.up * ShoulderDrop - forward * ShoulderBack,
                body * modelToBody);

            Vector3 bodyRight = body * Vector3.right;
            left.Follow(-bodyRight, forward);
            right.Follow(bodyRight, forward);
        }

        private void UpdateGrip(Arm arm, bool isRight)
        {
            interactor.GetVrGripVisual(isRight, out GameObject item, out bool remote, out bool grip);
            arm.Grip.Update(item, remote, grip, Time.unscaledTime, Time.unscaledDeltaTime);
        }

        private sealed class Arm
        {
            internal readonly VrGripPose Grip = new VrGripPose();
            private readonly Transform controller;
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

            internal Arm(Transform controller) => this.controller = controller;
            internal Vector3 Shoulder => upper.position;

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
                Vector3 index = bones["f_index.01." + side].position;
                Vector3 pinky = bones["f_pinky.01." + side].position;
                handForward = ((index + pinky) * 0.5f - wrist.position).normalized;
                palmNormal = Vector3.Cross(index - pinky, handForward).normalized;
                return true;
            }

            internal void CaptureClosed()
            {
                Grip.Capture(true);
                if (Vector3.Dot(indexTip.position - openTip, palmNormal) < 0f) palmNormal = -palmNormal;
                wristOffset = Quaternion.Inverse(Quaternion.LookRotation(handForward, palmNormal)) * wrist.rotation;
            }

            internal void Follow(Vector3 outward, Vector3 forward)
            {
                if (controller == null) return;
                Vector3 target = controller.TransformPoint(ControllerToWrist);
                Vector3 shoulder = upper.position;
                Vector3 bend = outward * 0.6f - Vector3.up - forward * 0.2f;
                Vector3 elbow = VrArmMath.Elbow(shoulder, target, bend, forward, upperLength, forearmLength, out Vector3 normal);
                upper.rotation = Quaternion.LookRotation(elbow - shoulder, normal) * upperOffset;
                forearm.SetPositionAndRotation(elbow, Quaternion.LookRotation(target - elbow, normal) * forearmOffset);
                Quaternion palm = Quaternion.LookRotation(-controller.up, controller.forward);
                wrist.SetPositionAndRotation(target, palm * wristOffset);
            }
        }
    }
}

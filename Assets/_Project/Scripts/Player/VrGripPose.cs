using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>Interpola las falanges de una mano y calcula el límite de cada dedo contra el objeto agarrado.</summary>
    internal sealed class VrGripPose
    {
        private const int Segments = 3;
        private const int SearchSteps = 8;
        private const int RefinementSteps = 3;
        private const int SamplesPerSegment = 5;
        private const float RefreshSeconds = 0.10f;
        private const float PoseSpeed = 12f;
        private const float RemoteGrip = 0.72f;
        private static readonly string[] Digits = { "thumb", "index", "middle", "ring", "pinky" };

        private readonly Transform[,] joints = new Transform[Digits.Length, Segments + 1];
        private readonly Quaternion[,] open = new Quaternion[Digits.Length, Segments];
        private readonly Quaternion[,] closed = new Quaternion[Digits.Length, Segments];
        private readonly float[] current = new float[Digits.Length];
        private readonly float[] limit = new float[Digits.Length];
        private readonly List<Collider> colliders = new List<Collider>(16);
        private readonly List<VrGripShape> targets = new List<VrGripShape>(16);

        private GameObject item;
        private float nextRefresh;

        internal bool Bind(Dictionary<string, Transform> bones, string side)
        {
            for (int digit = 0; digit < Digits.Length; digit++)
            {
                string name = Digits[digit];
                string prefix = digit == 0 ? name : "f_" + name;
                for (int segment = 0; segment < Segments; segment++)
                    if (!bones.TryGetValue($"{prefix}.0{segment + 1}.{side}", out joints[digit, segment])) return false;
                if (!bones.TryGetValue($"tip_{name}.{side}", out joints[digit, Segments])) return false;
            }
            return true;
        }

        internal void Capture(bool isClosed)
        {
            Quaternion[,] pose = isClosed ? closed : open;
            for (int digit = 0; digit < Digits.Length; digit++)
                for (int segment = 0; segment < Segments; segment++)
                    pose[digit, segment] = joints[digit, segment].localRotation;
        }

        internal void Update(GameObject held, bool remote, bool grip, float now, float dt, float restGrip = 0f)
        {
            GameObject contactItem = remote ? null : held;
            if (contactItem != item)
            {
                item = contactItem;
                colliders.Clear();
                if (item != null) item.GetComponentsInChildren(false, colliders);
                nextRefresh = now;
            }

            if (item != null && now >= nextRefresh)
            {
                nextRefresh = now + RefreshSeconds;
                targets.Clear();
                foreach (Collider collider in colliders)
                    if (VrGripShape.TryRead(collider, out VrGripShape shape)) targets.Add(shape);
                for (int digit = 0; digit < Digits.Length; digit++)
                    limit[digit] = FindLimit(digit);
            }

            float emptyGrip = remote ? RemoteGrip : (grip ? 1f : restGrip);
            for (int digit = 0; digit < Digits.Length; digit++)
            {
                float desired = item != null ? limit[digit] : emptyGrip;
                current[digit] = Mathf.MoveTowards(current[digit], desired, PoseSpeed * dt);
                if (item != null) current[digit] = Mathf.Min(current[digit], desired);
                Pose(digit, current[digit]);
            }
        }

        private float FindLimit(int digit)
        {
            if (targets.Count == 0) return RemoteGrip;
            if (Touches(digit, 0f)) return 0f;
            for (int step = 1; step <= SearchSteps; step++)
            {
                float high = (float)step / SearchSteps;
                if (!Touches(digit, high)) continue;
                float low = (float)(step - 1) / SearchSteps;
                for (int refine = 0; refine < RefinementSteps; refine++)
                {
                    float middle = (low + high) * 0.5f;
                    if (Touches(digit, middle)) high = middle;
                    else low = middle;
                }
                return low;
            }
            return 1f;
        }

        private bool Touches(int digit, float amount)
        {
            Pose(digit, amount);
            for (int segment = 0; segment < Segments; segment++)
            {
                Vector3 start = joints[digit, segment].position;
                Vector3 end = joints[digit, segment + 1].position;
                Vector3 span = end - start;
                float length = span.magnitude;
                float radius = (0.009f - segment * 0.001f) * (digit == 4 ? 0.8f : 1f);
                if (length < 0.0001f) continue;
                // Muestreamos la cápsula con esferas solapadas y damos margen a la punta en el eje del dedo.
                float inset = Mathf.Min(0.5f, radius / length);
                Vector3 first = start + span * inset;
                Vector3 step = span * ((1f - 2f * inset) / (SamplesPerSegment - 1));
                foreach (VrGripShape target in targets)
                {
                    for (int sample = 0; sample < SamplesPerSegment; sample++)
                        if (target.Intersects(first + step * sample, radius)) return true;
                }
            }
            return false;
        }

        private void Pose(int digit, float amount)
        {
            for (int segment = 0; segment < Segments; segment++)
                joints[digit, segment].localRotation = Quaternion.Slerp(open[digit, segment], closed[digit, segment], amount);
        }
    }
}

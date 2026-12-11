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
        /// <summary>Doblez (grados entre la primera y la última falange) de cada dedo abierto y cerrado, para medir el cierre.</summary>
        private readonly float[] openBend = new float[Digits.Length];
        private readonly float[] closedBend = new float[Digits.Length];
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

        /// <summary>Hueso de un dedo: digit 0 = pulgar .. 4 = meñique; segment 0..2 falanges, 3 = yema.</summary>
        internal Transform Joint(int digit, int segment) => joints[digit, segment];

        internal const int DigitCount = 5;
        internal const int SegmentCount = Segments;

        /// <summary>
        /// [Manos rastreadas] Apunta cada falange del modelo a la direccion de la real (<paramref name="target"/>: juntas en mundo,
        /// mismo orden que <see cref="Joint"/>). Parte siempre de la pose abierta para no acumular giro.
        /// </summary>
        internal void Retarget(int digit, Vector3 j0, Vector3 j1, Vector3 j2, Vector3 j3)
        {
            for (int segment = 0; segment < Segments; segment++) joints[digit, segment].localRotation = open[digit, segment];
            Aim(digit, 0, j1 - j0);
            Aim(digit, 1, j2 - j1);
            Aim(digit, 2, j3 - j2);
            current[digit] = 0f;
        }

        private void Aim(int digit, int segment, Vector3 want)
        {
            Transform bone = joints[digit, segment];
            Vector3 have = joints[digit, segment + 1].position - bone.position;
            if (want.sqrMagnitude < 1e-8f || have.sqrMagnitude < 1e-8f) return;
            bone.rotation = Quaternion.FromToRotation(have, want) * bone.rotation;
        }

        internal void Capture(bool isClosed)
        {
            Quaternion[,] pose = isClosed ? closed : open;
            for (int digit = 0; digit < Digits.Length; digit++)
            {
                for (int segment = 0; segment < Segments; segment++)
                    pose[digit, segment] = joints[digit, segment].localRotation;
                (isClosed ? closedBend : openBend)[digit] = Bend(digit);
            }
        }

        private float Bend(int digit) =>
            Vector3.Angle(joints[digit, 1].position - joints[digit, 0].position, joints[digit, 3].position - joints[digit, 2].position);

        /// <summary>
        /// Cierre del dedo como se ve ahora (0 = abierto, 1 = como la pose cerrada), medido por la geometría: sirve igual con mandos
        /// y con manos rastreadas. Es lo que se manda por red.
        /// </summary>
        internal float MeasuredCurl(int digit)
        {
            float range = closedBend[digit] - openBend[digit];
            return Mathf.Abs(range) < 1f ? 0f : Mathf.Clamp01((Bend(digit) - openBend[digit]) / range);
        }

        /// <summary>[Avatar remoto] Pone el dedo con el cierre dado (0..1) entre la pose abierta y la cerrada.</summary>
        internal void SetCurl(int digit, float amount)
        {
            current[digit] = amount;
            Pose(digit, amount);
        }

        /// <summary>
        /// manos-pc: lleva el dedo hacia un cierre fijo (0..1) a la velocidad de siempre, sin buscar contacto. Lo usan la pose de
        /// agarre de una herramienta (ToolGripPose) y el idle de la mano libre en PC.
        /// </summary>
        internal void Drive(int digit, float amount, float dt)
        {
            current[digit] = dt <= 0f ? amount : Mathf.MoveTowards(current[digit], amount, PoseSpeed * dt);
            Pose(digit, current[digit]);
        }

        internal void Update(GameObject held, bool remote, bool grip, float now, float dt, float restGrip = 0f) =>
            Update(held, remote, grip ? 1f : 0f, now, dt, restGrip);

        /// <summary>
        /// <paramref name="grip"/>: cierre (0..1) de la mano vacía (puno19: el gatillo la cierra de forma analógica). Con algo en la mano
        /// manda el contacto de cada dedo con el objeto.
        /// </summary>
        internal void Update(GameObject held, bool remote, float grip, float now, float dt, float restGrip = 0f) =>
            Update(held, remote, grip, grip, now, dt, restGrip);

        /// <summary>
        /// controles21: con la mano vacía cada gatillo cierra sus dedos: <paramref name="grip"/> pulgar, mayor, anular y meñique;
        /// <paramref name="index"/> el índice.
        /// </summary>
        internal void Update(GameObject held, bool remote, float grip, float index, float now, float dt, float restGrip = 0f)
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

            float emptyGrip = remote ? RemoteGrip : Mathf.Max(grip, restGrip);
            float emptyIndex = remote ? RemoteGrip : Mathf.Max(index, restGrip);
            for (int digit = 0; digit < Digits.Length; digit++)
            {
                float desired = item != null ? limit[digit] : digit == 1 ? emptyIndex : emptyGrip;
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

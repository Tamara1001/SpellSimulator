using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>Geometría de la marcha y la mirada del cuerpo visual.</summary>
    internal static class AvatarPoseMath
    {
        internal static Quaternion HeadAim(Vector3 localForward)
        {
            float horizontal = new Vector2(localForward.x, localForward.z).magnitude;
            float yaw = horizontal < 0.0001f ? 0f : Mathf.Atan2(localForward.x, localForward.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Atan2(localForward.y, horizontal) * Mathf.Rad2Deg;
            return Quaternion.Euler(Mathf.Clamp(pitch, -45f, 45f), Mathf.Clamp(yaw, -65f, 65f), 0f);
        }

        internal static void SolveLeg(Vector3 hip, Vector3 target, Vector3 forward, float thigh, float shin,
            out Vector3 knee, out Vector3 ankle)
        {
            Vector3 delta = target - hip;
            Vector3 axis = delta.sqrMagnitude < 0.000001f ? Vector3.down : delta.normalized;
            float reach = Mathf.Clamp(delta.magnitude, Mathf.Abs(thigh - shin) + 0.001f, thigh + shin - 0.001f);
            ankle = hip + axis * reach;
            knee = VrArmMath.Elbow(hip, ankle, forward, Vector3.down, thigh, shin, out _);
        }

        internal static Vector3 Swing(Vector3 from, Vector3 to, float progress, float lift)
        {
            float t = Mathf.Clamp01(progress);
            float rise = 4f * t * (1f - t);
            return Vector3.LerpUnclamped(from, to, t * t * (3f - 2f * t)) + Vector3.up * (rise * rise * lift);
        }

        internal static float StepDuration(float speed, float supportLead, float supportLateralSqr, float horizontalReach)
        {
            float preferred = Mathf.Lerp(0.36f, 0.19f, speed / 6.5f);
            float forwardReach = Mathf.Sqrt(Mathf.Max(0f, horizontalReach * horizontalReach - supportLateralSqr));
            float travel = Mathf.Min(horizontalReach * 1.85f, supportLead + forwardReach);
            return Mathf.Clamp(travel / Mathf.Max(speed, 0.01f), 0.085f, preferred);
        }

        internal static Vector3 StepLead(Vector3 velocity, float duration, float horizontalReach)
        {
            Vector3 travel = velocity * duration;
            return travel + Vector3.ClampMagnitude(travel * 0.62f, horizontalReach * 0.93f);
        }

        internal static int TrailingFoot(float leftLead, float rightLead, int nextLeg, float tieDistance)
        {
            if (Mathf.Abs(leftLead - rightLead) <= tieDistance) return nextLeg;
            return leftLead < rightLead ? 0 : 1;
        }

        internal static Vector3 ReplantPoint(Vector3 current, Vector3 rest, float reach)
        {
            Vector3 offset = current - rest;
            offset.y = 0f;
            // Si el pie ya está en un sitio accesible, vuelve al suelo en ese mismo punto.
            return rest + Vector3.ClampMagnitude(offset, reach);
        }

        internal static Vector3 SeparateLateralReplant(Vector3 landing, Vector3 rest, Vector3 support,
            Vector3 outward, float reach, float separation)
        {
            Vector3 offset = landing - rest;
            float lateral = Vector3.Dot(offset, outward);
            float otherAxesSqr = Mathf.Max(0f, offset.sqrMagnitude - lateral * lateral);
            float lateralReach = Mathf.Sqrt(Mathf.Max(0f, reach * reach - otherAxesSqr));
            float outsideOfSupport = Vector3.Dot(support - rest, outward) + separation;
            float available = Mathf.Max(0f, lateralReach - lateral);
            float correction = Mathf.Clamp(outsideOfSupport - lateral, 0f, Mathf.Min(available, separation * 2f));
            return landing + outward * correction;
        }

        internal static float LateralSupportOffset(float left, float right, float scale)
        {
            if (left * right <= 0f) return 0f;
            float nearest = Mathf.Min(Mathf.Abs(left), Mathf.Abs(right));
            float excess = Mathf.Max(0f, nearest - 0.14f * scale);
            return Mathf.Sign(left) * Mathf.Min(0.08f * scale, excess * 0.55f);
        }

        internal static Vector3 KeepReversalStance(Vector3 current, Vector3 liftOff, Vector3 support,
            Vector3 rest, Vector3 direction, float separation)
        {
            if (Vector3.Dot(support - rest, direction) >= separation * 0.5f) return current;
            float currentGap = Vector3.Dot(current - support, direction);
            float originalGap = Vector3.Dot(liftOff - support, direction);
            float usableGap = Mathf.Min(separation, originalGap);
            return current + direction * Mathf.Clamp(usableGap - currentGap, 0f, separation);
        }

        internal static float PelvisLowering(float speed)
        {
            return Mathf.SmoothStep(0.012f, 0.17f, Mathf.InverseLerp(0.45f, 6.2f, speed));
        }

        internal static float SupportDrop(Vector3 hipFromAnkle, float reach)
        {
            float heightSqr = reach * reach - hipFromAnkle.x * hipFromAnkle.x - hipFromAnkle.z * hipFromAnkle.z;
            return Mathf.Max(0f, hipFromAnkle.y - Mathf.Sqrt(Mathf.Max(0f, heightSqr)));
        }

        internal static float ArmSwing(float leftFootLead, float travelForward, float travelSpeed, float scale)
        {
            float forwardWeight = Mathf.Abs(travelForward) / Mathf.Max(travelSpeed, 0.01f);
            return -0.82f * Mathf.Clamp(leftFootLead / (0.42f * scale), -1f, 1f) * forwardWeight;
        }

        internal static void ArmDirections(float side, Vector2 shoulder, Vector2 forearm, float gaitWeight,
            out Vector3 upperDirection, out Vector3 forearmDirection)
        {
            float shoulderOpen = Mathf.Abs(shoulder.y) * 0.48f + side * shoulder.y * 0.30f;
            float forearmOpen = Mathf.Abs(forearm.y) * 0.48f + side * forearm.y * 0.30f;
            upperDirection = new Vector3(side * (0.18f + shoulderOpen * 0.48f), -1f, shoulder.x - 0.065f);
            float flex = Mathf.Lerp(0.46f, 0.57f, gaitWeight) + Mathf.Abs(forearm.x) * 0.12f;
            forearmDirection = new Vector3(side * (0.08f + forearmOpen * 0.54f),
                -1f + forearmOpen * 0.21f, forearm.x * 0.86f + flex);
        }

        internal static Vector3 TorsoLean(Vector3 localVelocity, Vector3 localIntent)
        {
            Vector3 travel = Vector3.ClampMagnitude(localVelocity / 4f, 1f);
            Vector3 effort = localIntent.sqrMagnitude > 0.0001f
                ? Vector3.ClampMagnitude(localIntent * Mathf.Max(0.8f, localVelocity.magnitude / 2.8f) - localVelocity / 2.8f, 1f)
                : Vector3.zero;
            return Vector3.ClampMagnitude(travel * 0.65f + effort * 1.5f, 1f);
        }

        internal static float UprightWeight(float idleTime) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.78f, idleTime));

        internal static float TorsoPitch(Vector3 lean, float forwardSpeed) =>
            lean.z * Mathf.Lerp(23f, 37f, Mathf.InverseLerp(4.2f, 7.4f, Mathf.Abs(forwardSpeed)));

        internal static Quaternion ChestMotion(Vector3 lean, float leftArmSwing, float breath, float forwardSpeed = 0f)
        {
            return Quaternion.Euler(breath + TorsoPitch(lean, forwardSpeed), leftArmSwing * 8f, -7f * lean.x);
        }
    }
}

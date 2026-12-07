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
            float preferred = Mathf.Lerp(0.28f, 0.13f, speed / 5.5f);
            float forwardReach = Mathf.Sqrt(Mathf.Max(0f, horizontalReach * horizontalReach - supportLateralSqr));
            float travel = Mathf.Min(horizontalReach * 1.5f, supportLead + forwardReach);
            return Mathf.Clamp(travel / Mathf.Max(speed, 0.01f), 0.065f, preferred);
        }

        internal static Vector3 StepLead(Vector3 velocity, float duration, float horizontalReach)
        {
            Vector3 travel = velocity * duration;
            return travel + Vector3.ClampMagnitude(travel * 0.5f, horizontalReach * 0.85f);
        }

        internal static float SupportDrop(Vector3 hipFromAnkle, float reach)
        {
            float heightSqr = reach * reach - hipFromAnkle.x * hipFromAnkle.x - hipFromAnkle.z * hipFromAnkle.z;
            return Mathf.Max(0f, hipFromAnkle.y - Mathf.Sqrt(Mathf.Max(0f, heightSqr)));
        }

        internal static float ArmSwing(float leftFootLead, float travelForward, float travelSpeed, float scale)
        {
            float forwardWeight = Mathf.Abs(travelForward) / Mathf.Max(travelSpeed, 0.01f);
            return -0.44f * Mathf.Clamp(leftFootLead / (0.43f * scale), -1f, 1f) * forwardWeight;
        }

        internal static Quaternion ChestMotion(Vector3 localVelocity, float leftArmSwing, float breath)
        {
            Vector3 direction = Vector3.ClampMagnitude(localVelocity / 4f, 1f);
            return Quaternion.Euler(breath + 7f * direction.z, leftArmSwing * 13f, -9f * direction.x);
        }
    }
}

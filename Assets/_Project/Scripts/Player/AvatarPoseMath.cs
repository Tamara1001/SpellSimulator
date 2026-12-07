using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>Geometría de pies y mirada para el cuerpo visual.</summary>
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
            return Vector3.LerpUnclamped(from, to, t * t * (3f - 2f * t)) + Vector3.up * (4f * t * (1f - t) * lift);
        }
    }
}

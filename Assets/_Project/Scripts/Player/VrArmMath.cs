using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>Coloca el codo de un brazo visual entre el hombro estimado y la muñeca rastreada.</summary>
    public static class VrArmMath
    {
        /// <summary>Resuelve el triángulo del brazo. En extensión completa conserva el alcance del mando.</summary>
        public static Vector3 Elbow(Vector3 shoulder, Vector3 wrist, Vector3 bendDirection,
            Vector3 fallbackDirection, float upperLength, float forearmLength, out Vector3 normal)
        {
            Vector3 delta = wrist - shoulder;
            float distance = delta.magnitude;
            Vector3 forward = distance > 0.0001f ? delta / distance : fallbackDirection;
            Vector3 bend = Vector3.ProjectOnPlane(bendDirection, forward);
            if (bend.sqrMagnitude < 0.0001f) bend = Vector3.ProjectOnPlane(Vector3.up, forward);
            if (bend.sqrMagnitude < 0.0001f) bend = Vector3.ProjectOnPlane(Vector3.right, forward);
            bend.Normalize();
            normal = Vector3.Cross(bend, forward);

            float totalLength = upperLength + forearmLength;
            if (distance >= totalLength) return shoulder + delta * (upperLength / totalLength);

            float reach = Mathf.Max(distance, Mathf.Abs(upperLength - forearmLength) + 0.0001f);
            float along = (upperLength * upperLength - forearmLength * forearmLength + reach * reach) / (2f * reach);
            float height = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
            return shoulder + forward * along + bend * height;
        }
    }
}

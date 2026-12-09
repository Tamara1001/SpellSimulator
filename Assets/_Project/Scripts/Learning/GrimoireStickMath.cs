using UnityEngine;

namespace SpellSimulator.Learning
{
    /// <summary>Si el grimorio abierto está a la vista (ui25-vr C2). Puro, con test EditMode.</summary>
    public static class GrimoireStickMath
    {
        /// <summary>True si <paramref name="target"/> está a menos de <paramref name="maxDistance"/> m y dentro de <paramref name="coneDegrees"/>° de la mirada.</summary>
        public static bool InView(Vector3 eye, Vector3 forward, Vector3 target, float coneDegrees, float maxDistance)
        {
            Vector3 to = target - eye;
            float d = to.magnitude;
            if (d < 0.0001f) return true;
            if (d > maxDistance || forward.sqrMagnitude < 0.0001f) return false;
            return Vector3.Angle(forward, to) <= coneDegrees;
        }
    }
}

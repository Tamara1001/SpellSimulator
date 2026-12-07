using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Poses de mano abierta y cerrada del modelo de brazos (<see cref="VrArmsRig.GripClip"/>), horneadas en el Editor
    /// (<c>VrGripBaker</c>) en <see cref="VrGripBakeData"/>. Fuera del Editor Unity no deja muestrear clips no-Legacy sin Animator
    /// (KI-172): asi Editor y Quest usan exactamente la misma pose.
    /// </summary>
    public static class VrGripBake
    {
        public const int Stride = 7;

        internal static bool Available => VrGripBakeData.Bones.Length > 0
                                          && VrGripBakeData.Open.Length == VrGripBakeData.Bones.Length * Stride
                                          && VrGripBakeData.Closed.Length == VrGripBakeData.Bones.Length * Stride;

        /// <summary>Lleva los huesos a la pose abierta (false) o cerrada (true). Devuelve false si falta algun hueso horneado.</summary>
        internal static bool Apply(Dictionary<string, Transform> bones, bool closed)
        {
            if (!Available) return false;
            float[] pose = closed ? VrGripBakeData.Closed : VrGripBakeData.Open;
            bool complete = true;
            for (int i = 0; i < VrGripBakeData.Bones.Length; i++)
            {
                if (!bones.TryGetValue(VrGripBakeData.Bones[i], out Transform bone)) { complete = false; continue; }
                int k = i * Stride;
                bone.localPosition = new Vector3(pose[k], pose[k + 1], pose[k + 2]);
                bone.localRotation = new Quaternion(pose[k + 3], pose[k + 4], pose[k + 5], pose[k + 6]);
            }
            return complete;
        }
    }
}

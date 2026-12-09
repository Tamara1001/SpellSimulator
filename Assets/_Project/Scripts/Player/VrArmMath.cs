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

        /// <summary>
        /// brazos25: rotación de la palma (adelante = nudillos, arriba = hacia donde mira la palma) dentro del hueso de la muñeca, medida en la
        /// pose abierta: nudillos del índice y del meñique, y la yema del índice abierta y cerrada (al cerrar va hacia la palma). La palma de un
        /// cuadro es <c>wrist.rotation * Inverse(offset)</c>. Igual que el wristOffset de VrArmsRig, para las manitos remotas.
        /// </summary>
        public static Quaternion PalmOffset(Quaternion wristRotation, Vector3 wrist, Vector3 indexKnuckle, Vector3 pinkyKnuckle,
            Vector3 openTip, Vector3 closedTip)
        {
            Vector3 forward = (indexKnuckle + pinkyKnuckle) * 0.5f - wrist;
            Vector3 palm = Vector3.Cross(indexKnuckle - pinkyKnuckle, forward);
            if (forward.sqrMagnitude < 1e-10f || palm.sqrMagnitude < 1e-10f) return wristRotation;
            if (Vector3.Dot(closedTip - openTip, palm) < 0f) palm = -palm;
            return Quaternion.Inverse(Quaternion.LookRotation(forward, palm)) * wristRotation;
        }

        /// <summary>
        /// Orientación de la mano (adelante = de la muñeca a los nudillos, arriba = hacia donde mira la palma) que sostiene un mando
        /// con la rotación <paramref name="controller"/> (pose «grip» de OpenXR, la que da el TrackedPoseDriver de los mandos).
        /// En esa pose: +Z = eje del mango (del meñique al pulgar), -Y = hacia donde apunta el rayo (por eso el rayo usa 90° de
        /// cabeceo, <c>vrRayPitchOffset</c>, ya probado en el Quest) y +X = a la derecha en LAS DOS manos. La palma mira hacia el
        /// cuerpo: +X en la izquierda y -X en la derecha. Los nudillos van de la muñeca al centro del puño:
        /// <paramref name="controllerToWrist"/> (local) invertido. Antes la palma iba a +Z en las dos manos (prueba de Tamara en c8d8a002: manos giradas 90°,
        /// cada una hacia un lado).
        /// </summary>
        public static Quaternion ControllerPalm(Quaternion controller, bool isRight, Vector3 controllerToWrist)
        {
            Vector3 knuckles = controller * -controllerToWrist;
            if (knuckles.sqrMagnitude < 1e-8f) knuckles = controller * Vector3.down;
            Vector3 palm = controller * (isRight ? Vector3.left : Vector3.right);
            return Quaternion.LookRotation(knuckles, palm);
        }
    }
}

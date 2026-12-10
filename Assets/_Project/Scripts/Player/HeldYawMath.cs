using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// brushbuddy26 (Tamara: «el Brushbuddy al agarrarlo no se puede rotar»): lo sostenido que solo gira sobre la vertical (un cuerpo con la
    /// rotación X y Z congeladas, como el Brushbuddy, que cuelga de la cabeza) no puede seguir la rotación completa del movedor
    /// (<see cref="ObjectMover"/>): se lo gira por su rumbo. Lógica pura. El rumbo sigue a la mira (cámara o rayo de la mano), arranca mirando
    /// a quien lo sostiene, y lo cambian los mismos controles que rotan lo demás: en PC clic derecho + mouse (de costado) y Shift + rueda;
    /// en VR la muñeca (girarla a la derecha lo gira a la derecha, visto desde arriba).
    /// </summary>
    public static class HeldYawMath
    {
        /// <summary>Rumbo inicial respecto de la mira (grados): de frente a quien lo sostiene.</summary>
        public const float FaceHolderOffset = 180f;

        /// <summary>Por debajo de esta parte horizontal (de 1) la mira apunta casi derecho arriba o abajo y no tiene rumbo.</summary>
        public const float MinFlat = 0.2f;

        /// <summary>True si el cuerpo solo puede girar sobre la vertical (X y Z congeladas, Y libre).</summary>
        public static bool IsYawOnly(RigidbodyConstraints c) =>
            (c & RigidbodyConstraints.FreezeRotationX) != 0 && (c & RigidbodyConstraints.FreezeRotationZ) != 0 && (c & RigidbodyConstraints.FreezeRotationY) == 0;

        /// <summary>Rumbo (grados, 0 = +Z, 90 = +X) de <paramref name="direction"/>; false si apunta casi vertical.</summary>
        public static bool Heading(Vector3 direction, out float yaw)
        {
            yaw = 0f;
            float m = direction.magnitude;
            if (m < 1e-6f) return false;
            Vector2 flat = new Vector2(direction.x, direction.z) / m;
            if (flat.magnitude < MinFlat) return false;
            yaw = Mathf.Atan2(flat.x, flat.y) * Mathf.Rad2Deg;
            return true;
        }

        /// <summary>
        /// Giro de la muñeca (grados) de una mano con rotación <paramref name="hand"/>: cuánto está girado su arriba alrededor de hacia
        /// dónde apunta, respecto del arriba del mundo. Positivo = girada a la izquierda. False si la mano apunta casi vertical.
        /// </summary>
        public static bool WristRoll(Quaternion hand, out float roll)
        {
            roll = 0f;
            Vector3 forward = hand * Vector3.forward;
            if (new Vector2(forward.x, forward.z).magnitude < MinFlat) return false;
            Vector3 reference = Vector3.ProjectOnPlane(Vector3.up, forward);
            roll = Vector3.SignedAngle(reference, hand * Vector3.up, forward);
            return true;
        }

        /// <summary>Cuánto cambia el rumbo (grados) al girar la muñeca <paramref name="rollDelta"/>: a la derecha, a la derecha.</summary>
        public static float RollToYaw(float rollDelta) => -rollDelta;

        /// <summary>Velocidad angular (rad/s, sobre la vertical) para ir de <paramref name="currentYaw"/> a <paramref name="targetYaw"/> por el camino corto.</summary>
        public static float AngularSpeed(float currentYaw, float targetYaw, float gain, float max) =>
            Mathf.Clamp(Mathf.DeltaAngle(currentYaw, targetYaw) * Mathf.Deg2Rad * gain, -max, max);
    }
}

using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// manos13, movilidad del jugador (plan aprobado por Tamara el 2026-12-08): suelo con margen, empuje sobre la pendiente, frenada al
    /// girar y margen del salto. Pura y sin allocations; la usa <see cref="PlayerMovement"/>.
    /// </summary>
    public static class MovementMath
    {
        /// <summary>Pendiente máxima (grados) que cuenta como suelo para la esfera de apoyo.</summary>
        public const float MaxSlopeDeg = 50f;
        /// <summary>Segundos que se puede saltar después de salir de un borde («coyote») y que se recuerda el botón antes de tocar el suelo.</summary>
        public const float CoyoteSeconds = 0.12f, JumpBufferSeconds = 0.12f;
        /// <summary>Control en el aire (fracción de la fuerza en el suelo). Antes 0,2.</summary>
        public const float AirControl = 0.35f;
        /// <summary>Fuerza de la frenada al girar respecto de la frenada sin input.</summary>
        public const float TurnBrakeScale = 0.6f;
        /// <summary>Empuje extra hacia abajo (m/s²) al caminar cuesta abajo, para no dar saltitos.</summary>
        public const float DownhillSnap = 8f;

        /// <summary>VR (manos21): debajo de esto el stick no mueve; arriba, la velocidad arranca en <see cref="VrMinFraction"/> del máximo.</summary>
        public const float VrStickDead = 0.1f, VrMinFraction = 0.12f;

        /// <summary>
        /// VR: fracción de la velocidad máxima según cuánto se empuja el stick (o se arrastra el pellizco), con curva suave: poco = paso
        /// lento para acomodarse frente a un lienzo, a fondo = velocidad plena. Antes el stick solo cambiaba la fuerza y siempre se
        /// llegaba a la velocidad máxima (Tamara: «solo se mueve muy rápido y lejos»).
        /// </summary>
        public static float VrSpeedFraction(float stick)
        {
            if (stick <= VrStickDead) return 0f;
            float t = Mathf.Clamp01((stick - VrStickDead) / (1f - VrStickDead));
            return VrMinFraction + (1f - VrMinFraction) * t * t;
        }

        /// <summary>True si la normal es suelo caminable (no una pared ni una pendiente demasiado parada).</summary>
        public static bool IsWalkable(Vector3 normal) => normal.y >= Mathf.Cos(MaxSlopeDeg * Mathf.Deg2Rad);

        /// <summary>
        /// La dirección de caminar (horizontal) llevada al plano del suelo, con el mismo largo: cuesta arriba no empuja contra el piso
        /// y cuesta abajo no lo despega. Con una normal no caminable (o casi plana) queda igual.
        /// </summary>
        public static Vector3 AlongGround(Vector3 moveDir, Vector3 groundNormal)
        {
            float length = moveDir.magnitude;
            if (length < 1e-5f || !IsWalkable(groundNormal) || groundNormal.y > 0.9995f) return moveDir;
            Vector3 along = Vector3.ProjectOnPlane(moveDir, groundNormal);
            return along.sqrMagnitude < 1e-8f ? moveDir : along.normalized * length;
        }

        /// <summary>
        /// Aceleración que frena la parte de la velocidad (plana) que no va hacia donde se empuja: el costado al girar y todo lo que
        /// va para atrás. Así al cambiar de dirección no se patina.
        /// </summary>
        public static Vector3 TurnBrake(Vector3 flatVelocity, Vector3 moveDir, float strength)
        {
            if (moveDir.sqrMagnitude < 1e-6f) return Vector3.zero;
            Vector3 dir = moveDir.normalized;
            float along = Vector3.Dot(flatVelocity, dir);
            Vector3 unwanted = flatVelocity - dir * Mathf.Max(0f, along);
            return -unwanted * strength;
        }

        /// <summary>Salto con margen: hubo suelo hace poco (coyote) y el botón se apretó hace poco (memoria).</summary>
        public static bool CanJump(float now, float lastGroundedAt, float jumpPressedAt) =>
            now - lastGroundedAt <= CoyoteSeconds && now - jumpPressedAt <= JumpBufferSeconds;
    }
}

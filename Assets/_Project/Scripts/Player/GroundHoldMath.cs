using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// escalera17: quedarse quieto en la rampa de la torre (la escalera que se ve es visual; lo que se pisa es una rampa de ~20°).
    /// Sin input, la frenada era solo horizontal: lo que bajaba por la rampa no se frenaba del todo, y si el suelo se perdía un
    /// instante (borde, empujón) la gravedad volvía a tirar derecho hacia abajo. En VR el cuerpo no tiene fricción (combine Minimum
    /// = 0, para no pegarse a las paredes), así que cualquiera de las dos lo hacía bajar solo. Lógica pura, sin allocations.
    /// </summary>
    public static class GroundHoldMath
    {
        /// <summary>Segundos después de perder el suelo en que se sigue sosteniendo contra la última pendiente (sin input).</summary>
        public const float HoldSeconds = 0.15f;
        /// <summary>Segundos después de saltar en que no se sostiene (que el salto despegue).</summary>
        public const float AfterJumpSeconds = 0.3f;
        /// <summary>Debajo de esta rapidez sobre la pendiente (m/s), sin input, se queda quieto del todo.</summary>
        public const float StopSpeed = 0.35f;

        /// <summary>Sin input, con suelo hace poco (o ahora), sin acabar de saltar y sobre una pendiente caminable.</summary>
        public static bool ShouldHold(bool hasInput, float now, float lastGroundedAt, float jumpedAt, Vector3 groundNormal) =>
            !hasInput && now - lastGroundedAt <= HoldSeconds && now - jumpedAt > AfterJumpSeconds && MovementMath.IsWalkable(groundNormal);

        /// <summary>La parte de la velocidad que corre a lo largo del suelo (no la que va contra él).</summary>
        public static Vector3 Slide(Vector3 velocity, Vector3 groundNormal) => Vector3.ProjectOnPlane(velocity, groundNormal);

        /// <summary>Frenada sin input sobre el plano del suelo (incluye lo que baja por la rampa, no solo lo horizontal).</summary>
        public static Vector3 IdleBrake(Vector3 velocity, Vector3 groundNormal, float strength) => -Slide(velocity, groundNormal) * strength;

        /// <summary>Si lo que se desliza es lento, lo saca entero: se queda quieto en la pendiente (sin arrastrarse de a poco).</summary>
        public static Vector3 StopIfSlow(Vector3 velocity, Vector3 groundNormal)
        {
            Vector3 slide = Slide(velocity, groundNormal);
            return slide.sqrMagnitude < StopSpeed * StopSpeed ? velocity - slide : velocity;
        }
    }
}

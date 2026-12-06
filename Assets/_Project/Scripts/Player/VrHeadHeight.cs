using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Altura de la cabeza fija del personaje (decision de Tamara, 2026-12-02): los ojos quedan a una altura de personaje
    /// sin importar si el jugador esta sentado o parado. El movimiento vertical real del visor casi no cuenta (unos centimetros
    /// como mucho, para que no se sienta "pegado"); la rotacion y el desplazamiento horizontal siguen normales.
    /// Agacharse es un estado del personaje (boton), no del cuerpo real. Logica pura: la usa <see cref="PlayerMovement"/>.
    /// </summary>
    public static class VrHeadHeight
    {
        /// <summary>Altura de ojos sobre los pies (m): de pie (1,75 m, decision de Tamara 2026-12-02), agachado y tumbado (la capsula agachada mide 1,1 m).</summary>
        public const float StandEye = 1.75f, CrouchEye = 1.05f, ProneEye = 0.45f;
        /// <summary>Fraccion del movimiento vertical real que se deja pasar y tope de ese desvio (m).</summary>
        public const float Attenuation = 0.25f, MaxBob = 0.05f;
        /// <summary>Rapidez (m/s) con que la referencia sigue a la cabeza real: sentarse o pararse se absorbe sin salto.</summary>
        public const float BaselineFollow = 0.2f;

        /// <summary>Altura de ojos para la postura t (0 de pie, 1 agachado, 2 tumbado), interpolada por tramos.</summary>
        public static float EyeTarget(float stanceT)
        {
            if (stanceT <= 0f) return StandEye;
            if (stanceT <= 1f) return Mathf.Lerp(StandEye, CrouchEye, stanceT);
            return Mathf.Lerp(CrouchEye, ProneEye, Mathf.Clamp01(stanceT - 1f));
        }

        /// <summary>Desvio visible (m) para la diferencia entre la cabeza real y la referencia: atenuado y acotado.</summary>
        public static float Bob(float delta) => Mathf.Clamp(delta * Attenuation, -MaxBob, MaxBob);

        /// <summary>La referencia se acerca a la cabeza real a velocidad fija. Sin referencia (NaN) arranca en la cabeza.</summary>
        public static float FollowBaseline(float baseline, float headY, float dt)
        {
            if (float.IsNaN(baseline)) return headY;
            return Mathf.MoveTowards(baseline, headY, BaselineFollow * dt);
        }

        /// <summary>
        /// Altura local del pivote del visor (sobre los pies) para que los ojos queden en eyeTarget + Bob:
        /// ojos = pivote + headLocalY.
        /// </summary>
        public static float RigOffset(float headLocalY, float baseline, float eyeTarget)
            => eyeTarget + Bob(headLocalY - baseline) - headLocalY;
    }
}

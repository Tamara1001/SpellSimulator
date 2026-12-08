using UnityEngine;

namespace SpellSimulator.World.Ambient
{
    /// <summary>
    /// Cuentas puras de los papeles de ambiente que el viento del hechizo corre sin fisica (ambiente 6, Tamara 2026-12-07):
    /// cuanto empuja una exposicion de viento, el suavizado que los lleva y los trae, y cuando un papel agarrable del
    /// Archivo deja de flotar y se lo lleva la fisica. Testeadas en EditMode (AmbientFloatMathTests).
    /// </summary>
    public static class AmbientFloatMath
    {
        /// <summary>Corrimiento maximo (m) con exposicion plena; el suavizado nunca pasa de <see cref="MaxOffset"/>.</summary>
        public const float MaxPush = 2.5f, MaxOffset = 3f;
        /// <summary>Fraccion del empuje que ademas lo sube (el viento levanta las hojas).</summary>
        public const float Lift = 0.25f;
        /// <summary>Rapidez (1/s) con que el papel sigue al viento cuando lo empuja (rapido) y con que vuelve a su lugar (despacio: 95 % en ~5 s).</summary>
        public const float PushRate = 6f, ReturnRate = 0.6f;
        /// <summary>Corrimiento (m) que hace la brisa en una rafaga plena (antes 0,12).</summary>
        public const float BreezeMeters = 0.25f;
        /// <summary>Giro extra (grados/s) con exposicion plena.</summary>
        public const float SpinBoost = 220f;
        /// <summary>Exposicion a partir de la cual un papel agarrable del Archivo deja de flotar (el viento se lo lleva).</summary>
        public const float UnpinExposure = 0.12f;
        /// <summary>Velocidad (m/s) con la que sale despedido al soltarse, a lo largo del viento (despues sigue la fisica).</summary>
        public const float UnpinKick = 1.6f;

        /// <summary>
        /// Direccion del empuje en <paramref name="point"/>: el eje del hechizo (chorro o normal del sello) mas un poco hacia
        /// afuera desde el sello (rafagas y vortices abren en abanico). Normalizada; si queda nula, el eje.
        /// </summary>
        public static Vector3 PushDirection(Vector3 point, Vector3 origin, Vector3 axis)
        {
            Vector3 radial = point - origin;
            radial = radial.sqrMagnitude > 1e-6f ? radial.normalized : Vector3.zero;
            Vector3 d = axis.normalized + radial * 0.5f;
            return d.sqrMagnitude > 1e-6f ? d.normalized : axis.normalized;
        }

        /// <summary>Corrimiento objetivo (m) para una exposicion 0-1 en la direccion dada: hasta <see cref="MaxPush"/>, y algo hacia arriba.</summary>
        public static Vector3 Target(float exposure, Vector3 direction)
        {
            float e = Mathf.Clamp01(exposure);
            return direction * (MaxPush * e) + Vector3.up * (MaxPush * Lift * e);
        }

        /// <summary>
        /// Un paso del suavizado (primer orden, sin velocidad: nunca se pasa de largo) hacia <paramref name="target"/>: rapido si el
        /// objetivo lo aleja mas de su lugar (lo empujan), lento si no (vuelve). Exacto con cualquier dt y nunca pasa de
        /// <see cref="MaxOffset"/>.
        /// </summary>
        public static Vector3 Step(Vector3 offset, Vector3 target, float dt)
        {
            float rate = target.sqrMagnitude > offset.sqrMagnitude + 1e-6f ? PushRate : ReturnRate;
            Vector3 next = Vector3.Lerp(offset, target, 1f - Mathf.Exp(-rate * Mathf.Max(dt, 0f)));
            return Vector3.ClampMagnitude(next, MaxOffset);
        }

        /// <summary>True si un papel agarrable que esta flotando debe soltarse con esta exposicion al viento del hechizo.</summary>
        public static bool ShouldUnpin(float exposure) => exposure >= UnpinExposure;
    }
}

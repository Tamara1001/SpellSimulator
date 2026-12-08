using UnityEngine;
using SpellSimulator.Compiler;

namespace SpellSimulator.Output
{
    /// <summary>
    /// Como se ven y empujan las formas del plan (R-29 huella, R-33 rocio, R-34 aguja, R-35 remolino; docs/animation-spec.md de la referencia).
    /// La referencia las dibuja en 2D; estos numeros son la traduccion a 3D de esta version. Logica pura, testeable.
    /// </summary>
    public static class PlanFormLook
    {
        /// <summary>R-34: la aguja es mas fina que el chorro con el mismo lente.</summary>
        public const float LanceRadiusScale = 0.4f;
        /// <summary>R-34: y mas rapida.</summary>
        public const float LanceSpeedGain = 1.8f;
        /// <summary>R-34: apertura maxima del cono de particulas de la aguja, en grados.</summary>
        public const float LanceMaxConeDeg = 4f;

        /// <summary>R-35: el remolino entra desde un borde a unos dos radios de anillo («nearly two ring radii out»).</summary>
        public const float WhirlpoolRimRings = 2f;
        /// <summary>R-35: giro minimo del remolino, aunque los pulls no tengan inclinacion.</summary>
        // cast/field/squeeze.ts SQUEEZE: parte del ancho que un apriete completo quita sobre su linea (thin) y suma a traves (wide).
        /// <summary>
        /// R-27 invertido (crumble con reform, cast/score/tracks/verbs.ts: height 1.05 y size 0.34 en radios de anillo): altura y
        /// radio del terron que se sostiene, de donde vuelven los granos, que parte del camino recorren y cuanto emiten.
        /// </summary>
        public const float ReformLumpHeight = 1.05f;
        public const float ReformLumpRadius = 0.34f;
        public const float ReformGatherRadius = 1.2f;
        public const float ReformArrival = 0.85f;
        public const float ReformGrainRate = 0.5f;
        public const float ReformLumpRate = 24f;
        public const float ReformLumpLifetime = 1.2f;

        /// <summary>
        /// R-36 nubarron (cast/score/tracks/verbs.ts VERB_TUNING.thunderhead): un cuarto mas ancho que la nube sola, llueve 1,8
        /// veces y se alimenta con 0,6 de lo suyo (la columna la llena desde abajo). La copa esta a 1,1 del largo de la columna
        /// (COLUMN_CROWN, cast/score/tracks/jet.ts).
        /// </summary>
        public const float ThunderheadSpread = 1.25f;
        public const float ThunderheadRain = 1.8f;
        public const float ThunderheadFeed = 0.6f;
        public const float ColumnCrownReach = 1.1f;
        /// <summary>Gotas por segundo de la lluvia de una nube sola por unidad de tinta (propio: la nube sola todavia no llueve aca).</summary>
        public const float CloudRainRate = 70f;

        /// <summary>Largo del chorro que dibuja SpellManifestation (escala del sello y alcance del hechizo).</summary>
        public static float ColumnLength(float scale, float range) => scale * (4f + 10f * range);

        /// <summary>Donde se para el nubarron: en la copa de la columna, sobre su eje.</summary>
        public static Vector3 ColumnCrown(Vector3 origin, Vector3 axis, float scale, float range) =>
            origin + axis.normalized * (ColumnLength(scale, range) * ColumnCrownReach);

        public const float SqueezeThin = 0.68f;
        public const float SqueezeWide = 1.25f;
        /// <summary>Bajo esto el chorro se deja redondo (no vale la pena girar la forma).</summary>
        public const float SqueezeVisible = 0.05f;

        public static float SqueezedAlong(float squeeze) => 1f - SqueezeThin * Mathf.Clamp01(squeeze);
        public static float SqueezedAcross(float squeeze) => 1f + SqueezeWide * Mathf.Clamp01(squeeze);

        // cast/score/tracks/spray.ts SPRAY_TUNING
        public const float SprayHalfInk = 0.5f;
        public const float SpraySpeedFloor = 0.6f;
        public const float SprayUpThrow = 0.45f;
        public const float SprayFlatLo = 0.42f, SprayFlatHi = 0.86f;
        public const float SprayUpLo = 0.8f, SprayUpHi = 0.985f;
        public const float SprayRootZ = 0.14f;
        /// <summary>Los arcos siempre caen (R-33): piso del modificador de gravedad de la pista, aunque el elemento flote.</summary>
        public const float SprayMinGravity = 0.35f;

        /// <summary>gain.ts saturate: la mitad de fuerte con SprayHalfInk de tinta (mas o menos un signo).</summary>
        public static float SprayStrength(float ink) => ink <= 0f ? 0f : ink / (ink + SprayHalfInk);

        /// <summary>Parte de la velocidad base con la que sale un arco: piso para el rocio mas debil, y mas fuerte si tira alto.</summary>
        public static float SpraySpeedShare(SpraySpec spray) =>
            (SpraySpeedFloor + (1f - SpraySpeedFloor) * SprayStrength(spray.Ink)) * (1f + SprayUpThrow * spray.Loft);

        /// <summary>Elevacion media de los arcos sobre el papel, en grados.</summary>
        public static float SprayElevationDeg(float loft)
        {
            float lo = Mathf.Lerp(SprayFlatLo, SprayUpLo, loft), hi = Mathf.Lerp(SprayFlatHi, SprayUpHi, loft);
            return Mathf.Asin(0.5f * (lo + hi)) * Mathf.Rad2Deg;
        }

        /// <summary>Media abertura entre el arco mas bajo y el mas alto, en grados.</summary>
        public static float SprayElevationSpreadDeg(float loft)
        {
            float lo = Mathf.Lerp(SprayFlatLo, SprayUpLo, loft), hi = Mathf.Lerp(SprayFlatHi, SprayUpHi, loft);
            return 0.5f * (Mathf.Asin(hi) - Mathf.Asin(lo)) * Mathf.Rad2Deg;
        }

        public const float WhirlpoolMinSwirl = 0.8f;

        /// <summary>
        /// Giro del remolino: el del pull si ya giraba, con un minimo. Sin inclinacion que diga para donde, gira antihorario
        /// (la referencia: «with no slant to say which way that is, the spout turns one way»).
        /// </summary>
        public static float WhirlpoolSwirl(float swirl)
        {
            float sign = swirl < 0f ? -1f : 1f;
            return sign * Mathf.Max(Mathf.Abs(swirl), WhirlpoolMinSwirl);
        }
    }
}

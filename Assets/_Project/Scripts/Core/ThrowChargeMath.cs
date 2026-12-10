using UnityEngine;

namespace SpellSimulator.Core
{
    /// <summary>
    /// tiro26 (Tamara, 2026-12-09: «al apretar la Q debería estar la opción de cargar el lanzamiento»): tiro cargado de PC, con Q o LB
    /// del mando. Un toque corto (hasta <see cref="TapSeconds"/>) tira suave, a lo mínimo. Mantener carga hasta <see cref="FullSeconds"/>
    /// con una curva suave, y al soltar sale con la fuerza interpolada. Lo pesado sale más lento (<see cref="MassFactor"/>). En VR no se
    /// usa: allá se tira con el movimiento de la mano (<see cref="ThrowMath"/>). Lógica pura, con test EditMode.
    /// </summary>
    public static class ThrowChargeMath
    {
        /// <summary>Apretado hasta esto (s) es un toque: carga 0, tiro mínimo (cerquita).</summary>
        public const float TapSeconds = 0.15f;
        /// <summary>A los tantos segundos de mantener, la carga llega al máximo (y ahí se queda).</summary>
        public const float FullSeconds = 1f;
        /// <summary>Rapidez de salida como factor de la base del jugador (throwSpeed, 7 m/s): de 2,8 a 14 m/s.</summary>
        public const float MinFactor = 0.4f, MaxFactor = 2f;
        /// <summary>Impulso hacia arriba (m/s) con carga 0 y con carga llena (antes era fijo, 1,2).</summary>
        public const float MinLift = 0.8f, MaxLift = 2f;
        /// <summary>Hasta esta masa (kg) sale a toda velocidad; desde ahí se frena (ver <see cref="MassFactor"/>).</summary>
        public const float MassFree = 2f, MassSoft = 20f;

        /// <summary>
        /// Carga (0 a 1) tras mantener <paramref name="heldSeconds"/>: 0 hasta el toque, después una curva suave (smoothstep) que llega
        /// a 1 en <see cref="FullSeconds"/>. Es fina al principio, para tiros cortos precisos, y no pasa del tope.
        /// </summary>
        public static float Charge(float heldSeconds)
        {
            if (!(heldSeconds > TapSeconds)) return 0f;
            float t = Mathf.Clamp01((heldSeconds - TapSeconds) / (FullSeconds - TapSeconds));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Rapidez de salida (m/s) hacia la mira para esa carga, sin la masa.</summary>
        public static float Speed(float charge, float baseSpeed) => baseSpeed * Mathf.Lerp(MinFactor, MaxFactor, Mathf.Clamp01(charge));

        /// <summary>Impulso hacia arriba (m/s) para esa carga, sin la masa.</summary>
        public static float Lift(float charge) => Mathf.Lerp(MinLift, MaxLift, Mathf.Clamp01(charge));

        /// <summary>
        /// Cuánto de la velocidad se lleva un objeto de esa masa. 1 hasta <see cref="MassFree"/> kg; después baja con la raíz:
        /// 22 kg ≈ 0,71, 100 kg ≈ 0,41 y 600 kg ≈ 0,18. Lo grande todavía se arroja, pero no como una pluma.
        /// </summary>
        public static float MassFactor(float mass) => 1f / Mathf.Sqrt(1f + Mathf.Max(0f, mass - MassFree) / MassSoft);

        /// <summary>Velocidad de salida: hacia <paramref name="aim"/> más el impulso hacia arriba, las dos por la masa.</summary>
        public static Vector3 Velocity(Vector3 aim, float charge, float mass, float baseSpeed)
        {
            Vector3 dir = aim.sqrMagnitude > 1e-8f ? aim.normalized : Vector3.forward;
            return (dir * Speed(charge, baseSpeed) + Vector3.up * Lift(charge)) * MassFactor(mass);
        }

        /// <summary>
        /// Lo que muestra el indicador junto a la mira: -1 = nada (no se carga, o todavía es un toque y no hace falta mostrarlo);
        /// si no, la carga.
        /// </summary>
        public static float Indicator(float heldSeconds) => heldSeconds > TapSeconds ? Charge(heldSeconds) : -1f;
    }
}

using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Cuentas puras de los juguetes de viento (KI-204, Tamara 2026-12-07: «NADA de lo que hay acá reacciona al aire»). El chorro de viento
    /// de <c>MagicField</c> mide 0,2-0,4 m de radio: a los juguetes (veletas, molinetes, ropa, muñecos) se les da un alcance más generoso
    /// para que se muevan aunque no estén justo en la línea del chorro, la fuerza va en cada «vela» (así gira lo que tiene eje) y una
    /// brisa suave con ráfagas los mueve siempre un poco.
    /// </summary>
    public static class WindCatcherMath
    {
        /// <summary>El alcance lateral de los juguetes: veces el radio del chorro.</summary>
        public const float RadiusBoost = 3f;
        /// <summary>Alcance lateral mínimo (m) a cualquier distancia del chorro.</summary>
        public const float MinCatchRadius = 1.5f;
        /// <summary>El chorro llega a los juguetes hasta este múltiplo de su largo, apagándose en el último tramo.</summary>
        public const float LengthBoost = 1.5f;
        public const float AirDensity = 1.2f, Cd = 1.1f;

        /// <summary>
        /// Cuánto (0-1) le llega a un punto el chorro que sale del origen hacia <paramref name="dir"/> (unitario), de largo
        /// <paramref name="length"/> y radio <paramref name="radius"/>: 1 en el eje, cae hacia el borde y se apaga después del largo.
        /// </summary>
        public static float JetCatch(Vector3 offset, Vector3 dir, float length, float radius)
        {
            if (length <= 0f) return 0f;
            float along = Vector3.Dot(offset, dir);
            float reach = length * LengthBoost;
            if (along < 0f || along > reach) return 0f;
            float catchRadius = Mathf.Max(radius * RadiusBoost, MinCatchRadius) * (1f + 0.5f * Mathf.Clamp01(along / length));
            float off = (offset - dir * along).magnitude;
            if (off >= catchRadius) return 0f;
            float side = Mathf.Sqrt(1f - off / catchRadius);
            float tail = along <= length ? 1f : 1f - (along - length) / (reach - length);
            return side * tail;
        }

        /// <summary>
        /// Brisa de la zona en el instante <paramref name="time"/>: (factor de velocidad, giro en grados sobre la dirección base). Suave, con
        /// una ráfaga cada tanto; <paramref name="phase"/> (0-1) desfasa un poco a cada juguete para que no se muevan todos juntos.
        /// </summary>
        public static Vector2 Breeze(float time, float phase)
        {
            float gust = Mathf.Max(0f, Mathf.Sin(time * 0.23f + phase * 0.6f));
            gust *= gust; gust *= gust;
            float speed = 0.55f + 0.25f * Mathf.Sin(time * 0.71f + phase * 6.28f) + 0.4f * gust;
            float yaw = 25f * Mathf.Sin(time * 0.13f + phase * 0.5f) + 8f * Mathf.Sin(time * 1.1f + phase * 3f);
            return new Vector2(Mathf.Max(0f, speed), yaw);
        }

        /// <summary>Fuerza del aire sobre una placa (vela con cara): empuja a lo largo de su normal, con el signo del viento que la cruza.</summary>
        public static Vector3 PlateForce(Vector3 relativeWind, Vector3 normal, float area)
        {
            float vn = Vector3.Dot(relativeWind, normal);
            return normal * (0.5f * AirDensity * Cd * area * vn * Mathf.Abs(vn));
        }

        /// <summary>Fuerza del aire sobre un bulto (vela sin cara): a favor del viento relativo.</summary>
        public static Vector3 BluffForce(Vector3 relativeWind, float area)
            => relativeWind * (0.5f * AirDensity * Cd * area * relativeWind.magnitude);
    }
}

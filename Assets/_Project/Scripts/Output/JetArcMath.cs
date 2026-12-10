using UnityEngine;

namespace SpellSimulator.Output
{
    /// <summary>Hacia donde sale el chorro de agua: decide como termina (agua29).</summary>
    public enum JetAim { Up, Side, Down }

    /// <summary>
    /// Arco del chorro de agua (agua29, pedido de Tamara 2026-12-10: «no cambia segun el angulo de tiro»). Logica pura: una parabola
    /// desde la boca con velocidad inicial y gravedad, muestreada en un buffer que llena quien llama (sin allocations).
    /// Mientras el agua sube frena mas fuerte (<see cref="RiseGravityFactor"/>): hacia arriba el chorro queda corto y termina en el apice
    /// como geiser; de costado recorre mucho y despues cae; hacia abajo pega cerca. La fisica (<see cref="MagicField"/>) y el tubo
    /// (<see cref="WaterJetTube"/>) usan el mismo arco (<see cref="JetArc"/>).
    /// </summary>
    public static class JetArcMath
    {
        /// <summary>Puntos del arco (anillos del tubo): 16 tramos.</summary>
        public const int Segments = 16;
        /// <summary>Tiro horizontal: a la distancia <c>ConeLength</c> el agua ya bajo esta fraccion de ese largo.</summary>
        public const float SideDropFraction = 0.25f;
        /// <summary>Mientras sube, la gravedad efectiva es mayor (roce del aire sobre el chorro que trepa): geiser mas corto.</summary>
        public const float RiseGravityFactor = 1.8f;
        /// <summary>Elevacion (grados) desde la que el chorro va «hacia arriba» y termina en corona en el apice.</summary>
        public const float UpAngle = 50f;
        /// <summary>Elevacion (grados, negativa) bajo la que el chorro va «hacia abajo».</summary>
        public const float DownAngle = -30f;
        /// <summary>Lo mas que baja el arco bajo la boca si no choca con nada (m).</summary>
        public const float MaxDrop = 6f;
        /// <summary>La tinta poderosa empuja mas el agua (velocidad x raiz de la potencia, con topes).</summary>
        public const float MinInkSpeed = 0.85f, MaxInkSpeed = 1.5f;

        /// <summary>Clasifica la direccion del tiro por su elevacion respecto del horizonte.</summary>
        public static JetAim Classify(Vector3 dir)
        {
            float mag = dir.magnitude;
            if (mag < 1e-6f) return JetAim.Side;
            float elevation = Mathf.Asin(Mathf.Clamp(dir.y / mag, -1f, 1f)) * Mathf.Rad2Deg;
            if (elevation >= UpAngle) return JetAim.Up;
            if (elevation <= DownAngle) return JetAim.Down;
            return JetAim.Side;
        }

        /// <summary>
        /// Velocidad de salida (m/s): la que hace que un tiro horizontal baje <see cref="SideDropFraction"/>·L a la distancia L
        /// (v² = g·L / (2·d)), escalada por la tinta.
        /// </summary>
        public static float LaunchSpeed(float coneLength, float inkPower, float gravity)
        {
            float length = Mathf.Max(coneLength, 0.1f);
            float g = Mathf.Max(gravity, 0.1f);
            float ink = Mathf.Clamp(Mathf.Sqrt(Mathf.Max(inkPower, 0f)), MinInkSpeed, MaxInkSpeed);
            return Mathf.Sqrt(g * length / (2f * SideDropFraction)) * ink;
        }

        /// <summary>Posicion a los <paramref name="t"/> s: horizontal uniforme; vertical con gravedad mayor mientras sube.</summary>
        public static Vector3 PositionAt(Vector3 origin, Vector3 velocity, float gravity, float t)
        {
            float vy = velocity.y;
            float y;
            if (vy > 0f)
            {
                float gUp = gravity * RiseGravityFactor;
                float tApex = vy / gUp;
                if (t <= tApex) y = vy * t - 0.5f * gUp * t * t;
                else
                {
                    float fall = t - tApex;
                    y = vy * vy / (2f * gUp) - 0.5f * gravity * fall * fall;
                }
            }
            else y = vy * t - 0.5f * gravity * t * t;
            return new Vector3(origin.x + velocity.x * t, origin.y + y, origin.z + velocity.z * t);
        }

        /// <summary>Velocidad a los <paramref name="t"/> s (tangente del arco).</summary>
        public static Vector3 VelocityAt(Vector3 velocity, float gravity, float t)
        {
            float vy = velocity.y;
            float y;
            if (vy > 0f)
            {
                float gUp = gravity * RiseGravityFactor;
                float tApex = vy / gUp;
                y = t <= tApex ? vy - gUp * t : -gravity * (t - tApex);
            }
            else y = vy - gravity * t;
            return new Vector3(velocity.x, y, velocity.z);
        }

        /// <summary>Segundos hasta el apice (0 si sale horizontal o hacia abajo).</summary>
        public static float ApexTime(Vector3 velocity, float gravity) =>
            velocity.y > 0f ? velocity.y / (gravity * RiseGravityFactor) : 0f;

        /// <summary>Altura del apice sobre la boca (m).</summary>
        public static float ApexHeight(Vector3 velocity, float gravity) =>
            velocity.y > 0f ? velocity.y * velocity.y / (2f * gravity * RiseGravityFactor) : 0f;

        /// <summary>
        /// Duracion del arco: hacia arriba termina en el apice (corona); de costado y hacia abajo, cuando bajo <see cref="MaxDrop"/>
        /// bajo la boca (si antes no choca).
        /// </summary>
        public static float EndTime(Vector3 velocity, float gravity, JetAim aim)
        {
            float g = Mathf.Max(gravity, 0.1f);
            float tApex = ApexTime(velocity, g);
            if (aim == JetAim.Up && tApex > 0f) return tApex;
            if (velocity.y > 0f) return tApex + Mathf.Sqrt(2f * (ApexHeight(velocity, g) + MaxDrop) / g);
            float vy = velocity.y;
            return (vy + Mathf.Sqrt(vy * vy + 2f * g * MaxDrop)) / g;
        }

        /// <summary>Llena <paramref name="points"/> con el arco en tiempos iguales de 0 a <paramref name="endTime"/>. Devuelve cuantos puso.</summary>
        public static int Sample(Vector3 origin, Vector3 velocity, float gravity, float endTime, Vector3[] points)
        {
            if (points == null || points.Length < 2) return 0;
            int n = points.Length;
            float dt = Mathf.Max(endTime, 1e-4f) / (n - 1);
            for (int i = 0; i < n; i++) points[i] = PositionAt(origin, velocity, gravity, dt * i);
            return n;
        }

        /// <summary>Llena <paramref name="cumulative"/> con el largo acumulado del arco en cada punto. Devuelve el largo total.</summary>
        public static float Accumulate(Vector3[] points, int count, float[] cumulative)
        {
            float total = 0f;
            if (count > 0) cumulative[0] = 0f;
            for (int i = 1; i < count; i++)
            {
                total += Vector3.Distance(points[i - 1], points[i]);
                cumulative[i] = total;
            }
            return total;
        }

        /// <summary>Corta el arco en el tramo <paramref name="segment"/> a la fraccion <paramref name="fraction"/>. Devuelve la cantidad nueva de puntos.</summary>
        public static int Truncate(Vector3[] points, int count, int segment, float fraction)
        {
            if (segment < 0 || segment >= count - 1) return count;
            points[segment + 1] = Vector3.Lerp(points[segment], points[segment + 1], Mathf.Clamp01(fraction));
            return segment + 2;
        }

        /// <summary>Punto y tangente (normalizada) a la distancia <paramref name="length"/> sobre el arco.</summary>
        public static Vector3 PointAtLength(Vector3[] points, float[] cumulative, int count, float length, out Vector3 tangent)
        {
            tangent = Vector3.forward;
            if (count <= 0) return Vector3.zero;
            if (count == 1) return points[0];
            int seg = count - 2;
            for (int i = 1; i < count; i++)
                if (cumulative[i] >= length) { seg = i - 1; break; }
            float segLen = cumulative[seg + 1] - cumulative[seg];
            Vector3 d = points[seg + 1] - points[seg];
            if (d.sqrMagnitude > 1e-10f) tangent = d.normalized;
            float f = segLen > 1e-6f ? Mathf.Clamp01((length - cumulative[seg]) / segLen) : 0f;
            return points[seg] + d * f;
        }

        /// <summary>
        /// Punto del arco mas cercano a <paramref name="p"/>: distancia al eje, largo recorrido hasta ahi y tangente del tramo.
        /// </summary>
        public static float DistanceToPath(Vector3[] points, float[] cumulative, int count, Vector3 p, out float along, out Vector3 tangent)
        {
            along = 0f;
            tangent = Vector3.forward;
            float best = float.MaxValue;
            for (int i = 0; i < count - 1; i++)
            {
                Vector3 a = points[i];
                Vector3 d = points[i + 1] - a;
                float len2 = d.sqrMagnitude;
                if (len2 < 1e-10f) continue;
                float f = Mathf.Clamp01(Vector3.Dot(p - a, d) / len2);
                float dist = (a + d * f - p).sqrMagnitude;
                if (dist < best)
                {
                    best = dist;
                    float len = Mathf.Sqrt(len2);
                    along = cumulative[i] + len * f;
                    tangent = d / len;
                }
            }
            return best == float.MaxValue ? float.MaxValue : Mathf.Sqrt(best);
        }

        /// <summary>Primer cruce del arco con la altura <paramref name="y"/> (bajando o subiendo). False si no la cruza.</summary>
        public static bool CrossHeight(Vector3[] points, int count, float y, out int segment, out float fraction)
        {
            segment = -1;
            fraction = 0f;
            for (int i = 0; i < count - 1; i++)
            {
                float a = points[i].y - y, b = points[i + 1].y - y;
                if (a == 0f) { segment = i; return true; }
                if ((a > 0f) == (b > 0f) && b != 0f) continue;
                segment = i;
                fraction = a / (a - b);
                return true;
            }
            return false;
        }

        /// <summary>Distancia horizontal entre dos puntos (m).</summary>
        public static float Horizontal(Vector3 a, Vector3 b)
        {
            float dx = b.x - a.x, dz = b.z - a.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}

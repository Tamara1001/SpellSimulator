using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Trailer
{
    /// <summary>
    /// Cuentas puras del trailer (sin MonoBehaviour): vectores de los datos, recorrido de la pluma por los trazos de un sello,
    /// caminata y recorrido de cámara. Las prueban los tests EditMode; todo es determinista (la toma sale igual en cada versión).
    /// </summary>
    public static class TrailerMath
    {
        /// <summary>Radio del anillo en el cuadrado central del lienzo (HarnessSeals.RingRadius).</summary>
        public const float RingRadius = 0.42f;

        /// <summary>Arreglo de los datos -> vector (faltantes en 0).</summary>
        public static Vector3 Vec(float[] v) =>
            v == null ? Vector3.zero : new Vector3(v.Length > 0 ? v[0] : 0f, v.Length > 1 ? v[1] : 0f, v.Length > 2 ? v[2] : 0f);

        /// <summary>Punto en unidades de anillo (centro 0, radio 1, Y arriba) -> UV del lienzo, con el anillo en el cuadrado central.</summary>
        public static Vector2 RingToUv(Vector2 p, Vector2 isotropic)
        {
            float side = Mathf.Min(isotropic.x, isotropic.y);
            Vector2 q = isotropic * 0.5f + p * (RingRadius * side);
            return new Vector2(q.x / Mathf.Max(isotropic.x, 1e-6f), q.y / Mathf.Max(isotropic.y, 1e-6f));
        }

        /// <summary>Largo total de una lista de trazos.</summary>
        public static float TotalLength(List<List<Vector2>> strokes)
        {
            float total = 0f;
            if (strokes == null) return 0f;
            for (int s = 0; s < strokes.Count; s++)
            {
                var pts = strokes[s];
                for (int i = 1; i < pts.Count; i++) total += Vector2.Distance(pts[i - 1], pts[i]);
            }
            return total;
        }

        /// <summary>
        /// Cuántos puntos de la lista aplanada de trazos ya dibujó la pluma con avance <paramref name="progress"/> (0..1), a velocidad
        /// constante por largo de trazo. Devuelve el índice de trazo y la cantidad de puntos de ese trazo hechos (al menos 1 si empezó).
        /// Con progress 1, todo (trazo = cantidad de trazos).
        /// </summary>
        public static void PenProgress(List<List<Vector2>> strokes, float total, float progress, out int stroke, out int points)
        {
            stroke = 0; points = 0;
            if (strokes == null || strokes.Count == 0) return;
            if (progress >= 1f || total <= 0f) { stroke = strokes.Count; return; }
            float target = Mathf.Max(0f, progress) * total, run = 0f;
            for (int s = 0; s < strokes.Count; s++)
            {
                var pts = strokes[s];
                float len = 0f;
                for (int i = 1; i < pts.Count; i++) len += Vector2.Distance(pts[i - 1], pts[i]);
                if (run + len < target || (len <= 0f && run < target)) { run += len; continue; }
                // dentro de este trazo
                stroke = s;
                points = 1;
                for (int i = 1; i < pts.Count; i++)
                {
                    run += Vector2.Distance(pts[i - 1], pts[i]);
                    if (run > target) break;
                    points = i + 1;
                }
                return;
            }
            stroke = strokes.Count;
        }

        /// <summary>Avance de la pluma con aceleración suave al principio y al final de todo el dibujo (0..1).</summary>
        public static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>Paso de caminata: avanza hacia <paramref name="to"/> a <paramref name="speed"/> m/s, en el plano. True si llegó.</summary>
        public static bool Step(ref Vector3 position, Vector3 to, float speed, float dt)
        {
            Vector3 delta = to - position;
            delta.y = 0f;
            float dist = delta.magnitude, step = Mathf.Max(0f, speed) * Mathf.Max(0f, dt);
            if (dist <= step || dist < 1e-4f) { position.x = to.x; position.z = to.z; return true; }
            position += delta / dist * step;
            return false;
        }

        /// <summary>Giro hacia un rumbo (grados) a lo sumo <paramref name="maxDeg"/>.</summary>
        public static float TurnTowards(float yaw, float target, float maxDeg) => Mathf.MoveTowardsAngle(yaw, target, Mathf.Max(0f, maxDeg));

        /// <summary>Rumbo en grados (0 = +Z, 90 = +X) de una dirección en el plano.</summary>
        public static float YawOf(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

        /// <summary>
        /// Pose de cámara en el tiempo <paramref name="t"/> entre claves ordenadas por tiempo: Catmull-Rom en posición, slerp suavizado
        /// en giro. Antes de la primera y después de la última, quieta.
        /// </summary>
        public static Pose CameraAt(IReadOnlyList<float> times, IReadOnlyList<Vector3> positions, IReadOnlyList<Quaternion> rotations, float t)
        {
            int n = times != null ? times.Count : 0;
            if (n == 0) return new Pose(Vector3.zero, Quaternion.identity);
            if (n == 1 || t <= times[0]) return new Pose(positions[0], rotations[0]);
            if (t >= times[n - 1]) return new Pose(positions[n - 1], rotations[n - 1]);
            int i = 0;
            while (i < n - 2 && t > times[i + 1]) i++;
            float span = Mathf.Max(1e-5f, times[i + 1] - times[i]);
            float u = Mathf.Clamp01((t - times[i]) / span);
            Vector3 p0 = positions[Mathf.Max(0, i - 1)], p1 = positions[i], p2 = positions[i + 1], p3 = positions[Mathf.Min(n - 1, i + 2)];
            Vector3 pos = CatmullRom(p0, p1, p2, p3, u);
            Quaternion rot = Quaternion.Slerp(rotations[i], rotations[i + 1], Ease(u));
            return new Pose(pos, rot);
        }

        public static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float u)
        {
            float u2 = u * u, u3 = u2 * u;
            return 0.5f * (2f * p1 + (-p0 + p2) * u + (2f * p0 - 5f * p1 + 4f * p2 - p3) * u2 + (-p0 + 3f * p1 - 3f * p2 + p3) * u3);
        }

        /// <summary>Nombre de carpeta seguro para un commit o un id (sin caracteres raros).</summary>
        public static string SafeName(string s)
        {
            if (string.IsNullOrEmpty(s)) return "sin-nombre";
            var chars = s.Trim().ToCharArray();
            for (int i = 0; i < chars.Length; i++)
                if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '-' && chars[i] != '_') chars[i] = '-';
            return new string(chars);
        }
        /// <summary>
        /// Cuadro grabado que toca en el tiempo <paramref name="t"/> (búsqueda binaria en <paramref name="times"/>, crecientes) y la
        /// fracción <paramref name="u"/> hacia el siguiente, para interpolar poses. Antes del primero: 0 y u 0; después del último: el último y u 0.
        /// </summary>
        public static int FrameAt(IReadOnlyList<float> times, float t, out float u)
        {
            u = 0f;
            int n = times != null ? times.Count : 0;
            if (n == 0 || t <= times[0]) return 0;
            if (t >= times[n - 1]) return n - 1;
            int lo = 0, hi = n - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (times[mid] <= t) lo = mid; else hi = mid;
            }
            float span = times[hi] - times[lo];
            u = span > 1e-6f ? (t - times[lo]) / span : 0f;
            return lo;
        }

        /// <summary>
        /// Cámara estabilizada de una toma de VR: sigue la cabeza con un suavizado exponencial (<paramref name="posRate"/> y
        /// <paramref name="rotRate"/> por segundo) y sin rolido (el horizonte queda derecho aunque la cabeza se incline).
        /// </summary>
        public static Pose Stabilize(Pose current, Vector3 headPosition, Quaternion headRotation, float dt, float posRate, float rotRate)
        {
            Vector3 forward = headRotation * Vector3.forward;
            if (forward.sqrMagnitude < 1e-6f || Mathf.Abs(forward.normalized.y) > 0.999f) forward = current.rotation * Vector3.forward;
            Quaternion level = Quaternion.LookRotation(forward, Vector3.up);
            float kp = 1f - Mathf.Exp(-posRate * Mathf.Max(0f, dt));
            float kr = 1f - Mathf.Exp(-rotRate * Mathf.Max(0f, dt));
            Quaternion rotation = Quaternion.Slerp(current.rotation, level, kr);
            // el Slerp entre dos poses sin rolido puede dejar un poco: se rehace con el mismo adelante y el arriba del mundo
            rotation = Quaternion.LookRotation(rotation * Vector3.forward, Vector3.up);
            return new Pose(Vector3.Lerp(current.position, headPosition, kp), rotation);
        }

        /// <summary>
        /// Mirada de alguien quieto: un vaivén lento y suave de la cabeza (yaw y pitch en -1..1), distinto por <paramref name="seed"/>.
        /// Suma de dos senos de períodos que no se repiten seguido, así no parece un péndulo.
        /// </summary>
        public static void IdleLook(float time, float seed, out float yaw, out float pitch)
        {
            yaw = 0.7f * Mathf.Sin(time * 0.43f + seed) + 0.3f * Mathf.Sin(time * 1.07f + seed * 1.7f);
            pitch = 0.6f * Mathf.Sin(time * 0.31f + seed * 0.6f) + 0.4f * Mathf.Sin(time * 0.83f + seed * 2.3f);
        }

        /// <summary>
        /// Cámara en órbita: a <paramref name="radius"/> m de <paramref name="center"/> en el plano, a <paramref name="height"/> m sobre él,
        /// en el ángulo <paramref name="angleDeg"/> (0 = al norte, +Z; crece hacia el este) y mirando al centro a <paramref name="lookHeight"/> m.
        /// </summary>
        public static Pose Orbit(Vector3 center, float radius, float height, float angleDeg, float lookHeight)
        {
            float a = angleDeg * Mathf.Deg2Rad;
            Vector3 position = center + new Vector3(Mathf.Sin(a) * radius, height, Mathf.Cos(a) * radius);
            Vector3 look = center + Vector3.up * lookHeight - position;
            return new Pose(position, look.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(look, Vector3.up) : Quaternion.identity);
        }
    }
}

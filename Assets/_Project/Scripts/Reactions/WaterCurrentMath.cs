using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// fisica30 (Tamara: «cerca de la cascada, el agua debería empujar al player hacia el fin del lago»): corriente del arroyo y del lago.
    /// El agua corre por un camino de tres puntos (pie de la cascada → desembocadura del arroyo → punta lejana del lago). La velocidad es
    /// maxima al pie, baja a lo largo del camino y se apaga hacia los costados. Matematica pura (sin Unity en runtime): la aplica
    /// <see cref="WaterVolume"/> a lo que esta sumergido, con el mismo modelo de acople que el viento (tira hacia la velocidad del agua).
    /// </summary>
    public static class WaterCurrentMath
    {
        /// <summary>Velocidad (m/s) de la corriente al pie de la cascada.</summary>
        public const float PeakSpeed = 3.4f;
        /// <summary>Fraccion de <see cref="PeakSpeed"/> que queda en la punta lejana del lago.</summary>
        public const float EndFraction = 0.2f;
        /// <summary>Semiancho (m) donde la corriente sigue entera, en el arroyo y en el lago; se interpola a lo largo del camino.</summary>
        public const float RiverCore = 2.6f, LakeCore = 5f;
        /// <summary>Distancia extra (m) en que la corriente se apaga hacia los costados.</summary>
        public const float Falloff = 2.5f;
        /// <summary>Acople (1/s) con que un cuerpo sumergido tira hacia la velocidad del agua.</summary>
        public const float Coupling = 4.5f;
        /// <summary>Distancia (m) mas alla de la punta del lago en que el camino se prolonga desde el centro del lago.</summary>
        public const float LakeReach = 13f;

        /// <summary>Camino de la corriente en el plano XZ: pie de la cascada, desembocadura y punta lejana del lago (cacheado, sin GC).</summary>
        public static readonly Vector2[] Path = BuildPath();

        private static Vector2[] BuildPath()
        {
            Vector2 foot = World.Map.ValleyShape.FallFoot, mouth = World.Map.ValleyShape.RiverEnd, lake = World.Map.ValleyShape.LakeCenter;
            Vector2 end = lake + (lake - mouth).normalized * LakeReach;
            return new[] { foot, mouth, end };
        }

        /// <summary>Velocidad del agua (m/s, horizontal) en <paramref name="p"/> sobre el camino de tres puntos; cero fuera de la corriente.</summary>
        public static Vector3 Flow(Vector3 p, Vector2[] path)
        {
            Vector2 q = new Vector2(p.x, p.z);
            float bestDist = float.MaxValue, bestAlong = 0f, total = 0f;
            Vector2 bestDir = Vector2.zero;
            for (int i = 0; i + 1 < path.Length; i++)
            {
                Vector2 ab = path[i + 1] - path[i];
                float len = ab.magnitude;
                if (len < 1e-4f) continue;
                Vector2 dir = ab / len;
                float t = Mathf.Clamp(Vector2.Dot(q - path[i], dir), 0f, len);
                float d = Vector2.Distance(q, path[i] + dir * t);
                if (d < bestDist) { bestDist = d; bestAlong = total + t; bestDir = dir; }
                total += len;
            }
            if (total < 1e-3f) return Vector3.zero;
            float along01 = Mathf.Clamp01(bestAlong / total);
            float core = Mathf.Lerp(RiverCore, LakeCore, along01);
            float side = 1f - Mathf.Clamp01((bestDist - core) / Falloff);
            if (side <= 0f) return Vector3.zero;
            float speed = PeakSpeed * Mathf.Lerp(1f, EndFraction, along01) * side;
            return new Vector3(bestDir.x, 0f, bestDir.y) * speed;
        }

        /// <summary>Corriente del valle de la pradera (camino real, <see cref="Path"/>).</summary>
        public static Vector3 Flow(Vector3 p) => Flow(p, Path);

        /// <summary>Aceleracion (m/s2) que la corriente imprime a un cuerpo con velocidad horizontal <paramref name="velocity"/>: tira hacia el agua, sin pasarse.</summary>
        public static Vector3 Acceleration(Vector3 flow, Vector3 velocity, float submerged)
        {
            Vector3 relative = flow - new Vector3(velocity.x, 0f, velocity.z);
            return relative * (Coupling * Mathf.Clamp01(submerged));
        }
    }
}

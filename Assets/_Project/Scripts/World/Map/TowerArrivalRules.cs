using UnityEngine;

namespace SpellSimulator.World.Map
{
    /// <summary>
    /// pisos22 (Tamara, 2026-12-09): «la estacion 1 de cada piso tiene que verse al llegar por la escalera». Todas las escaleras de la torre
    /// bajan de 180° a 0° (TowerBuilder.RampStart): se llega a cada piso al este (0°), en el medio de la escalera, mirando al sur (sentido
    /// horario). La estacion 1 tiene que quedar adelante, a un paso o dos y casi derecho (<see cref="InView"/>). Plano XZ local de la torre.
    /// </summary>
    public static class TowerArrivalRules
    {
        /// <summary>Radio del pie de la escalera: el medio entre la zanca (4,14) y el borde de afuera de los escalones (5,75).</summary>
        public const float FootR = 4.95f;
        /// <summary>Distancia (m) y desvio maximo (grados) de la estacion 1 desde el pie de la escalera.</summary>
        public const float MinView = 1f, MaxView = 2f, MaxOff = 25f;

        /// <summary>Pie de la escalera (x, z).</summary>
        public static Vector2 Foot => new Vector2(FootR, 0f);
        /// <summary>Hacia donde se mira al bajar: el sur.</summary>
        public static Vector2 Direction => new Vector2(0f, -1f);

        /// <summary>Punto del plano (x, z) en ese radio y angulo, como TowerBuilder.Polar sin altura.</summary>
        public static Vector2 Flat(float r, float angleDeg) =>
            new Vector2(r * Mathf.Cos(angleDeg * Mathf.Deg2Rad), r * Mathf.Sin(angleDeg * Mathf.Deg2Rad));

        /// <summary>Distancia del pie de la escalera al punto.</summary>
        public static float Distance(Vector2 point) => Vector2.Distance(Foot, point);

        /// <summary>Desvio (grados, sin signo) entre la direccion de llegada y la linea del pie de la escalera al punto.</summary>
        public static float OffAxis(Vector2 point) => Vector2.Angle(Direction, point - Foot);

        /// <summary>¿El punto queda adelante al bajar, a 1-2 m y a menos de 25° de la direccion de llegada?</summary>
        public static bool InView(Vector2 point)
        {
            float d = Distance(point);
            return d >= MinView && d <= MaxView && OffAxis(point) <= MaxOff;
        }

        /// <summary>Direccion (normalizada) del pie de la escalera al punto: la linea de vista.</summary>
        public static Vector2 Sight(Vector2 point) => (point - Foot).normalized;

        /// <summary>
        /// Giro (grados sobre Y, como Quaternion.Euler) de un mueble puesto a lo largo de la linea de vista: su +Z mira a la derecha de quien
        /// llega (hacia el centro de la torre) y su +X vuelve hacia la escalera.
        /// </summary>
        public static float AlongSightYaw(Vector2 point)
        {
            Vector2 u = Sight(point);
            return Mathf.Repeat(Mathf.Atan2(u.y, -u.x) * Mathf.Rad2Deg, 360f);
        }

        /// <summary>Radio y angulo (grados, 0..360) de un punto del plano.</summary>
        public static Vector2 ToPolar(Vector2 point) =>
            new Vector2(point.magnitude, Mathf.Repeat(Mathf.Atan2(point.y, point.x) * Mathf.Rad2Deg, 360f));
    }
}

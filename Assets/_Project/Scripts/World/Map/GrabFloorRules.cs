using UnityEngine;

namespace SpellSimulator.World.Map
{
    /// <summary>
    /// piso-agarre21 (Tamara, 2026-12-09): el piso 2 de la torre (agarrar y tirar) se recorre en el orden del camino desde la escalera, como el
    /// piso de dibujo (piso-dibujo20): se llega al este (0°) y se va en sentido horario hasta la bajada, que tapa la pila de cajas (198°).
    /// Una alfombra-sendero por adentro de las estaciones marca el camino. Grados: 0 = este, 90 = norte; radios en metros desde el eje.
    /// </summary>
    public static class GrabFloorRules
    {
        /// <summary>
        /// Estaciones en orden: 1 agarrar y soltar, 2 dejar flotando (el cubo), 3 lienzo en el aire, 4 lienzo vertical, 5 diana y 6 la pila
        /// (final: despejar la bajada). La diana cuelga frente a la cara del muro de 216°, sin ventana en este piso (TowerBuilder.WindowSegments).
        /// </summary>
        public const float GrabAngle = 330f, PinAngle = 305f, FloatAngle = 280f, UprightAngle = 255f, TargetAngle = 220f, PileAngle = 198f;
        /// <summary>Pedestal del objeto «lejos» de la estacion 1 (se agarra apuntando, desde el sendero).</summary>
        public const float FarGrabAngle = 343f, FarGrabR = 5f;
        /// <summary>Radio de los pedestales; de la diana y de la alfombra de tiro (adentro, frente a ella).</summary>
        public const float StationR = 3.6f, TargetR = 5f, ThrowMatR = 3.6f;
        /// <summary>Medio lado de un pedestal y medio largo (radial) de la alfombra de tiro.</summary>
        public const float PedestalHalf = 0.33f, ThrowMatHalf = 0.45f;
        /// <summary>Sendero: radio del tramo largo y ancho.</summary>
        public const float RunnerR = 2.8f, RunnerWidth = 0.5f;

        /// <summary>
        /// Puntos del sendero (radio, angulo), en el orden en que se camina: sale de la llegada de la rampa, entra hasta <see cref="RunnerR"/>,
        /// sigue por adentro de las estaciones y sale hacia la pila al final.
        /// </summary>
        public static readonly Vector2[] Runner =
        {
            new Vector2(4.9f, 356f), new Vector2(4.2f, 350f), new Vector2(3.4f, 343f), new Vector2(RunnerR, 334f),
            new Vector2(RunnerR, 318f), new Vector2(RunnerR, 302f), new Vector2(RunnerR, 286f), new Vector2(RunnerR, 270f),
            new Vector2(RunnerR, 254f), new Vector2(RunnerR, 238f), new Vector2(RunnerR, 224f), new Vector2(RunnerR, 210f),
            new Vector2(3.4f, 204f), new Vector2(3.85f, 201f),
        };

        /// <summary>Punto del plano (x, z) en ese radio y angulo, como TowerBuilder.Polar sin altura.</summary>
        public static Vector2 Flat(float r, float angleDeg) =>
            new Vector2(r * Mathf.Cos(angleDeg * Mathf.Deg2Rad), r * Mathf.Sin(angleDeg * Mathf.Deg2Rad));

        /// <summary>Paso horario (grados) desde la llegada (0°): sirve para comprobar el orden.</summary>
        public static float AlongPath(float angle) => Mathf.Repeat(360f - angle, 360f);

        /// <summary>Distancia minima del eje del sendero a un punto (muestreado cada 5 cm).</summary>
        public static float RunnerDistance(Vector2 point)
        {
            float best = float.MaxValue;
            for (int i = 0; i + 1 < Runner.Length; i++)
            {
                Vector2 a = Flat(Runner[i].x, Runner[i].y), b = Flat(Runner[i + 1].x, Runner[i + 1].y);
                int steps = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 0.05f));
                for (int s = 0; s <= steps; s++) best = Mathf.Min(best, Vector2.Distance(Vector2.Lerp(a, b, s / (float)steps), point));
            }
            return best;
        }
    }
}

using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Pose de escritura de la pluma, el lapiz y el pincel en la mano (KI-163, matriz de agarre puntos 1 y 4). Antes, en PC, iban
    /// casi horizontales (18° bajo la mirada) y tomados por el medio, entre los dedos como un cigarrillo; en VR, a lo largo del
    /// rayo (a 90° del mando). Ahora la punta va hacia adelante y abajo, como para escribir, y se toman cerca de la punta (pinza).
    /// Logica pura: la usa <see cref="World.PhysicalTool"/> y la prueban los tests EditMode. manos-pc: en PC la pose ya no sale de
    /// angulos de aca sino de la data de cada herramienta (<see cref="World.ToolGripPose"/>).
    /// </summary>
    public static class PenGripMath
    {
        /// <summary>[VR] Grados que la punta baja respecto del rayo del mando (una lapicera sale del puño hacia abajo).</summary>
        public const float VrDownDegrees = 35f;
        /// <summary>La pinza (pulgar e indice) toma la herramienta a esta distancia de la punta.</summary>
        public const float GripFromTip = 0.035f;

        /// <summary>
        /// [VR] Baja la direccion del rayo <paramref name="degrees"/> grados hacia <paramref name="down"/> (el piso del mundo al
        /// agarrar). Si el rayo ya apunta casi derecho para abajo lo deja como esta.
        /// </summary>
        public static Vector3 TiltToward(Vector3 ray, Vector3 down, float degrees)
        {
            if (ray.sqrMagnitude < 1e-8f) return ray;
            Vector3 r = ray.normalized;
            Vector3 axis = Vector3.Cross(r, down);
            if (axis.sqrMagnitude < 1e-4f) return r;
            return Quaternion.AngleAxis(degrees, axis.normalized) * r;
        }

        /// <summary>Punto de la herramienta donde va la pinza: <see cref="GripFromTip"/> antes de la punta, sobre su eje.</summary>
        public static Vector3 GripPoint(Vector3 tip, Vector3 tipDirection) =>
            tip - (tipDirection.sqrMagnitude > 1e-8f ? tipDirection.normalized : Vector3.zero) * GripFromTip;
    }
}

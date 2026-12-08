using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Marco de un portal para el viaje de objetos: centro del disco, rotación con +Z hacia el lado de la llegada (por donde
    /// sale lo que viaja), medio ancho y medio alto del disco y medio espesor del volumen de cruce.
    /// </summary>
    public readonly struct PortalFrame
    {
        public readonly Vector3 Center;
        public readonly Quaternion Rotation;
        public readonly Vector2 HalfSize;
        public readonly float HalfDepth;

        public PortalFrame(Vector3 center, Quaternion rotation, Vector2 halfSize, float halfDepth)
        {
            Center = center;
            Rotation = rotation;
            HalfSize = halfSize;
            HalfDepth = halfDepth;
        }

        /// <summary>Hacia afuera del lado de la llegada (+Z del marco).</summary>
        public Vector3 Out => Rotation * Vector3.forward;

        /// <summary>Distancia con signo de un punto al plano del disco (positiva del lado de la llegada).</summary>
        public float Side(Vector3 point) => Vector3.Dot(point - Center, Out);
    }

    /// <summary>
    /// Viaje de objetos por los portales (tanda portales-objetos). Lógica pura, sin allocations: detecta cuándo el centro de un
    /// cuerpo cruzó el plano del disco y lleva posición, orientación y velocidades del marco del portal de origen al de destino.
    /// Lo que entra por el frente (el lado de la llegada) sale por el frente del destino como si el portal fuera una puerta:
    /// girado 180° alrededor del vertical del portal. Lo que entra por detrás sale igual por el frente (sin girar), así nada
    /// aparece detrás del destino, contra la pared o la escalera.
    /// </summary>
    public static class PortalTransitMath
    {
        /// <summary>Margen (m) entre el objeto y el volumen de cruce del destino al salir.</summary>
        public const float ExitMargin = 0.05f;
        /// <summary>Margen (m) contra el borde del disco del destino al salir.</summary>
        public const float EdgeMargin = 0.1f;
        /// <summary>Segundos en que un cuerpo que acaba de viajar no puede volver a viajar (evita rebotes).</summary>
        public const float BodyCooldown = 0.5f;

        /// <summary>
        /// True si el centro pasó de un lado al otro del disco entre <paramref name="prevSide"/> y <paramref name="nowSide"/>
        /// (distancias con signo de <see cref="PortalFrame.Side"/>). <paramref name="fromFront"/>: venía del lado de la llegada.
        /// </summary>
        public static bool Crossed(float prevSide, float nowSide, out bool fromFront)
        {
            fromFront = prevSide > 0f;
            return (prevSide > 0f && nowSide <= 0f) || (prevSide < 0f && nowSide >= 0f);
        }

        /// <summary>Rotación que lleva direcciones del marco de origen al de destino.</summary>
        public static Quaternion Relative(in PortalFrame from, in PortalFrame to, bool fromFront)
        {
            Quaternion flip = fromFront ? Quaternion.AngleAxis(180f, Vector3.up) : Quaternion.identity;
            return to.Rotation * flip * Quaternion.Inverse(from.Rotation);
        }

        /// <summary>
        /// Posición de salida: el punto del disco por donde pasó, llevado al destino (dentro del disco) y corrido hacia afuera para
        /// que el objeto (radio <paramref name="clearance"/>) quede fuera del volumen de cruce del destino.
        /// </summary>
        public static Vector3 ExitPosition(in PortalFrame from, in PortalFrame to, bool fromFront, Vector3 position, float clearance)
        {
            Vector3 local = Quaternion.Inverse(from.Rotation) * (position - from.Center);
            if (fromFront) local.x = -local.x;   // girado 180°: lo que entra por la izquierda sale por la derecha de quien mira
            float hx = Mathf.Max(0f, to.HalfSize.x - EdgeMargin), hy = Mathf.Max(0f, to.HalfSize.y - EdgeMargin);
            local.x = Mathf.Clamp(local.x, -hx, hx);
            local.y = Mathf.Clamp(local.y, -hy, hy);
            local.z = to.HalfDepth + Mathf.Max(0f, clearance) + ExitMargin;
            return to.Center + to.Rotation * local;
        }

        /// <summary>
        /// Lleva un cuerpo del portal de origen al de destino: posición, orientación, velocidad y velocidad angular. La velocidad
        /// de salida siempre apunta hacia afuera del destino (si llegaba casi paralela al disco, se le saca la parte que entraría).
        /// </summary>
        public static void Transit(in PortalFrame from, in PortalFrame to, bool fromFront, float clearance,
            Vector3 position, Quaternion rotation, Vector3 velocity, Vector3 angularVelocity,
            out Vector3 outPosition, out Quaternion outRotation, out Vector3 outVelocity, out Vector3 outAngularVelocity)
        {
            Quaternion rel = Relative(from, to, fromFront);
            outPosition = ExitPosition(from, to, fromFront, position, clearance);
            outRotation = rel * rotation;
            outVelocity = rel * velocity;
            float into = Vector3.Dot(outVelocity, to.Out);
            if (into < 0f) outVelocity -= into * to.Out;
            outAngularVelocity = rel * angularVelocity;
        }
    }

    /// <summary>
    /// Enfriamiento de los cuerpos que viajaron (por instancia del Rigidbody). Búfer fijo y circular: sin allocations; si se
    /// llena, se pisa el más viejo.
    /// </summary>
    public static class PortalBodyCooldowns
    {
        private const int Capacity = 32;
        private static readonly int[] ids = new int[Capacity];
        private static readonly float[] until = new float[Capacity];
        private static int next;

        public static bool Ready(int bodyId, float now)
        {
            for (int i = 0; i < Capacity; i++)
                if (ids[i] == bodyId && now < until[i]) return false;
            return true;
        }

        public static void Mark(int bodyId, float now, float cooldown)
        {
            for (int i = 0; i < Capacity; i++)
                if (ids[i] == bodyId) { until[i] = now + cooldown; return; }
            ids[next] = bodyId;
            until[next] = now + cooldown;
            next = (next + 1) % Capacity;
        }

        public static void Clear()
        {
            for (int i = 0; i < Capacity; i++) { ids[i] = 0; until[i] = 0f; }
            next = 0;
        }
    }
}

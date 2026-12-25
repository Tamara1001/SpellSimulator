using UnityEngine;

namespace SpellSimulator.Net
{
    /// <summary>
    /// Lo puro de agarrar del brazo a otro jugador (fisica31, <see cref="NetArmGrab"/>): qué brazo está al alcance de la mano o de la mira,
    /// cuánto se arrastra el cuerpo cuando tiran más allá del largo del brazo y cuándo se corta. Con tests EditMode.
    /// </summary>
    public static class ArmGrabMath
    {
        /// <summary>VR: distancia (m) de la mano al antebrazo o la mano del otro para agarrarlo.</summary>
        public const float HandRadius = 0.17f;
        /// <summary>PC: desvío (m) de la mira al brazo del otro. Generoso: el brazo es fino y se mueve.</summary>
        public const float AimRadius = 0.3f;
        /// <summary>PC: alcance (m) del brazo para agarrar o empujar.</summary>
        public const float PcReach = 2.1f;
        /// <summary>Largo (m) del hombro a la muñeca: hasta ahí se mueve solo el brazo; más allá, arrastra el cuerpo.</summary>
        public const float ArmLength = 0.6f;
        /// <summary>Arrastre: velocidad por metro de estirón y topes (m/s).</summary>
        public const float TowPerMeter = 6f, TowMaxPc = 4f, TowMaxVr = 2.2f;
        /// <summary>Estirón (m) más allá del brazo con el que se suelta solo (una pared en el medio, un portal).</summary>
        public const float BreakStretch = 1.3f;
        /// <summary>Distancia máxima (m) entre los cuerpos y de la mano a la víctima que acepta el anfitrión.</summary>
        public const float MaxBodies = 3.4f, MaxTarget = 2.8f;
        /// <summary>Segundos sin noticias con los que un agarre se da por terminado.</summary>
        public const float Timeout = 0.6f;
        /// <summary>Segundos en los que no se puede volver a agarrar a quien se zafó.</summary>
        public const float FreeSeconds = 1f;

        /// <summary>Hombro aproximado (marco de la raíz, sin inclinación) a partir de la cabeza.</summary>
        public static Vector3 Shoulder(Vector3 head, Vector3 rightFlat, bool right) => head + Vector3.down * 0.28f + rightFlat * (right ? 0.19f : -0.19f);

        /// <summary>Distancia de un punto a un segmento.</summary>
        public static float SegmentDistance(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 ab = b - a;
            float len = ab.sqrMagnitude;
            float t = len > 1e-8f ? Mathf.Clamp01(Vector3.Dot(point - a, ab) / len) : 0f;
            return Vector3.Distance(point, a + ab * t);
        }

        /// <summary>Distancia de un rayo a un punto y cuánto se recorrió hasta el más cercano (nunca para atrás).</summary>
        public static float RayDistance(Vector3 origin, Vector3 direction, Vector3 point, out float along)
        {
            along = Mathf.Max(0f, Vector3.Dot(point - origin, direction));
            return Vector3.Distance(point, origin + direction * along);
        }

        /// <summary>Punto al alcance del brazo.</summary>
        public static Vector3 ClampReach(Vector3 shoulder, Vector3 target, float length) => shoulder + Vector3.ClampMagnitude(target - shoulder, length);

        /// <summary>Cuánto (m) pasa el tirón del largo del brazo.</summary>
        public static float Stretch(Vector3 shoulder, Vector3 target) => Mathf.Max(0f, Vector3.Distance(shoulder, target) - ArmLength);

        /// <summary>Velocidad horizontal con la que el tirón arrastra al cuerpo (cero si el brazo alcanza).</summary>
        public static Vector3 Tow(Vector3 shoulder, Vector3 target, bool vr)
        {
            float stretch = Stretch(shoulder, target);
            Vector3 flat = new Vector3(target.x - shoulder.x, 0f, target.z - shoulder.z);
            if (stretch <= 0f || flat.sqrMagnitude < 1e-4f) return Vector3.zero;
            return flat.normalized * Mathf.Min(stretch * TowPerMeter, vr ? TowMaxVr : TowMaxPc);
        }

        /// <summary>Lo que el anfitrión acepta: cuerpos cerca, mano cerca de la víctima y números válidos.</summary>
        public static bool Plausible(Vector3 grabberRoot, Vector3 victimRoot, Vector3 target) =>
            Vector3.Distance(grabberRoot, victimRoot) <= MaxBodies && Vector3.Distance(target, victimRoot) <= MaxTarget; // con NaN da false
    }
}

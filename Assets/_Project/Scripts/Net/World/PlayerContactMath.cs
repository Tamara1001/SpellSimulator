using UnityEngine;

namespace SpellSimulator.Net
{
    /// <summary>
    /// Lo puro del contacto entre jugadores en red (<see cref="NetContact"/>): si una mano de VR está adentro del cuerpo de otro jugador,
    /// cuánto empuja y cuánto lastima un manotazo o un objeto, y el enfriamiento por par de jugadores (para que un golpe no cuente dos veces).
    /// El cuerpo de un jugador es una cápsula vertical alrededor de la raíz de red (la raíz es el centro de la cápsula local, ver
    /// <c>PlayerMovement</c>). Con tests EditMode.
    /// </summary>
    public static class PlayerContactMath
    {
        /// <summary>Radio (m) de la cápsula de un jugador para el contacto.</summary>
        public const float BodyRadius = 0.32f;
        /// <summary>Media altura (m) de la cápsula: de la raíz a la coronilla y a los pies.</summary>
        public const float BodyHalfHeight = 0.95f;
        /// <summary>Velocidad (m/s) de la mano desde la que un contacto es un manotazo (por debajo es tocarse, sin efecto).</summary>
        public const float SlapMinSpeed = 1.6f;
        /// <summary>Velocidad (m/s) de la mano con el manotazo más fuerte (empuje y daño topean ahí).</summary>
        public const float SlapFullSpeed = 6f;
        /// <summary>Empuje (cambio de velocidad, m/s) del manotazo más fuerte.</summary>
        public const float SlapMaxPush = 5.5f;
        /// <summary>Daño del manotazo más fuerte en Libre (el de un manotazo flojo es 0).</summary>
        public const float SlapMaxDamage = 6f;
        /// <summary>Segundos mínimos entre dos golpes del mismo atacante al mismo jugador.</summary>
        public const float PairCooldown = 0.45f;
        /// <summary>Distancia máxima (m) entre las raíces para que el anfitrión acepte un manotazo (brazo + latencia).</summary>
        public const float SlapReach = 2.6f;
        /// <summary>Empuje máximo (m/s) de un objeto que golpea a un jugador.</summary>
        public const float ObjectMaxPush = 7f;
        /// <summary>
        /// fisica31: empuje por raíz del impulso (masa × velocidad). Con la cuenta real (impulso / 70 kg) un libro daba 0,14 m/s: nada. Así un
        /// libro hace trastabillar (1,3 m/s), una caja de 5 kg empuja (2,7) y una roca hace volar (tope).
        /// </summary>
        public const float ObjectPushPerRoot = 0.42f;
        /// <summary>Hacia arriba de más (sobre UpLift) en el empujón más fuerte: los flojos corren, los fuertes levantan.</summary>
        public const float StrongLift = 0.35f;
        /// <summary>Puñetazo de PC: velocidad de la mano parado, y tope sumando la carrera.</summary>
        public const float PunchSpeed = 4.2f, PunchMaxSpeed = 7f;
        /// <summary>Velocidad (m/s) mínima de un objeto para que empuje o lastime (rozarse con una caja quieta no cuenta).</summary>
        public const float ObjectMinSpeed = 2f;
        /// <summary>Un poco hacia arriba, así el empujón no lo frena el roce con el piso.</summary>
        public const float UpLift = 0.25f;

        /// <summary>Distancia de <paramref name="point"/> a la cápsula de un jugador con raíz en <paramref name="root"/> (negativa adentro).</summary>
        public static float CapsuleDistance(Vector3 point, Vector3 root)
        {
            float y = Mathf.Clamp(point.y, root.y - BodyHalfHeight + BodyRadius, root.y + BodyHalfHeight - BodyRadius);
            Vector3 axis = new Vector3(root.x, y, root.z);
            return Vector3.Distance(point, axis) - BodyRadius;
        }

        /// <summary>True si la mano está adentro (o rozando, <paramref name="margin"/>) del cuerpo del otro.</summary>
        public static bool HandTouches(Vector3 hand, Vector3 root, float margin) => CapsuleDistance(hand, root) <= margin;

        /// <summary>Fuerza del manotazo (0 = no es manotazo, 1 = el más fuerte) según la velocidad de la mano.</summary>
        public static float SlapStrength(float handSpeed)
        {
            if (handSpeed < SlapMinSpeed) return 0f;
            return Mathf.Clamp01((handSpeed - SlapMinSpeed) / (SlapFullSpeed - SlapMinSpeed)) * 0.75f + 0.25f;
        }

        /// <summary>
        /// Empuje (cambio de velocidad en mundo) de un manotazo: hacia donde iba la mano, sobre todo horizontal, con un poco hacia arriba.
        /// Cero si la mano iba muy despacio o hacia arriba/abajo nada más.
        /// </summary>
        public static Vector3 SlapPush(Vector3 handVelocity)
        {
            float strength = SlapStrength(handVelocity.magnitude);
            if (strength <= 0f) return Vector3.zero;
            return Direction(handVelocity, strength) * (strength * SlapMaxPush);
        }

        /// <summary>Daño de un manotazo en Libre (en Duelo usa <see cref="Combat.DamageModel.DuelImpactDamage"/> con la masa de un brazo).</summary>
        public static float SlapDamage(float handSpeed)
        {
            float strength = SlapStrength(handSpeed);
            return strength <= 0.25f ? 0f : (strength - 0.25f) / 0.75f * SlapMaxDamage;
        }

        /// <summary>Empuje de un objeto que golpea a un jugador: proporcional al impulso, con tope, en la dirección en que venía el objeto.</summary>
        public static Vector3 ObjectPush(Vector3 objectVelocity, float mass)
        {
            float speed = objectVelocity.magnitude;
            if (speed < ObjectMinSpeed) return Vector3.zero;
            float amount = Mathf.Min(Mathf.Sqrt(Mathf.Clamp(mass, 0.05f, 50f) * speed) * ObjectPushPerRoot, ObjectMaxPush);
            return Direction(objectVelocity, amount / ObjectMaxPush) * amount;
        }

        /// <summary>Dirección horizontal de <paramref name="v"/> con un poco hacia arriba (normalizada). Vertical pura: hacia arriba.</summary>
        public static Vector3 Direction(Vector3 v, float strength = 0f)
        {
            Vector3 flat = new Vector3(v.x, 0f, v.z);
            if (flat.sqrMagnitude < 1e-6f) return Vector3.up;
            return (flat.normalized + Vector3.up * (UpLift + StrongLift * Mathf.Clamp01(strength))).normalized;
        }

        /// <summary>
        /// PC: el rayo de la mira pega en el cuerpo (cilindro) de un jugador antes de <paramref name="max"/> m. <paramref name="along"/> es la
        /// distancia hasta donde entra.
        /// </summary>
        public static bool AimHits(Vector3 origin, Vector3 direction, Vector3 root, float max, out float along)
        {
            along = 0f;
            float ox = origin.x - root.x, oz = origin.z - root.z;
            float a = direction.x * direction.x + direction.z * direction.z;
            float c = ox * ox + oz * oz - BodyRadius * BodyRadius;
            float b = ox * direction.x + oz * direction.z;
            if (b >= 0f) return false; // le da la espalda (también encimados: si no, todo clic sería un empujón)
            if (c > 0f)
            {
                float disc = b * b - a * c;
                if (a < 1e-6f || disc < 0f) return false;
                along = (-b - Mathf.Sqrt(disc)) / a;
            }
            float y = origin.y + direction.y * along;
            return along <= max && Mathf.Abs(y - root.y) <= BodyHalfHeight;
        }

        /// <summary>True si ya pasó el enfriamiento del par desde el último golpe (<paramref name="last"/> &lt; 0 = nunca).</summary>
        public static bool PairReady(float last, float now) => last < 0f || now - last >= PairCooldown;

        /// <summary>Clave de un par (atacante, víctima) para el diccionario de enfriamientos.</summary>
        public static ulong PairKey(ulong attacker, ulong victim) => (attacker << 32) ^ (victim & 0xFFFFFFFFUL);

        /// <summary>Velocidad de un punto desde dos posiciones (suavizada exponencialmente). Cero si no pasó tiempo.</summary>
        public static Vector3 SmoothVelocity(Vector3 current, Vector3 previous, Vector3 now, float dt, float rate)
        {
            if (dt <= 0f) return current;
            Vector3 raw = (now - previous) / dt;
            return Vector3.Lerp(current, raw, 1f - Mathf.Exp(-rate * dt));
        }
    }
}

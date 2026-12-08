using UnityEngine;

namespace SpellSimulator.World.Companion
{
    /// <summary>
    /// Curvas de animación del Brushbuddy (decididas con Tamara, 2026-12-07): caminar como oruga (una joroba que viaja de la cola a
    /// la cabeza), quieto con vida (respira, mira alrededor y levanta la cabeza cuando lo ven) y mirarte (cabeza y cuello hacia la
    /// cara del jugador; si lo miran de cerca mueve la cola y da un saltito). Lógica pura (tests: BrushbuddyMotionTests); los
    /// ángulos van en grados y «arriba» es positivo (el rig aplica el signo de sus huesos).
    /// </summary>
    public static class BrushbuddyMotion
    {
        /// <summary>Desfase de la joroba entre huesos vecinos (radianes): ~7 huesos = una ola entera.</summary>
        public const float HumpStep = 0.9f;

        /// <summary>Respiración: amplitud (grados) y período (s).</summary>
        public const float BreathAngle = 1.4f, BreathPeriod = 3.2f;

        /// <summary>Mirar alrededor: cuánto tiempo sostiene cada mirada (s), cuánto tarda en girar (s) y el giro máximo (grados).</summary>
        public const float LookHold = 3.2f, LookTurn = 0.55f, LookRange = 50f;

        /// <summary>Mirarte: giro y cabeceo máximos de cabeza y cuello (grados; el cabeceo, hacia arriba y hacia abajo).</summary>
        public const float LookYawMax = 60f, LookPitchUp = 40f, LookPitchDown = 15f;

        /// <summary>«Te vio»: subida (s), cuánto se sostiene arriba (s) y cuándo terminó de bajar (s).</summary>
        public const float NoticeRise = 0.12f, NoticeHold = 0.35f, NoticeEnd = 1f;
        /// <summary>A qué distancia (m) cuenta que lo ven (si el jugador lo mira).</summary>
        public const float NoticeRange = 7f;

        /// <summary>Alegría: hay que mirarlo a menos de esto (m); dura <see cref="HappyTime"/> s y no se repite antes de <see cref="HappyCooldown"/> s.</summary>
        public const float HappyRange = 2.5f, HappyTime = 1.4f, HappyCooldown = 6f;
        /// <summary>Cola: amplitud (grados) y frecuencia (rad/s) del meneo.</summary>
        public const float WagAngle = 26f, WagSpeed = 24f;
        /// <summary>Saltito: arranca, dura (s) y alto (m). Es visual: el cuerpo físico no se despega (así no cuenta como volar).</summary>
        public const float HopStart = 0.15f, HopTime = 0.3f, HopHeight = 0.07f;

        /// <summary>
        /// Oruga: cabeceo local del hueso <paramref name="bone"/> (0 = cola). La pendiente de cada tramo es una onda que avanza hacia
        /// la cabeza al crecer <paramref name="phase"/>; el ángulo local es la diferencia con el tramo anterior (la cola queda en el piso).
        /// </summary>
        public static float CaterpillarPitch(float phase, int bone, float amplitude)
        {
            if (bone <= 0 || amplitude == 0f) return 0f;
            return amplitude * (Mathf.Sin(phase - bone * HumpStep) - Mathf.Sin(phase - (bone - 1) * HumpStep));
        }

        /// <summary>Pendiente (grados) del tramo <paramref name="bone"/> de la oruga: la suma de los cabeceos locales hasta él.</summary>
        public static float CaterpillarSlope(float phase, int bone, float amplitude)
        {
            float s = 0f;
            for (int i = 0; i <= bone; i++) s += CaterpillarPitch(phase, i, amplitude);
            return s;
        }

        /// <summary>Respiración: cabeceo de los huesos del medio (2 a 5) en el instante <paramref name="time"/>.</summary>
        public static float Breath(float time, int bone)
        {
            if (bone < 2 || bone > 5) return 0f;
            return BreathAngle * Mathf.Sin(time * (2f * Mathf.PI / BreathPeriod));
        }

        /// <summary>
        /// Mirar alrededor: giro de la cabeza (grados) en el instante <paramref name="time"/>. Sostiene una mirada <see cref="LookHold"/> s y
        /// gira suave a la siguiente; una de cada tres es al frente. Determinista (<paramref name="seed"/> distingue a cada Brushbuddy).
        /// </summary>
        public static float LookAroundYaw(float time, int seed)
        {
            if (time < 0f) time = 0f;
            int n = Mathf.FloorToInt(time / LookHold);
            float u = Mathf.Clamp01((time - n * LookHold) / LookTurn);
            return Mathf.Lerp(LookTarget(n - 1, seed), LookTarget(n, seed), u * u * (3f - 2f * u));
        }

        /// <summary>La mirada número <paramref name="n"/> (grados, entre ±<see cref="LookRange"/>).</summary>
        public static float LookTarget(int n, int seed)
        {
            if (((n % 3) + 3) % 3 == 0) return 0f;
            uint h = unchecked((uint)(n * 73856093) ^ (uint)(seed * 19349663));
            h ^= h >> 13;
            h = unchecked(h * 0x5bd1e995u);
            h ^= h >> 15;
            float r = (h & 0xFFFFu) / 65535f;   // 0..1
            float side = r < 0.5f ? -1f : 1f;
            return side * Mathf.Lerp(0.35f, 1f, Mathf.Abs(r - 0.5f) * 2f) * LookRange;   // nunca casi al frente: que se note
        }

        /// <summary>
        /// Mirarte: giro y cabeceo (grados, arriba positivo) hacia <paramref name="targetLocal"/> (la cara del jugador en el espacio de
        /// la raíz del Brushbuddy) desde la cabeza en <paramref name="headLocal"/>. Limitados a lo que el cuello puede doblar.
        /// </summary>
        public static Vector2 LookAngles(Vector3 targetLocal, Vector3 headLocal)
        {
            Vector3 d = targetLocal - headLocal;
            float flat = Mathf.Sqrt(d.x * d.x + d.z * d.z);
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Atan2(d.y, Mathf.Max(flat, 0.05f)) * Mathf.Rad2Deg;
            return new Vector2(Mathf.Clamp(yaw, -LookYawMax, LookYawMax), Mathf.Clamp(pitch, -LookPitchDown, LookPitchUp));
        }

        /// <summary>«Te vio»: cuánto levanta la cabeza de más (0 a 1) a <paramref name="sinceSeen"/> s de que el jugador lo miró.</summary>
        public static float Notice(float sinceSeen)
        {
            if (sinceSeen < 0f || sinceSeen >= NoticeEnd) return 0f;
            if (sinceSeen < NoticeRise) return sinceSeen / NoticeRise;
            if (sinceSeen < NoticeHold) return 1f;
            float u = (sinceSeen - NoticeHold) / (NoticeEnd - NoticeHold);
            return 1f - u * u * (3f - 2f * u);
        }

        /// <summary>¿Se alegra ahora? Quieto, el jugador lo mira de cerca y ya pasó el tiempo de espera.</summary>
        public static bool ShouldGetHappy(bool idle, bool playerLooking, float distanceToPlayer, float cooldownLeft) =>
            idle && playerLooking && distanceToPlayer <= HappyRange && cooldownLeft <= 0f;

        /// <summary>Intensidad de la alegría (0 a 1) a <paramref name="sinceHappy"/> s de empezar: sube y baja en <see cref="HappyTime"/> s.</summary>
        public static float Happy(float sinceHappy)
        {
            if (sinceHappy < 0f || sinceHappy >= HappyTime) return 0f;
            return Mathf.Sin(Mathf.PI * sinceHappy / HappyTime);
        }

        /// <summary>Meneo de la cola: giro (grados) de los huesos 0 a 2 con alegría <paramref name="happy"/>; la punta se mueve más.</summary>
        public static float Wag(float time, int bone, float happy)
        {
            if (bone > 2 || happy <= 0f) return 0f;
            float weight = 1f - bone * 0.3f;
            return happy * weight * WagAngle * Mathf.Sin(time * WagSpeed + bone * 0.8f);
        }

        /// <summary>Alto (m) del saltito a <paramref name="sinceHappy"/> s de alegrarse (visual: lo levanta el rig, no la física).</summary>
        public static float Hop(float sinceHappy)
        {
            float u = (sinceHappy - HopStart) / HopTime;
            if (u <= 0f || u >= 1f) return 0f;
            return HopHeight * Mathf.Sin(Mathf.PI * u);
        }
    }
}

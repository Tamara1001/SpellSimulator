using UnityEngine;

namespace SpellSimulator.World.Companion
{
    /// <summary>
    /// Curvas de animación del Brushbuddy (decididas con Tamara, 2026-12-07): caminar como oruga (una joroba que viaja de la cola a
    /// la cabeza), quieto con vida (respira, mira alrededor y levanta la cabeza cuando lo ven) y mirarte (cabeza y cuello hacia la
    /// cara del jugador; si lo miran de cerca mueve la cola y da un saltito). Reacciones (2026-12-08): susto, festejo, curiosidad y
    /// sacudida. Lógica pura (tests: BrushbuddyMotionTests y BrushbuddyReactionsTests); los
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

        // ---------------------------------------------------------------------------------------------------------------------------
        // Reacciones (brushbuddy2, aprobadas por Tamara 2026-12-08): se asusta con un hechizo que aparece cerca, festeja un sello
        // bien lanzado, se acerca curioso si te quedás quieta, se sacude con agua (Shake) y huye del fuego (Flee, con el susto al
        // arrancar). Todo visual salvo el reculón del susto y la marcha curiosa; nada aloca.
        // ---------------------------------------------------------------------------------------------------------------------------

        /// <summary>Un hechizo que aparece a menos de esto (m, en el plano) lo asusta.</summary>
        public const float StartleRange = 1.5f;
        /// <summary>Susto: subida (s), cuánto se sostiene (s) y cuándo terminó (s).</summary>
        public const float StartleRise = 0.06f, StartleHold = 0.3f, StartleEnd = 1.1f;
        /// <summary>Reculón (m/s) con el hechizo encima; el control de marcha lo frena enseguida (~25 cm hacia atrás).</summary>
        public const float StartleKick = 2.4f;
        /// <summary>Respingo del susto: alto (m) y duración (s), desde el instante del susto.</summary>
        public const float StartleHopHeight = 0.05f, StartleHopTime = 0.18f;
        /// <summary>Cuánto agacha la cabeza y el cuello en el susto (grados, en los 3 huesos delanteros).</summary>
        public const float StartleDuck = 14f;

        /// <summary>Festeja un sello bien lanzado si el jugador está a menos de esto (m).</summary>
        public const float CheerRange = 15f;
        /// <summary>Festejo: dos saltos, cada uno de <see cref="CelebrateHopTime"/> s, que arrancan en estos instantes (s); alto (m).</summary>
        public const float CelebrateHop1 = 0.1f, CelebrateHop2 = 0.55f, CelebrateHopTime = 0.32f, CelebrateHopHeight = 0.11f;

        /// <summary>El jugador cuenta como quieto por debajo de esta rapidez horizontal (m/s).</summary>
        public const float StillSpeed = 0.2f;
        /// <summary>Curiosidad: quieta hace más de esto (s), se acerca despacio hasta esta distancia (m), a esta velocidad (m/s), con este arranque (s).</summary>
        public const float CuriousAfter = 3f, CuriousStop = 0.9f, CuriousSpeed = 0.45f, CuriousRamp = 0.6f;
        /// <summary>Ladea la cabeza cuando está curioso: ángulo (grados) y período (s).</summary>
        public const float CuriousTiltAngle = 16f, CuriousTiltPeriod = 2.6f;

        /// <summary>Sacudida mojado: giro por hueso (grados), frecuencia (rad/s), desfase entre huesos (rad) y rebote del cuerpo (m).</summary>
        public const float ShakeAngle = 22f, ShakeSpeed = 28f, ShakeStep = 0.7f, ShakeBobHeight = 0.025f;
        /// <summary>
        /// Primer hueso que se sacude (brushbuddy-no20): Spine_6, cuyo pivote cae sobre las patitas traseras (en Spine_5). De ahí para
        /// adelante gira (cuello y cabeza, con las patitas delanteras); la cola y el lomo se quedan quietos.
        /// </summary>
        public const int ShakeFirstBone = 6;
        /// <summary>Sacudida: arranque (s) y cuánto dura (s, igual que el estado Shake del cerebro).</summary>
        public const float ShakeRise = 0.08f, ShakeTime = BrushbuddyBrain.ShakeTime;

        /// <summary>
        /// ¿Se asusta ahora? Apareció un hechizo más cerca que <see cref="StartleRange"/>: hay más hechizos cerca que en el tick anterior.
        /// En el aire no (lo mueve la física).
        /// </summary>
        public static bool ShouldStartle(int nearNow, int nearBefore, BuddyState state) =>
            nearNow > nearBefore && state != BuddyState.Airborne;

        /// <summary>Reculón (m/s) ante un hechizo a <paramref name="distance"/> m: el máximo encima, la mitad en el borde y 0 afuera.</summary>
        public static float StartleKickSpeed(float distance)
        {
            if (distance < 0f) distance = 0f;
            if (distance >= StartleRange) return 0f;
            return StartleKick * (1f - 0.5f * distance / StartleRange);
        }

        /// <summary>Intensidad del susto (0 a 1) a <paramref name="sinceStartle"/> s: sube de golpe, se sostiene y se le pasa.</summary>
        public static float Startle(float sinceStartle)
        {
            if (sinceStartle < 0f || sinceStartle >= StartleEnd) return 0f;
            if (sinceStartle < StartleRise) return sinceStartle / StartleRise;
            if (sinceStartle < StartleHold) return 1f;
            float u = (sinceStartle - StartleHold) / (StartleEnd - StartleHold);
            return 1f - u * u * (3f - 2f * u);
        }

        /// <summary>Respingo (m) a <paramref name="sinceStartle"/> s del susto (visual).</summary>
        public static float StartleHop(float sinceStartle)
        {
            float u = sinceStartle / StartleHopTime;
            if (u <= 0f || u >= 1f) return 0f;
            return StartleHopHeight * Mathf.Sin(Mathf.PI * u);
        }

        /// <summary>¿Festeja este hechizo? Se lanzó bien (válido y activo), el jugador está cerca y él está tranquilo (quieto o siguiéndolo).</summary>
        public static bool ShouldCheer(bool valid, bool active, float distanceToPlayer, BuddyState state) =>
            valid && active && distanceToPlayer <= CheerRange && (state == BuddyState.Idle || state == BuddyState.Follow);

        /// <summary>Festejo: alto (m) a <paramref name="sinceHappy"/> s; dos saltos más altos que el saltito de cuando lo mirás.</summary>
        public static float CelebrateHop(float sinceHappy)
        {
            float u = (sinceHappy - CelebrateHop1) / CelebrateHopTime;
            if (u > 0f && u < 1f) return CelebrateHopHeight * Mathf.Sin(Mathf.PI * u);
            u = (sinceHappy - CelebrateHop2) / CelebrateHopTime;
            if (u > 0f && u < 1f) return 0.8f * CelebrateHopHeight * Mathf.Sin(Mathf.PI * u);
            return 0f;
        }

        /// <summary>Segundos que lleva quieto el jugador: suma <paramref name="dt"/> si se mueve más lento que <see cref="StillSpeed"/>, si no vuelve a 0.</summary>
        public static float PlayerStill(float stillTime, float playerFlatSpeed, float dt) =>
            playerFlatSpeed < StillSpeed ? Mathf.Min(stillTime + dt, 999f) : 0f;

        /// <summary>Curiosidad (0 a 1) con el jugador quieto hace <paramref name="stillTime"/> s: arranca a los <see cref="CuriousAfter"/> s.</summary>
        public static float Curious(float stillTime) => Mathf.Clamp01((stillTime - CuriousAfter) / CuriousRamp);

        /// <summary>Marcha curiosa (m/s) hacia el jugador quieto, a <paramref name="distanceToPlayer"/> m: despacio y frena al llegar a <see cref="CuriousStop"/>.</summary>
        public static float CuriousWalk(float stillTime, float distanceToPlayer)
        {
            if (distanceToPlayer <= CuriousStop || float.IsInfinity(distanceToPlayer)) return 0f;
            float arrive = Mathf.Clamp01((distanceToPlayer - CuriousStop) / 0.3f);   // frena los últimos 30 cm
            return CuriousSpeed * Curious(stillTime) * arrive;
        }

        /// <summary>Ladeo de la cabeza (grados) curioso: va de un lado al otro despacio, con fuerza <paramref name="curious"/>.</summary>
        public static float CuriousTilt(float time, float curious)
        {
            if (curious <= 0f) return 0f;
            return Mathf.Min(curious, 1f) * CuriousTiltAngle * Mathf.Sin(time * (2f * Mathf.PI / CuriousTiltPeriod));
        }

        /// <summary>Fuerza de la sacudida (0 a 1) a <paramref name="sinceWet"/> s de mojarse: arranca rápido y se apaga en <see cref="ShakeTime"/> s.</summary>
        public static float ShakeEnvelope(float sinceWet)
        {
            if (sinceWet < 0f || sinceWet >= ShakeTime) return 0f;
            if (sinceWet < ShakeRise) return sinceWet / ShakeRise;
            float u = (sinceWet - ShakeRise) / (ShakeTime - ShakeRise);
            return (1f - u) * (1f - u);
        }

        /// <summary>
        /// Sacudida: giro (grados) del hueso <paramref name="bone"/> con fuerza <paramref name="envelope"/>. Un «no» con la cabecita: solo
        /// giran los huesos desde <see cref="ShakeFirstBone"/> (de las patitas traseras para adelante) y la cabeza va un poco atrasada
        /// (látigo). Antes giraba todo el cuerpo y la cola era la que más se movía: se veía anclado en la cola (brushbuddy-no20).
        /// </summary>
        public static float ShakeYaw(float time, int bone, float envelope)
        {
            if (envelope <= 0f || bone < ShakeFirstBone) return 0f;
            int k = bone - ShakeFirstBone;
            float weight = k == 0 ? 1f : 0.8f;
            return envelope * weight * ShakeAngle * Mathf.Sin(time * ShakeSpeed - k * ShakeStep);
        }

        /// <summary>Rebote del cuerpo al sacudirse (m, siempre hacia arriba).</summary>
        public static float ShakeBob(float time, float envelope) =>
            envelope <= 0f ? 0f : envelope * ShakeBobHeight * Mathf.Abs(Mathf.Sin(time * ShakeSpeed));
    }
}

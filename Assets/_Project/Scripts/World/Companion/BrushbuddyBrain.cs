using UnityEngine;

namespace SpellSimulator.World.Companion
{
    /// <summary>Qué está haciendo el Brushbuddy.</summary>
    public enum BuddyState
    {
        /// <summary>Quieto cerca del jugador, con la cabeza levantada mirándolo.</summary>
        Idle,
        /// <summary>Gatea hacia el jugador porque quedó lejos.</summary>
        Follow,
        /// <summary>Hay fuego cerca: corre en dirección contraria.</summary>
        Flee,
        /// <summary>El viento (o un golpe) lo levantó del piso: lo mueve la física.</summary>
        Airborne,
        /// <summary>Lo mojaron: se sacude un rato.</summary>
        Shake,
    }

    /// <summary>Lo que el Brushbuddy percibe en un instante (lo arma el componente; la decisión es pura).</summary>
    public struct BuddySenses
    {
        /// <summary>Distancia horizontal al jugador local (m). Infinito si no hay jugador.</summary>
        public float DistanceToPlayer;
        /// <summary>Hay fuego a menos de <see cref="BrushbuddyBrain.FleeRadius"/> (o de CalmRadius si ya está huyendo).</summary>
        public bool FireNear;
        /// <summary>Distancia horizontal al fuego más cercano (m).</summary>
        public float FireDistance;
        /// <summary>Lo tocó un hechizo de agua desde el último tick.</summary>
        public bool GotWet;
        /// <summary>Tiene las patas en el piso.</summary>
        public bool Grounded;
        /// <summary>Segundos seguidos sin tocar el piso.</summary>
        public float AirTime;
        /// <summary>Rapidez total del cuerpo (m/s).</summary>
        public float Speed;
    }

    /// <summary>
    /// Decisiones del Brushbuddy (mascota que sigue al jugador). Lógica pura y testeable: el componente
    /// <see cref="Brushbuddy"/> junta los sentidos, llama a <see cref="Next"/> y mueve el cuerpo.
    /// </summary>
    public static class BrushbuddyBrain
    {
        /// <summary>Si el jugador está más lejos que esto, lo sigue.</summary>
        public const float FollowStart = 4f;
        /// <summary>Deja de seguir al llegar a esta distancia.</summary>
        public const float FollowStop = 1.6f;
        /// <summary>Más lejos que esto, aparece detrás del jugador (KI-160: antes 25 m, se perdía de vista mucho antes).</summary>
        public const float TeleportDistance = 18f;
        /// <summary>Diferencia de altura con el jugador (m) que cuenta como otro piso: aparece detrás de él (la torre).</summary>
        public const float FloorGap = 2.5f;
        /// <summary>En el aire más que esto (s) es que se trabó o cayó por un hueco: vuelve aunque lo estén mirando.</summary>
        public const float LostAirTime = 6f;
        /// <summary>Más abajo que los pies del jugador que esto (m) es que se cayó del mundo: vuelve aunque lo estén mirando.</summary>
        public const float FallLimit = 8f;
        /// <summary>Fuego a menos de esto: huye.</summary>
        public const float FleeRadius = 4f;
        /// <summary>Sigue huyendo hasta que el fuego quede a más de esto.</summary>
        public const float CalmRadius = 6.5f;
        /// <summary>Tiempo mínimo huyendo (evita que titile entre huir y seguir).</summary>
        public const float MinFleeTime = 1.2f;
        /// <summary>Segundos en el aire para contar que salió volando (un saltito no cuenta).</summary>
        public const float AirborneAfter = 0.2f;
        /// <summary>Por debajo de esta rapidez, ya en el piso, se recompone.</summary>
        public const float LandedSpeed = 0.8f;
        /// <summary>Cuánto se sacude al mojarse.</summary>
        public const float ShakeTime = 1.3f;
        /// <summary>audio21: segundos despues de salir del agua en los que se sacude apenas pisa tierra firme.</summary>
        public const float DryOffWindow = 4f;
        /// <summary>
        /// Velocidades de marcha (m/s). Lejos corre (<see cref="DashSpeed"/>) para alcanzar al jugador, que camina a 4,2 m/s en PC
        /// y 2,6 en VR: con el tope viejo de 2,4 siempre quedaba atrás y reaparecía fuera de vista (KI-160, «desaparece al alejarme»).
        /// </summary>
        public const float FollowSpeed = 1.1f, CatchUpSpeed = 2.4f, DashSpeed = 5.2f, FleeSpeed = 2.8f;
        /// <summary>Distancia (m) desde la que ya corre a <see cref="DashSpeed"/>; entre FollowStart·2 y esta, acelera de a poco.</summary>
        public const float DashDistance = 14f;

        /// <summary>Próximo estado según el actual, cuánto lleva en él y lo que percibe.</summary>
        public static BuddyState Next(BuddyState current, float timeInState, in BuddySenses s)
        {
            // Volar le gana a todo: mientras está en el aire no decide nada.
            if (current == BuddyState.Airborne)
                return s.Grounded && s.Speed < LandedSpeed ? AfterLanding(s) : BuddyState.Airborne;
            if (!s.Grounded && s.AirTime >= AirborneAfter) return BuddyState.Airborne;

            if (current == BuddyState.Flee)
            {
                bool stillHot = s.FireNear && s.FireDistance < CalmRadius;
                if (stillHot || timeInState < MinFleeTime) return BuddyState.Flee;
                return AfterLanding(s);
            }
            if (s.FireNear && s.FireDistance < FleeRadius) return BuddyState.Flee;

            if (current == BuddyState.Shake && timeInState < ShakeTime) return BuddyState.Shake;
            if (s.GotWet) return BuddyState.Shake;

            if (current == BuddyState.Follow)
                return s.DistanceToPlayer > FollowStop ? BuddyState.Follow : BuddyState.Idle;
            return s.DistanceToPlayer > FollowStart ? BuddyState.Follow : BuddyState.Idle;
        }

        private static BuddyState AfterLanding(in BuddySenses s) =>
            s.DistanceToPlayer > FollowStart ? BuddyState.Follow : BuddyState.Idle;

        /// <summary>Velocidad de marcha para un estado y distancia al jugador (0 = quieto).</summary>
        public static float SpeedFor(BuddyState state, float distanceToPlayer)
        {
            switch (state)
            {
                case BuddyState.Flee: return FleeSpeed;
                case BuddyState.Follow:
                    float near = FollowStart * 2f;
                    if (distanceToPlayer <= near) return FollowSpeed;
                    return Mathf.Lerp(CatchUpSpeed, DashSpeed, Mathf.InverseLerp(near, DashDistance, distanceToPlayer));
                default: return 0f;
            }
        }

        /// <summary>
        /// True si conviene reaparecer junto al jugador. Sin que lo vea: muy lejos, trabado o en otro piso (más de
        /// <see cref="FloorGap"/> de altura). Aunque lo vea: perdido en el aire más de <see cref="LostAirTime"/> s o caído más de
        /// <see cref="FallLimit"/> m bajo sus pies. En el aire (viento) no reaparece por lejos ni por trabado: lo mueve la física.
        /// <paramref name="heightAbovePlayer"/> = altura del Brushbuddy menos la de los pies del jugador.
        /// </summary>
        public static bool ShouldTeleport(float distanceToPlayer, float heightAbovePlayer, float stuckSeconds, float airSeconds,
                                          bool airborne, bool playerLooking)
        {
            if (airSeconds > LostAirTime || heightAbovePlayer < -FallLimit) return true;
            if (playerLooking || airborne) return false;
            return distanceToPlayer > TeleportDistance || stuckSeconds > 3f || Mathf.Abs(heightAbovePlayer) > FloorGap;
        }

        /// <summary>Lugares donde probar a reaparecer, en orden: detrás, detrás a los lados, a los lados y más cerca.</summary>
        public static readonly Vector2[] RespawnOffsets =
        {
            // (x = derecha, y = adelante) respecto de la mirada del jugador, en metros.
            new Vector2(0f, -2.5f), new Vector2(-1.6f, -1.9f), new Vector2(1.6f, -1.9f),
            new Vector2(-2.2f, 0f), new Vector2(2.2f, 0f), new Vector2(0f, -1.2f), new Vector2(0f, 1.2f),
        };

        /// <summary>Punto del candidato <paramref name="index"/> de <see cref="RespawnOffsets"/> alrededor del jugador (a la altura de sus pies).</summary>
        public static Vector3 RespawnCandidate(Vector3 playerFeet, Vector3 playerForward, int index)
        {
            playerForward.y = 0f;
            playerForward = playerForward.sqrMagnitude < 1e-6f ? Vector3.forward : playerForward.normalized;
            Vector3 right = new Vector3(playerForward.z, 0f, -playerForward.x);
            Vector2 o = RespawnOffsets[index];
            return playerFeet + right * o.x + playerForward * o.y;
        }

        /// <summary>
        /// Dirección horizontal (normalizada) para alejarse de varios fuegos: suma de empujes que pesan más cuanto
        /// más cerca está cada uno. Si no hay fuegos, o se anulan, devuelve <paramref name="fallback"/> aplanado.
        /// </summary>
        public static Vector3 FleeDirection(Vector3 self, Vector3[] fires, int count, Vector3 fallback)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                Vector3 d = self - fires[i];
                d.y = 0f;
                float sq = Mathf.Max(d.sqrMagnitude, 0.04f);
                sum += d / sq;
            }
            if (sum.sqrMagnitude < 1e-6f)
            {
                fallback.y = 0f;
                return fallback.sqrMagnitude > 1e-6f ? fallback.normalized : Vector3.forward;
            }
            return sum.normalized;
        }

        /// <summary>Punto a <paramref name="distance"/> m detrás del jugador (fuera de su vista), a la altura de sus pies.</summary>
        public static Vector3 BehindPlayer(Vector3 playerFeet, Vector3 playerForward, float distance = 2.5f)
        {
            playerForward.y = 0f;
            if (playerForward.sqrMagnitude < 1e-6f) playerForward = Vector3.forward;
            return playerFeet - playerForward.normalized * distance;
        }

        /// <summary>
        /// Ondulación al gatear: ángulo (grados) del hueso <paramref name="bone"/> de la columna (0 = cola) en la fase
        /// <paramref name="phase"/> (radianes). La onda viaja de la cabeza a la cola; amplitud 0 = recto.
        /// </summary>
        public static float CrawlAngle(float phase, int bone, float amplitude) =>
            amplitude * Mathf.Sin(phase + bone * 0.9f);
    }
}

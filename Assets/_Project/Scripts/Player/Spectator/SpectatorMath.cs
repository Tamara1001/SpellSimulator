using UnityEngine;

namespace SpellSimulator.Player.Spectator
{
    /// <summary>Tipos de toma de la camara de espectador (para grabar el multijugador desde afuera).</summary>
    public enum SpectatorShot { Free, ThirdPerson, FirstPerson, Group, Aerial, Point }

    /// <summary>
    /// Cuentas puras de la camara de espectador: encuadres, suavizado y la eleccion del director automatico.
    /// Sin MonoBehaviour ni estado: la usa <see cref="SpectatorCamera"/> y la prueban los tests EditMode.
    /// </summary>
    public static class SpectatorMath
    {
        /// <summary>Margen alrededor del grupo al encuadrarlo (m): que nadie quede cortado en el borde.</summary>
        public const float GroupMargin = 2.5f;
        /// <summary>Distancia minima de la toma de grupo (m): con un solo jugador no se pega a la cara.</summary>
        public const float GroupMinDistance = 7f;
        /// <summary>La toma aerea mira desde mas arriba y mas lejos que la de grupo.</summary>
        public const float AerialPitch = 58f, AerialDistanceScale = 1.7f, AerialMinHeight = 22f;
        /// <summary>Pausa del director para no volver enseguida al mismo jugador (s).</summary>
        public const float RecentPenaltySeconds = 12f;

        /// <summary>Factor de suavizado exponencial independiente del cuadro: 1 - e^(-k*dt).</summary>
        public static float DampFactor(float sharpness, float dt) => sharpness <= 0f ? 1f : 1f - Mathf.Exp(-sharpness * Mathf.Max(0f, dt));

        /// <summary>Curva suave de transicion (0..1 → 0..1), con arranque y llegada lentos.</summary>
        public static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t * (t * (t * 6f - 15f) + 10f);
        }

        /// <summary>Direccion desde el objetivo hacia la camara para un giro y una inclinacion (grados; inclinacion positiva = desde arriba).</summary>
        public static Vector3 OrbitDirection(float yawDeg, float pitchDeg)
        {
            Quaternion q = Quaternion.Euler(pitchDeg, yawDeg, 0f);
            return q * Vector3.back;
        }

        /// <summary>
        /// Centro y radio del grupo (el radio incluye el margen). Con 0 puntos devuelve false y no toca las salidas.
        /// </summary>
        public static bool GroupBounds(Vector3[] points, int count, out Vector3 center, out float radius)
        {
            center = Vector3.zero;
            radius = 0f;
            if (points == null || count <= 0) return false;
            count = Mathf.Min(count, points.Length);
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < count; i++) sum += points[i];
            center = sum / count;
            float max = 0f;
            for (int i = 0; i < count; i++) max = Mathf.Max(max, (points[i] - center).magnitude);
            radius = max + GroupMargin;
            return true;
        }

        /// <summary>
        /// Distancia a la que una esfera de <paramref name="radius"/> entra entera en una camara de <paramref name="verticalFovDeg"/>
        /// y <paramref name="aspect"/> (se usa el angulo mas cerrado de los dos).
        /// </summary>
        public static float FitDistance(float radius, float verticalFovDeg, float aspect)
        {
            float halfV = Mathf.Clamp(verticalFovDeg, 10f, 150f) * 0.5f * Mathf.Deg2Rad;
            float halfH = Mathf.Atan(Mathf.Tan(halfV) * Mathf.Max(0.1f, aspect));
            float half = Mathf.Min(halfV, halfH);
            return radius / Mathf.Sin(half);
        }

        /// <summary>Pose de la toma de grupo: mira al centro desde la distancia que hace entrar a todos.</summary>
        public static void GroupPose(Vector3 center, float radius, float verticalFovDeg, float aspect, float yawDeg, float pitchDeg,
            float distanceScale, out Vector3 position, out Quaternion rotation)
        {
            float d = Mathf.Max(GroupMinDistance, FitDistance(radius, verticalFovDeg, aspect)) * Mathf.Max(0.2f, distanceScale);
            position = center + OrbitDirection(yawDeg, pitchDeg) * d;
            rotation = LookRotation(position, center);
        }

        /// <summary>Pose aerea: como la de grupo pero empinada, mas lejos y nunca por debajo de <see cref="AerialMinHeight"/> sobre el centro.</summary>
        public static void AerialPose(Vector3 center, float radius, float verticalFovDeg, float aspect, float yawDeg, out Vector3 position, out Quaternion rotation)
        {
            GroupPose(center, radius, verticalFovDeg, aspect, yawDeg, AerialPitch, AerialDistanceScale, out position, out rotation);
            if (position.y < center.y + AerialMinHeight)
            {
                position.y = center.y + AerialMinHeight;
                rotation = LookRotation(position, center);
            }
        }

        /// <summary>
        /// Tercera persona: detras del jugador (segun su giro <paramref name="bodyYawDeg"/> mas el giro extra del mouse), a
        /// <paramref name="distance"/> y mirando un poco por encima de su cabeza.
        /// </summary>
        public static void ThirdPersonPose(Vector3 head, float bodyYawDeg, float orbitYawDeg, float pitchDeg, float distance,
            out Vector3 position, out Quaternion rotation)
        {
            Vector3 look = head + Vector3.up * 0.25f;
            position = look + OrbitDirection(bodyYawDeg + orbitYawDeg, pitchDeg) * Mathf.Max(0.5f, distance);
            rotation = LookRotation(position, look);
        }

        /// <summary>Rotacion que mira de <paramref name="from"/> a <paramref name="to"/> (si coinciden, hacia adelante).</summary>
        public static Quaternion LookRotation(Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from;
            if (dir.sqrMagnitude < 1e-6f) return Quaternion.identity;
            return Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        /// <summary>
        /// Puntaje del director para un jugador: actividad (movimiento y hechizos recientes) menos una penalidad si se lo mostro
        /// hace poco. <paramref name="sinceShown"/> en segundos (negativo = nunca).
        /// </summary>
        public static float DirectorScore(float activity, float sinceShown)
        {
            float penalty = sinceShown >= 0f && sinceShown < RecentPenaltySeconds ? (1f - sinceShown / RecentPenaltySeconds) * 3f : 0f;
            return activity - penalty;
        }

        /// <summary>Indice del jugador con mejor puntaje del director (-1 si no hay ninguno).</summary>
        public static int PickPlayer(float[] activity, float[] sinceShown, int count)
        {
            int best = -1;
            float bestScore = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
            {
                float s = DirectorScore(activity[i], sinceShown[i]);
                if (s > bestScore) { bestScore = s; best = i; }
            }
            return best;
        }

        /// <summary>
        /// Tipo de toma del director para un valor 0..1 (azar) y la cantidad de jugadores y puntos guardados.
        /// Reparto: tercera persona 45 %, grupo 20 %, aerea 15 %, primera persona 10 %, punto guardado 10 % (si hay; si no, grupo).
        /// Con un solo jugador no hay toma de grupo: pasa a tercera persona.
        /// </summary>
        public static SpectatorShot DirectorShot(float roll, int players, int points)
        {
            if (players <= 0) return points > 0 ? SpectatorShot.Point : SpectatorShot.Free;
            SpectatorShot shot;
            if (roll < 0.45f) shot = SpectatorShot.ThirdPerson;
            else if (roll < 0.65f) shot = SpectatorShot.Group;
            else if (roll < 0.80f) shot = SpectatorShot.Aerial;
            else if (roll < 0.90f) shot = SpectatorShot.FirstPerson;
            else shot = points > 0 ? SpectatorShot.Point : SpectatorShot.Group;
            if (shot == SpectatorShot.Group && players == 1) shot = SpectatorShot.ThirdPerson;
            return shot;
        }

        /// <summary>Duracion de una toma del director (s): las de primera persona son mas cortas para no marear.</summary>
        public static float DirectorShotSeconds(SpectatorShot shot, float roll) =>
            shot == SpectatorShot.FirstPerson ? Mathf.Lerp(3.5f, 5f, roll) : Mathf.Lerp(6f, 10f, roll);

        /// <summary>Toma siguiente al ciclar con Tab (con <paramref name="step"/> = +1 o -1).</summary>
        public static SpectatorShot Cycle(SpectatorShot shot, int step)
        {
            const int n = 6;
            int i = ((int)shot + step) % n;
            if (i < 0) i += n;
            return (SpectatorShot)i;
        }

        /// <summary>Nombre en español de la toma (para el cartelito del espectador).</summary>
        public static string ShotName(SpectatorShot shot)
        {
            switch (shot)
            {
                case SpectatorShot.Free: return "Vuelo libre";
                case SpectatorShot.ThirdPerson: return "Tercera persona";
                case SpectatorShot.FirstPerson: return "Primera persona";
                case SpectatorShot.Group: return "Grupo";
                case SpectatorShot.Aerial: return "Aérea";
                default: return "Punto guardado";
            }
        }
    }
}

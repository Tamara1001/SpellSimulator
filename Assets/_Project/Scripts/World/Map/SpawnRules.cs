using UnityEngine;

namespace SpellSimulator.World.Map
{
    /// <summary>
    /// Donde aparece el jugador (Docs/MAPA_FLUJO_PLAN.md, D19, D20 y D23). Logica pura: solo depende de <see cref="ValleyShape"/>.
    /// - Primer spawn (tutorial): la terraza de la torre, mirando al sur (el nexo y el anillo de campos).
    /// - Nexo: el cruce de caminos al pie de la loma (<see cref="ValleyShape.Spawn"/>). Ahi se reaparece y ahi esta el tablero
    ///   con el mapa; tambien es donde se aparece si se saltea el tutorial.
    /// </summary>
    public static class SpawnRules
    {
        /// <summary>Altura del piso de la terraza sobre el pie de la torre. Igual a TowerBuilder.TerraceY (lo fija un test).</summary>
        public const float TerraceHeight = 15f;

        /// <summary>Altura del pivote del jugador sobre el piso al ubicarlo (la misma que usa MapBuilder).</summary>
        public const float BodyLift = 1.7f;

        /// <summary>Por debajo de esta altura el jugador se cayo del mundo y vuelve al nexo (igual que Respawnable).</summary>
        public const float FallHeight = -8f;

        /// <summary>
        /// Punto de la terraza donde arranca el tutorial, relativo al centro de la torre (XZ). terraza18 (Tamara, 2026-12-08): justo pasado el
        /// final del hueco de la escalera (61 grados), donde la terraza tiene todo el ancho: r = 5,8 m a 50 grados, a ~1,1 m del fin de la
        /// baranda del hueco y ~1,5 m de los postes de 36 y 72. Antes estaba en el balcon angosto, al norte (r 6,6 a 90 grados), entre un
        /// poste y la baranda. Se mira hacia la viga (rumbo 160), por donde sigue el recorrido en sentido horario.
        /// </summary>
        public static readonly Vector2 TerraceOffset = new Vector2(3.728f, 4.443f);

        /// <summary>Rumbo (grados, 0 = norte, 90 = este) con el que se aparece en la terraza y en el nexo.</summary>
        public const float TerraceYaw = 160f, NexusYaw = 45f;

        /// <summary>Tablero del mapa: al noreste del nexo, entre el camino a la torre y el camino al laboratorio.</summary>
        public static readonly Vector2 MapBoard = new Vector2(3.6f, -2.4f);

        public static Vector3 Nexus =>
            new Vector3(ValleyShape.Spawn.x, ValleyShape.Height(ValleyShape.Spawn.x, ValleyShape.Spawn.y) + BodyLift, ValleyShape.Spawn.y);

        public static Vector3 Terrace
        {
            get
            {
                Vector2 tower = ValleyShape.TowerCenter;
                float floor = ValleyShape.Height(tower.x, tower.y) + TerraceHeight;
                return new Vector3(tower.x + TerraceOffset.x, floor + BodyLift, tower.y + TerraceOffset.y);
            }
        }

        /// <summary>mpbarrido25: separación (m) entre jugadores que aparecen en el nexo (en red caían todos en el mismo punto, uno dentro del otro).</summary>
        public const float NexusSpread = 1.2f;

        /// <summary>
        /// mpbarrido25: corrimiento horizontal (x, z) del lugar de aparición de un jugador de la sala: el anfitrión (0) en el centro y los demás en
        /// ronda alrededor (72° entre uno y otro). Sin red, cero.
        /// </summary>
        public static Vector2 SpreadOffset(int ownerId)
        {
            if (ownerId <= 0) return Vector2.zero;
            float angle = ((ownerId - 1) * 72f + 30f) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * NexusSpread;
        }

        /// <summary>mpbarrido25: el nexo para un jugador de la sala (corrido según su id, a la altura del terreno de ese punto).</summary>
        public static Vector3 NexusFor(int ownerId)
        {
            Vector2 spot = ValleyShape.Spawn + SpreadOffset(ownerId);
            return new Vector3(spot.x, ValleyShape.Height(spot.x, spot.y) + BodyLift, spot.y);
        }

        /// <summary>Posicion y rumbo al empezar una partida: la terraza (tutorial) o el nexo (tutorial salteado).</summary>
        public static Vector3 Start(bool skipTutorial, out float yaw)
        {
            yaw = skipTutorial ? NexusYaw : TerraceYaw;
            return skipTutorial ? Nexus : Terrace;
        }

        /// <summary>
        /// KI-190: segundos tras empezar el tutorial en los que se vigila que el jugador siga en la terraza, y cuanto (m) por debajo
        /// del piso de la aparicion tienen que quedar los pies para dar por hecho que se cayo del balcon.
        /// </summary>
        public const float SpawnGuardSeconds = 4f, SpawnGuardDrop = 1f;

        /// <summary>True si, recien aparecido en <paramref name="spawnY"/> (pivote), los pies (<paramref name="feetY"/>) cayeron por debajo del piso (KI-190).</summary>
        public static bool FellFromSpawn(float spawnY, float feetY) => feetY < spawnY - BodyLift - SpawnGuardDrop;

        /// <summary>True si el jugador se cayo del mundo y hay que devolverlo al nexo.</summary>
        public static bool FellOut(float y) => y < FallHeight;
    }
}

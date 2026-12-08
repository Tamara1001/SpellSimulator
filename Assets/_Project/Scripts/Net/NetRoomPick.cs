using System;

namespace SpellSimulator.Net
{
    /// <summary>
    /// Reglas puras del buscador de salas (<see cref="NetSession.QueryRoomsAsync"/>): qué salas se listan, en qué orden y cómo se
    /// llaman. Nunca se entra a una sala sola: el jugador elige de la lista o escribe el código (Tamara, 2026-12-08).
    /// </summary>
    public static class NetRoomPick
    {
        public const int MaxNameLength = 30;

        /// <summary>True si se puede entrar a la sala desde la lista (con lugar, no cerrada y sin clave).</summary>
        public static bool Joinable(bool locked, bool hasPassword, int availableSlots) => !locked && !hasPassword && availableSlots > 0;

        /// <summary>True si la candidata va antes que la otra en la lista (la más nueva primero; sin otra, la candidata).</summary>
        public static bool Better(DateTime candidateCreated, bool hasBest, DateTime bestCreated) => !hasBest || candidateCreated > bestCreated;

        /// <summary>Nombre de la sala que crea un jugador: «Sala de &lt;nombre&gt;» (el servicio pide un nombre corto).</summary>
        public static string RoomName(string playerName)
        {
            string who = string.IsNullOrWhiteSpace(playerName) ? "Mago" : playerName.Trim();
            string name = "Sala de " + who;
            return name.Length > MaxNameLength ? name.Substring(0, MaxNameLength) : name;
        }

        /// <summary>Texto del botón de una sala en el buscador: «Sala de Ana · 1/4».</summary>
        public static string Label(string roomName, int players, int maxPlayers)
        {
            string name = string.IsNullOrWhiteSpace(roomName) ? "Sala sin nombre" : roomName.Trim();
            return name + " · " + Math.Max(0, players) + "/" + Math.Max(1, maxPlayers);
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Core
{
    /// <summary>Un jugador de la sala, para la lista del HUD (PC) y la página «Jugadores» del grimorio (VR y PC).</summary>
    public struct PlayerRosterEntry
    {
        public int OwnerId;
        public string Name;
        public bool IsHost, IsLocal, IsVr;
        /// <summary>Vida en porcentaje (0..100), o -1 si todavía no llegó.</summary>
        public int HealthPercent;
        public int Faints;
    }

    /// <summary>
    /// Lista de jugadores de la partida en red. La llena la red (<c>NetPlayer</c> registra <see cref="Provider"/>); la leen el HUD y el
    /// grimorio sin depender del módulo de red. Sin partida, <see cref="Available"/> es false.
    /// </summary>
    public static class PlayerRoster
    {
        /// <summary>Agrega los jugadores conectados a la lista que recibe (sin ordenar).</summary>
        public static Action<List<PlayerRosterEntry>> Provider;

        public static bool Available => Provider != null;

        /// <summary>Vacía la lista y la llena con los jugadores, ordenados (<see cref="PlayerListMath.Sort"/>).</summary>
        public static void Fill(List<PlayerRosterEntry> into)
        {
            into.Clear();
            Provider?.Invoke(into);
            PlayerListMath.Sort(into);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Provider = null;
    }
}

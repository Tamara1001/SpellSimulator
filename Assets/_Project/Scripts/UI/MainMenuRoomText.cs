namespace SpellSimulator.UI
{
    /// <summary>
    /// Textos de las salas en el libro de Multijugador (MainMenu.Net): el nombre del anfitrion, su inicial y cuantos magos hay.
    /// Las salas se crean con el nombre «Sala de &lt;anfitrion&gt;» (NetRoomPick.RoomName); la lista muestra solo el anfitrion,
    /// nunca el codigo (Tamara, 2026-12-08).
    /// </summary>
    public static class MainMenuRoomText
    {
        private const string Prefix = "Sala de ";
        public const string Unnamed = "Sala sin nombre";

        /// <summary>Nombre del anfitrion: «Sala de Al» → «Al». Si la sala no sigue el formato, el nombre entero.</summary>
        public static string HostOf(string roomName)
        {
            if (string.IsNullOrWhiteSpace(roomName)) return Unnamed;
            string name = roomName.Trim();
            if (name.Length > Prefix.Length && name.StartsWith(Prefix, System.StringComparison.OrdinalIgnoreCase))
            {
                string host = name.Substring(Prefix.Length).Trim();
                if (host.Length > 0) return host;
            }
            return name;
        }

        /// <summary>Inicial del anfitrion para el medallon de la sala (en mayuscula; «?» si no hay nombre).</summary>
        public static string Initial(string host)
        {
            if (string.IsNullOrWhiteSpace(host) || host == Unnamed) return "?";
            return char.ToUpperInvariant(host.Trim()[0]).ToString();
        }

        /// <summary>Cuantos hay: «1/4».</summary>
        public static string Count(int players, int maxPlayers)
        {
            int max = maxPlayers < 1 ? 1 : maxPlayers;
            int n = players < 0 ? 0 : players > max ? max : players;
            return n + "/" + max;
        }

        /// <summary>Rotulo debajo de la cuenta: «mago» o «magos» segun cuantos hay.</summary>
        public static string CountNoun(int players) => players == 1 ? "mago" : "magos";

        /// <summary>Titulo de la pagina «Unirse» segun lo que devolvio la busqueda (-1: todavia buscando; null error: fallo).</summary>
        public static string ListTitle(int count, bool searching, string error)
        {
            if (searching) return "Buscando salas…";
            if (error != null) return "No se pudo buscar salas: " + error;
            if (count <= 0) return "No hay salas abiertas por ahora.";
            return count == 1 ? "Hay 1 sala abierta" : "Hay " + count + " salas abiertas";
        }
    }
}

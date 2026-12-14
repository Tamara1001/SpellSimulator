using System;
using System.Text;

namespace SpellSimulator.Net
{
    /// <summary>
    /// Reglas puras de la conexión (red25): el saludo que manda cada jugador al conectarse (versión de red, build, plataforma, cuenta y
    /// nombre), si el anfitrión lo acepta y cómo explicar en palabras por qué se cortó o no se pudo entrar. Sin Unity: se prueba en EditMode.
    /// </summary>
    public static class NetLinkMath
    {
        /// <summary>
        /// Versión del protocolo de red. <b>Subirla a mano</b> cada vez que cambian los <c>NetworkVariable</c>, los RPC o los structs que
        /// viajan (p. ej. opt-faseB-red2 cambió los de <c>NetPlayer</c>): así una build vieja recibe «versión distinta» en vez de
        /// desconectarse sin motivo a los pocos segundos.
        /// </summary>
        public const ushort ProtocolVersion = 2;

        /// <summary>Propiedad pública de la sala (Multiplayer Services) con la versión de red del anfitrión: el buscador marca «otra versión».</summary>
        public const string RoomProtocolKey = "proto";

        /// <summary>
        /// True si una sala del buscador se puede unir sin chocar de versión: su propiedad <see cref="RoomProtocolKey"/> es igual a la nuestra.
        /// Una sala sin la propiedad (de una build anterior a este aviso) cuenta como otra versión.
        /// </summary>
        public static bool RoomSameVersion(string roomProtocol, ushort own)
            => ushort.TryParse(roomProtocol, out ushort p) && p == own;

        /// <summary>El aviso que ve el que no puede entrar (o al que el anfitrión rechaza) por tener otra versión de red.</summary>
        public static string VersionMismatchMessage(string hostVersion, string clientVersion)
            => "La sala usa otra versión del juego (anfitrión " + hostVersion + ", vos " + clientVersion + "). Actualicen los dos a la misma build.";

        private static string VersionLabel(in Hello h) => "v" + h.Protocol + (string.IsNullOrEmpty(h.Build) ? "" : " · build " + h.Build);

        /// <summary>Relay corta a un jugador que no manda nada durante ~10 s: una pausa del visor más larga casi seguro lo desconectó.</summary>
        public const float RelayIdleSeconds = 10f;
        /// <summary>Un corte sin motivo a menos de esto de conectar suele ser versión distinta o un error al aparecer el avatar.</summary>
        public const float EarlyDropSeconds = 5f;
        /// <summary>Una pausa de hace menos de esto se toma como causa del corte.</summary>
        public const float RecentPauseSeconds = 90f;
        /// <summary>Un hueco entre cuadros de al menos esto se anota como congelamiento (red25b): pausa, pestaña oculta o tirón.</summary>
        public const float FreezeSeconds = 2f;

        /// <summary>red31: canal con Relay. El navegador solo entiende WebSocket; PC y Quest van por UDP cifrado salvo que se fuerce.</summary>
        public static bool PrefersWebSockets(bool browser, bool forced) => browser || forced;

        /// <summary>
        /// ¿Reintentar por WebSocket? Solo tras el primer intento por UDP, si lo que falló fue la conexión (no un código malo) y el anfitrión
        /// no mandó un motivo de rechazo: insistir con otra versión del juego daría lo mismo.
        /// </summary>
        public static bool RetryWithWebSockets(int attempt, bool usedWebSockets, bool connectionFailed, string hostReason)
            => attempt == 0 && !usedWebSockets && connectionFailed && string.IsNullOrEmpty(hostReason);

        private const char Sep = '|';
        private const int MaxField = 40;

        /// <summary>Lo que manda cada jugador al conectarse (NGO <c>ConnectionData</c>).</summary>
        public readonly struct Hello
        {
            public readonly ushort Protocol;
            public readonly string Build, Platform, PlayerId, Name;
            public Hello(ushort protocol, string build, string platform, string playerId, string name)
            {
                Protocol = protocol; Build = build ?? ""; Platform = platform ?? ""; PlayerId = playerId ?? ""; Name = name ?? "";
            }
            public string Describe() => (string.IsNullOrEmpty(Name) ? "?" : Name) + " (" + Platform + ", build " + Build + ", red v" + Protocol + ")";
        }

        private static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace(Sep, '/');
            return s.Length > MaxField ? s.Substring(0, MaxField) : s;
        }

        public static byte[] Encode(in Hello h)
        {
            string text = "SS" + h.Protocol + Sep + Clean(h.Build) + Sep + Clean(h.Platform) + Sep + Clean(h.PlayerId) + Sep + Clean(h.Name);
            return Encoding.UTF8.GetBytes(text);
        }

        /// <summary>False si no es un saludo de SpellSimulator (build vieja sin saludo, o datos rotos).</summary>
        public static bool TryDecode(byte[] payload, out Hello hello)
        {
            hello = default;
            if (payload == null || payload.Length < 3 || payload.Length > 512) return false;
            string text;
            try { text = Encoding.UTF8.GetString(payload); } catch (ArgumentException) { return false; }
            if (!text.StartsWith("SS", StringComparison.Ordinal)) return false;
            string[] parts = text.Substring(2).Split(Sep);
            if (parts.Length != 5 || !ushort.TryParse(parts[0], out ushort protocol)) return false;
            hello = new Hello(protocol, parts[1], parts[2], parts[3], parts[4]);
            return true;
        }

        /// <summary>
        /// Null si el anfitrión acepta al jugador; si no, el motivo que ve el que intentó entrar. Solo rechaza por versión de red distinta
        /// (o saludo ilegible): una build distinta con la misma versión de red se deja pasar y se anota.
        /// </summary>
        public static string RejectReason(in Hello host, bool decoded, in Hello client)
        {
            if (!decoded)
                return VersionMismatchMessage(VersionLabel(host), "una build anterior, sin saludo de red");
            if (client.Protocol != host.Protocol)
                return VersionMismatchMessage(VersionLabel(host), VersionLabel(client));
            return null;
        }

        /// <summary>True si el jugador que entra tiene la misma cuenta que uno que ya está: es él mismo reconectándose (el viejo es un fantasma).</summary>
        public static bool SameAccount(string connectedPlayerId, string incomingPlayerId)
            => !string.IsNullOrEmpty(incomingPlayerId) && string.Equals(connectedPlayerId, incomingPlayerId, StringComparison.Ordinal);

        /// <summary>
        /// Explicación para la persona de un corte de la conexión propia. <paramref name="reason"/> es el motivo de Netcode (puede venir vacío);
        /// <paramref name="pauseSeconds"/> la última pausa de la app y <paramref name="sincePause"/> cuánto hace que terminó (negativo: nunca).
        /// </summary>
        public static string DescribeDrop(string reason, double secondsConnected, double pauseSeconds, double sincePause, bool host)
        {
            bool paused = sincePause >= 0 && sincePause <= RecentPauseSeconds && pauseSeconds >= 2;
            if (paused && pauseSeconds >= RelayIdleSeconds * 0.8)
                return "El juego estuvo en pausa o congelado " + pauseSeconds.ToString("0") + " s (visor sacado, menú del sistema o pestaña del navegador oculta): Relay corta a los ~10 s sin datos."
                    + (host ? " Al ser el anfitrión, la sala se cerró para todos." : "");
            bool noReason = string.IsNullOrEmpty(reason);
            if (!noReason && reason.IndexOf("versión", StringComparison.OrdinalIgnoreCase) >= 0) return reason;
            if (noReason && secondsConnected < EarlyDropSeconds)
                return "Se cortó apenas al entrar: suele ser una build de otro commit (versión distinta) o un error al aparecer el avatar.";
            if (host) return "Se cayó la conexión del anfitrión con Relay (internet o pausa).";
            return noReason ? "El anfitrión dejó de responder (¿visor en pausa, sin internet o cerró la app?)." : "Se perdió la conexión con el anfitrión.";
        }

        /// <summary>Explicación de por qué no se pudo entrar, a partir del mensaje de la excepción de los servicios.</summary>
        public static string DescribeJoinFailure(string message)
        {
            string m = message ?? "";
            if (Has(m, "versión") || Has(m, "version") || Has(m, "código")) return m; // ya viene explicado (versión, o código mal escrito)
            // optim27b: el anfitrión elige de 2 a 4 jugadores, así que el mensaje no dice un número fijo.
            if (Has(m, "full")) return "La sala está llena: ya entraron todos los que eligió el anfitrión. Probá otra o esperá a que alguien salga.";
            // salas26: el código no corresponde a ninguna sala (Lobby responde «not found»), o tiene un carácter que no existe en los códigos.
            if (Has(m, "invalid") && (Has(m, "code") || Has(m, "character")))
                return "Ese código no existe: revisá las letras y números (son " + RoomCodeMath.Length + ").";
            if (Has(m, "not found") || Has(m, "404") || Has(m, "does not exist"))
                return "No hay ninguna sala con ese código: revisalo, o la sala ya se cerró.";
            if (Has(m, "already a member") || Has(m, "already in")) return "Todavía figurás en esa sala de un intento anterior: esperá unos segundos y probá de nuevo.";
            if (Has(m, "rate") || Has(m, "429") || Has(m, "too many")) return "Demasiados intentos seguidos: esperá unos segundos.";
            if (Has(m, "NetworkManager") || Has(m, "network manager") || Has(m, "timed out") || Has(m, "timeout"))
                return "El anfitrión no responde: la sala quedó colgada (el anfitrión se cayó o tiene la app en pausa).";
            if (Has(m, "authentication") || Has(m, "sign in")) return "No se pudo iniciar sesión en los servicios de Unity (¿sin internet?).";
            return string.IsNullOrEmpty(m) ? "No se pudo entrar." : "No se pudo entrar: " + m;
        }

        private static bool Has(string s, string part) => s.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}

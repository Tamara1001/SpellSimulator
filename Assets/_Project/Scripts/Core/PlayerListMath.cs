using System.Collections.Generic;
using System.Text;

namespace SpellSimulator.Core
{
    /// <summary>
    /// Lógica pura de la lista de jugadores (cubierta por PlayerListMathTests): el estado que cada jugador manda por red en 16 bits
    /// (vida, VR y desmayos), el orden de la lista y el texto de cada renglón.
    /// </summary>
    public static class PlayerListMath
    {
        /// <summary>Vida desconocida (todavía no llegó, o el jugador no tiene vida: menú, otra escena).</summary>
        public const int UnknownHealth = 127;
        private const int VrBit = 0x80;

        /// <summary>Empaqueta vida (0..100, o -1 = desconocida), VR y desmayos (se satura en 255).</summary>
        public static ushort PackStatus(int healthPercent, bool vr, int faints)
        {
            int h = healthPercent < 0 ? UnknownHealth : (healthPercent > 100 ? 100 : healthPercent);
            int f = faints < 0 ? 0 : (faints > 255 ? 255 : faints);
            return (ushort)(h | (vr ? VrBit : 0) | (f << 8));
        }

        public static void UnpackStatus(ushort packed, out int healthPercent, out bool vr, out int faints)
        {
            int h = packed & 0x7F;
            healthPercent = h > 100 ? -1 : h;
            vr = (packed & VrBit) != 0;
            faints = packed >> 8;
        }

        /// <summary>Vida en porcentaje redondeado hacia arriba (un jugador con 0,4 de vida no figura en 0 %).</summary>
        public static int Percent(float fraction)
        {
            if (fraction <= 0f) return 0;
            if (fraction >= 1f) return 100;
            int p = (int)System.Math.Ceiling(fraction * 100f - 1e-4f);
            return p < 1 ? 1 : p;
        }

        /// <summary>Orden: el anfitrión primero, después por orden de llegada (id de dueño).</summary>
        public static void Sort(List<PlayerRosterEntry> list) => list.Sort(Compare);

        private static int Compare(PlayerRosterEntry a, PlayerRosterEntry b)
        {
            if (a.IsHost != b.IsHost) return a.IsHost ? -1 : 1;
            return a.OwnerId.CompareTo(b.OwnerId);
        }

        /// <summary>Nombre visible: el que eligió, o «Jugador N» si lo dejó vacío.</summary>
        public static string Name(PlayerRosterEntry e) =>
            string.IsNullOrWhiteSpace(e.Name) ? "Jugador " + (e.OwnerId + 1) : e.Name.Trim();

        /// <summary>Un renglón: «Ana (anfitrión, vos) · VR · vida 80 % · 2 desmayos».</summary>
        public static string Line(PlayerRosterEntry e)
        {
            var sb = new StringBuilder(64);
            sb.Append(Name(e));
            if (e.IsHost || e.IsLocal)
            {
                sb.Append(" (");
                if (e.IsHost) sb.Append("anfitrión");
                if (e.IsHost && e.IsLocal) sb.Append(", ");
                if (e.IsLocal) sb.Append("vos");
                sb.Append(')');
            }
            sb.Append(e.IsVr ? "  ·  VR" : "  ·  PC");
            if (e.HealthPercent >= 0) sb.Append("  ·  vida ").Append(e.HealthPercent).Append(" %");
            if (e.Faints > 0) sb.Append("  ·  ").Append(e.Faints).Append(e.Faints == 1 ? " desmayo" : " desmayos");
            return sb.ToString();
        }

        /// <summary>La lista entera, un jugador por renglón, con un título con la cantidad.</summary>
        public static string Text(List<PlayerRosterEntry> list, bool withTitle)
        {
            var sb = new StringBuilder(64 * (list.Count + 1));
            if (withTitle) sb.Append(list.Count == 1 ? "1 jugador" : list.Count + " jugadores");
            for (int i = 0; i < list.Count; i++)
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append(Line(list[i]));
            }
            return sb.ToString();
        }
    }
}

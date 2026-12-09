using System;
using System.Collections.Generic;
using System.Text;

namespace SpellSimulator.Player
{
    /// <summary>Cuántas veces se mostró una pista y cuántas veces el jugador hizo la acción con éxito.</summary>
    public struct HintCount
    {
        public int Shows;
        public int Dones;
    }

    /// <summary>
    /// Reglas de las «pistas por tema» (<see cref="HintMemory"/>): una pista se muestra hasta N veces o hasta que el jugador hace la
    /// acción M veces con éxito, lo que pase primero (pedido de Tamara, tooltips-primeras18). Formato de guardado y limpieza de
    /// temas. Lógica pura, con test EditMode.
    /// </summary>
    public static class HintMemoryMath
    {
        /// <summary>Tope de lo contado por tema (ningún tope de pista pasa de 10): así una acción frecuente, como dibujar, deja de guardarse enseguida.</summary>
        public const int Cap = 20;

        /// <summary>
        /// True si la pista todavía se muestra: menos de <paramref name="maxShows"/> muestras y menos de <paramref name="maxDones"/>
        /// éxitos. Un máximo de 0 o menos no limita.
        /// </summary>
        public static bool Pending(HintCount c, int maxShows, int maxDones) =>
            (maxShows <= 0 || c.Shows < maxShows) && (maxDones <= 0 || c.Dones < maxDones);

        /// <summary>Suma uno con tope; devuelve false si ya estaba en el tope (no hay nada que guardar).</summary>
        public static bool Bump(ref int value)
        {
            if (value >= Cap) return false;
            value++;
            return true;
        }

        /// <summary>Tema apto para guardar: sin «;», «=» ni «/» (los separadores) y sin espacios a los costados.</summary>
        public static string CleanTopic(string topic)
        {
            if (string.IsNullOrEmpty(topic)) return "";
            string t = topic.Trim();
            if (t.IndexOf(';') < 0 && t.IndexOf('=') < 0 && t.IndexOf('/') < 0) return t;
            return t.Replace(';', '_').Replace('=', '_').Replace('/', '_');
        }

        /// <summary>Contadores a texto: «apuntar.agarrar=3/1;hojear=1/0». Orden estable (por tema); omite los vacíos.</summary>
        public static string Serialize(Dictionary<string, HintCount> counts)
        {
            var keys = new List<string>(counts.Keys);
            keys.Sort(StringComparer.Ordinal);
            var sb = new StringBuilder(keys.Count * 20);
            foreach (string k in keys)
            {
                HintCount c = counts[k];
                if (c.Shows <= 0 && c.Dones <= 0) continue;
                if (sb.Length > 0) sb.Append(';');
                sb.Append(k).Append('=').Append(c.Shows).Append('/').Append(c.Dones);
            }
            return sb.ToString();
        }

        /// <summary>Lee lo guardado por <see cref="Serialize"/>; ignora lo roto. Limpia <paramref name="into"/> antes.</summary>
        public static void Parse(string text, Dictionary<string, HintCount> into)
        {
            into.Clear();
            if (string.IsNullOrEmpty(text)) return;
            foreach (string part in text.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0) continue;
                int slash = part.IndexOf('/', eq + 1);
                if (slash < 0) continue;
                if (!int.TryParse(part.Substring(eq + 1, slash - eq - 1), out int shows)) continue;
                if (!int.TryParse(part.Substring(slash + 1), out int dones)) continue;
                if (shows < 0 || dones < 0 || (shows == 0 && dones == 0)) continue;
                into[part.Substring(0, eq)] = new HintCount { Shows = Math.Min(shows, Cap), Dones = Math.Min(dones, Cap) };
            }
        }
    }
}

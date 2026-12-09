using System.Collections.Generic;
using System.Text;
using SpellSimulator.UI;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Reglas puras de la UI de VR pegada a los objetos (<see cref="VrWorldHud"/>; test en Tests/EditMode/VrWorldHudMathTests): pasar
    /// las pistas de PC («E: Agarrar») a renglones con el ícono del botón del mando («[gatillo] Agarrar»), el texto del cartel de cada
    /// mano y el tamaño del cartel según la distancia. Todo cacheado o armado solo cuando cambia algo: nada aloca por frame.
    /// </summary>
    public static class VrWorldHudMath
    {
        /// <summary>Distancia (m) a la que el texto tiene su tamaño de diseño; más lejos crece para verse igual (ángulo constante).</summary>
        public const float DesignDistance = 0.6f;
        /// <summary>Lo más que crece el cartel de la pista (un objeto a 3 m: 5×).</summary>
        public const float MaxScale = 5f;
        /// <summary>Hacia los ojos (fracción de la distancia) y hacia arriba (m a la distancia de diseño) desde el punto apuntado.</summary>
        public const float HintTowardEyes = 0.12f, HintLift = 0.045f;
        /// <summary>Más allá de este ángulo (grados) entre la mirada y la mano, el cartel de esa mano se esconde.</summary>
        public const float HandViewAngle = 38f;
        /// <summary>Cartel de la mano: hacia afuera (lado de esa mano) y hacia abajo desde el mando, en m.</summary>
        public const float CardOutward = 0.085f, CardDrop = 0.035f;

        private static readonly Dictionary<string, string> glyphCache = new Dictionary<string, string>();
        private static readonly Dictionary<string, string> textCache = new Dictionary<string, string>();

        /// <summary>Tamaño del cartel para que a <paramref name="distance"/> m se vea como a la distancia de diseño.</summary>
        public static float ScaleFor(float distance)
        {
            float s = distance / DesignDistance;
            return s < 1f ? 1f : s > MaxScale ? MaxScale : s;
        }

        /// <summary>
        /// Ícono (sprite de Resources/UI/InfoIcons) de un botón del vocabulario de VR de <see cref="ControlScheme"/>, o null si no tiene.
        /// <paramref name="held"/> es true para «B mantenido» (el texto agrega «(mantener)»).
        /// </summary>
        public static string ButtonSprite(string vrKey, out bool held)
        {
            held = false;
            switch (vrKey)
            {
                case ControlScheme.GripName: return "vr_grip";
                case ControlScheme.TriggerName: return "vr_trigger";
                case "A": return "vr_a";
                case "B": return "vr_b";
                case "X": return "vr_x";
                case "Y": return "vr_y";
                case "B mantenido": held = true; return "vr_b";
                case "A mantenida": held = true; return "vr_a";
                case "Stick der. arriba": return "vr_stick_updown";
                case "Stick der. clic": return "vr_stick_click";
                case "Stick arriba/abajo": return "vr_stick_updown";
                case "Stick a los lados": return "vr_stick_turn";
                case "Tintero": return "hand_dip";
                case "Menú": return "vr_menu";
                default: return null;
            }
        }

        /// <summary>
        /// Pistas escritas en teclas de PC («E: Agarrar | Tab: Vista completa») a renglones TMP para VR, uno por línea, con el ícono
        /// del botón: «&lt;sprite name="vr_trigger"&gt; Agarrar». Lo que no existe con mandos de VR se omite (Q). Con las manos rastreadas, sin
        /// botones (solo la acción). Cacheado por (texto, íconos): solo aloca la primera vez.
        /// </summary>
        public static string ToGlyphs(string pcHints, bool icons)
        {
            if (string.IsNullOrWhiteSpace(pcHints)) return "";
            string cacheKey = (icons ? "1#" : "0#") + pcHints;
            if (glyphCache.TryGetValue(cacheKey, out string cached)) return cached;
            string vr = ControlScheme.ConvertHints(pcHints, ControlDevice.Vr);
            var sb = new StringBuilder(vr.Length + 48);
            foreach (string raw in vr.Split('|'))
            {
                string part = raw.Trim();
                if (part.Length == 0) continue;
                int colon = part.IndexOf(':');
                string key = colon > 0 ? part.Substring(0, colon).Trim() : "";
                string action = colon > 0 ? part.Substring(colon + 1).Trim() : part;
                if (sb.Length > 0) sb.Append('\n');
                bool held = false;
                string sprite = key.Length > 0 ? ButtonSprite(key, out held) : null;
                if (icons && sprite != null) sb.Append("<sprite name=\"").Append(sprite).Append("\"> ");
                // Manos rastreadas: los botones del mando no existen (se agarra con la mano); solo queda la acción.
                else if (key.Length > 0 && sprite == null) sb.Append("<b>").Append(key).Append("</b> ");
                AppendCapitalized(sb, action);
                if (held && icons && sprite != null) sb.Append(" (mantener)");
            }
            string result = sb.ToString();
            glyphCache[cacheKey] = result;
            return result;
        }

        /// <summary>Línea de tinta del cartel de la mano: «Tinta 73 %» (o el nombre de la tinta especial), roja si queda poca.</summary>
        public static string InkLine(string kindName, int percent, bool low)
        {
            string key = kindName + "#" + percent + (low ? "!" : "");
            if (textCache.TryGetValue(key, out string cached)) return cached;
            string color = low ? "#D64A34" : "#5C3A7C"; // --danger y --violet de SpellUI.uss (sobre pergamino)
            string text = "<color=" + color + ">" + kindName + "</color> " + percent + " %";
            textCache[key] = text;
            return text;
        }

        /// <summary>Línea de tamaño (goma): «Tamaño 2/4».</summary>
        public static string WidthLine(int index, int count)
        {
            string key = "w" + index + "/" + count;
            if (textCache.TryGetValue(key, out string cached)) return cached;
            string text = "Tamaño " + (index + 1) + "/" + count;
            textCache[key] = text;
            return text;
        }

        /// <summary>
        /// Texto entero del cartel de una mano: nombre en negrita, líneas de estado (tinta, tamaño) y los renglones pendientes de la
        /// chuleta, más chicos. Vacío si no hay nada que mostrar. Se arma solo cuando cambia algo (lo decide quien llama).
        /// </summary>
        public static string CardText(string name, string inkLine, string widthLine, List<SheetRow> rows, StringBuilder sb)
        {
            sb.Clear();
            if (!string.IsNullOrEmpty(name)) sb.Append("<b>").Append(name).Append("</b>");
            if (!string.IsNullOrEmpty(inkLine)) { if (sb.Length > 0) sb.Append('\n'); sb.Append(inkLine); }
            if (!string.IsNullOrEmpty(widthLine)) { if (sb.Length > 0) sb.Append('\n'); sb.Append(widthLine); }
            if (rows != null && rows.Count > 0)
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append("<size=85%><line-height=110%>");
                for (int i = 0; i < rows.Count; i++)
                {
                    if (i > 0) sb.Append('\n');
                    sb.Append(rows[i].Text);
                }
                sb.Append("</line-height></size>");
            }
            return sb.ToString();
        }

        private static void AppendCapitalized(StringBuilder sb, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            sb.Append(char.ToUpperInvariant(text[0]));
            if (text.Length > 1) sb.Append(text, 1, text.Length - 1);
        }
    }
}

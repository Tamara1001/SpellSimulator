using System.Collections.Generic;
using System.Text;

namespace SpellSimulator.UI
{
    /// <summary>Dispositivo de entrada con el que se juega (decide que teclas se muestran).</summary>
    public enum ControlDevice { Pc = 0, Vr = 1, Gamepad = 2 }

    /// <summary>Forma con la que se dibuja una tecla en la HUD.</summary>
    public enum KeyShape { Key, Round, Pill }

    /// <summary>
    /// Traduccion de controles segun el dispositivo, sin dependencias de escena. Los textos de pistas se escriben una sola vez en
    /// teclas de PC ("E: Agarrar | Q: arrojar"); aca se pasan a VR ("Gatillo de abajo: Agarrar") o gamepad al
    /// dibujarlos. Vocabulario unico de VR: <b>Agarre</b> (boton del dedo medio), <b>Gatillo</b> (dedo indice), A/B/X/Y, Stick.
    /// Si cambian los controles: Docs/GAME_DESIGN.md, Learning/GrimoireTexts.cs y PlayerInputReader.
    /// </summary>
    public static class ControlScheme
    {
        private readonly struct Map
        {
            public readonly string Key;     // null = sin equivalente en ese dispositivo (se omite la pista)
            public readonly string Action;  // null = se conserva la accion original
            public Map(string key, string action = null) { Key = key; Action = action; }
        }

        private static readonly Dictionary<string, Map> Vr = new Dictionary<string, Map>
        {
            { "E", new Map(GripName) }, // controles21: agarrar es el gatillo de abajo; el de arriba usa (nombres: controles23)
            { "Q", new Map(null) },
            { "R", new Map("A") },
            { "V", new Map("A mantenida") },
            { "Espacio", new Map("Stick der. arriba") },
            { "T", new Map("Y") },
            { "Tab", new Map("Stick der. clic", "Vista de frente") },
            { "Esc", new Map("Menú") },
            { "F", new Map(null) },
            { "Clic", new Map(TriggerName) },
            { "Clic der.", new Map("X") },
            { "Ctrl+Z", new Map("X") },
            { "A/X", new Map("X") },
            { "Clic der.+mouse", new Map("Girar la mano") },
            { "Rueda", new Map(null) },
            { "5-0", new Map(null) },
            { "1-0", new Map(null) },
            { "Z/X", new Map("Stick a los lados") },
        };

        // Mando completo (tanda gamepad21): misma tabla que Docs/GAME_DESIGN.md → «Mando» y PlayerInputReader.Gamepad.
        private static readonly Dictionary<string, Map> Pad = new Dictionary<string, Map>
        {
            { "E", new Map("RT") },
            { "Q", new Map("LB") },
            { "R", new Map("X") },
            { "V", new Map("X mantenida") },
            { "T", new Map("Y") },
            { "F", new Map("RB") },
            { "Alt", new Map("RB mantenido") },
            { "Tab", new Map("Select") },
            { "Esc", new Map("Start") },
            { "Espacio", new Map("A") },
            { "Retroceso", new Map("Select mantenido") },
            { "Clic", new Map("LT") },
            { "Clic der.", new Map("B mantenido") },
            { "Ctrl+Z", new Map("B") },
            { "Clic der.+mouse", new Map("B mantenido + stick der.") },
            { "Z/X", new Map("Cruceta ◀▶") },
            { "Rueda", new Map("Cruceta ▲▼") },
            { "1-0", new Map("Cruceta ◀▶") },
            { "5-0", new Map(null) },
            { "J", new Map(null) },
        };

        private static readonly Dictionary<string, string> cache = new Dictionary<string, string>();
        private static readonly StringBuilder sb = new StringBuilder(160);

        /// <summary>
        /// Pasa una pista escrita con teclas de PC ("Tecla: accion | Tecla: accion") al dispositivo. En PC devuelve la misma
        /// cadena. Las teclas que no se conocen (A, B, Gatillo... ya escritas para VR) se dejan como estan. Cacheado por
        /// (dispositivo, texto): solo aloca la primera vez, nunca por frame.
        /// </summary>
        public static string ConvertHints(string hints, ControlDevice device)
        {
            if (device == ControlDevice.Pc || string.IsNullOrWhiteSpace(hints)) return hints;
            string cacheKey = ((int)device).ToString() + "#" + hints;
            if (cache.TryGetValue(cacheKey, out string cached)) return cached;
            Dictionary<string, Map> table = device == ControlDevice.Vr ? Vr : Pad;
            sb.Clear();
            foreach (string raw in hints.Split('|'))
            {
                string part = raw.Trim();
                if (part.Length == 0) continue;
                int colon = part.IndexOf(':');
                string piece = part;
                if (colon > 0)
                {
                    string key = part.Substring(0, colon).Trim();
                    string action = part.Substring(colon + 1).Trim();
                    if (table.TryGetValue(key, out Map map))
                    {
                        if (map.Key == null) continue;
                        key = map.Key;
                        if (map.Action != null) action = map.Action;
                    }
                    piece = key + ": " + action;
                }
                if (sb.Length > 0) sb.Append(" | ");
                sb.Append(piece);
            }
            string result = sb.ToString();
            cache[cacheKey] = result;
            return result;
        }

        /// <summary>Forma de la tecla: A/B/X/Y redondas, botones largos (gatillo, agarre, hombros, stick) en pildora.</summary>
        public static KeyShape ShapeOf(string key)
        {
            if (string.IsNullOrEmpty(key)) return KeyShape.Key;
            if (key.Length == 1 && (key == "A" || key == "B" || key == "X" || key == "Y")) return KeyShape.Round;
            if (key == "B mantenido" || key == "A mantenida" || key.EndsWith(" mantenido") || key.EndsWith(" mantenida")) return KeyShape.Pill;
            if (key == TriggerName || key == GripName || key == "RT" || key == "LT" || key == "RB" || key == "LB" ||
                key.StartsWith("Stick") || key.StartsWith("Cruceta") || key == "Start" || key == "Select" || key.StartsWith("B mantenido") || key == "Girar la mano" || key == "Tintero" || key == "Menú" ||
                key == "Muñeca" || key == "Tocar" || key == "Tinta") return KeyShape.Pill;
            return KeyShape.Key;
        }

        /// <summary>
        /// Color de los botones en los carteles de madera y pergamino (texto de <see cref="ToRich"/>); en hex, sin #. Vacío si no es un botón.
        /// iconos23 (Tamara): todos en el rojo tinta de la paleta (RED, el mismo del set InfoIcons). El dorado y los colores pálidos de antes
        /// no se leían sobre la madera con la iluminación.
        /// </summary>
        public const string ButtonInk = "B83D47";

        public static string ColorOf(string name)
        {
            switch (name)
            {
                case "A": case "B": case "X": case "Y":
                case "Stick": case "Stick izq.": case "Stick der.":
                // textos23 (Tamara): nombres de VR por la posición del botón, y las teclas de PC de los carteles, también en rojo.
                case GripName: case TriggerName:
                case "E": case "Q": case "R": case "C": case "G": case "V": case "T": case "F": case "Esc": case "Tab":
                case "Espacio": case "WASD": case "Mouse": case "Clic": case "Clic der.": case "Rueda": case "Ctrl+Z":
                    return ButtonInk;
                default: return "";
            }
        }

        /// <summary>
        /// textos23 (Tamara): en los carteles, los gatillos de VR se nombran por su posición en el mando. El de abajo (dedo medio) agarra;
        /// el de arriba (índice) usa. controles23: son también las claves de los mapas, las formas y la HUD (antes «Agarre» y «Gatillo»).
        /// </summary>
        public const string GripName = "Gatillo de abajo", TriggerName = "Gatillo de arriba";

        /// <summary>Ícono del mando (sprite de Resources/UI/InfoIcons) que acompaña al botón en los carteles; vacío si no lleva.</summary>
        public static string IconOf(string name)
        {
            switch (name)
            {
                case GripName: return "vr_grip";
                case TriggerName: return "vr_trigger";
                default: return "";
            }
        }

        /// <summary>
        /// Carteles 3D (TextMeshPro): reemplaza <c>[Gatillo de abajo]</c>, <c>[A]</c>, <c>[Stick izq.]</c>... por el nombre en negrita y color.
        /// Un corchete desconocido queda solo en negrita. Se llama una vez al armar el cartel.
        /// </summary>
        public static string ToRich(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('[') < 0) return text;
            var o = new StringBuilder(text.Length + 32);
            int i = 0;
            while (i < text.Length)
            {
                int open = text.IndexOf('[', i);
                int close = open < 0 ? -1 : text.IndexOf(']', open + 1);
                if (open < 0 || close < 0) { o.Append(text, i, text.Length - i); break; }
                o.Append(text, i, open - i);
                string name = text.Substring(open + 1, close - open - 1);
                string color = ColorOf(name);
                string icon = IconOf(name);
                if (icon.Length > 0) o.Append("<sprite name=\"").Append(icon).Append("\"> ");
                o.Append("<b>");
                if (color.Length > 0) o.Append("<color=#").Append(color).Append('>').Append(name).Append("</color>");
                else o.Append(name);
                o.Append("</b>");
                i = close + 1;
            }
            return o.ToString();
        }
    }
}

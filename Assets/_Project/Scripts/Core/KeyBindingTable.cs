using System;
using System.Collections.Generic;
using System.Text;

namespace SpellSimulator.Core
{
    /// <summary>Una tecla de PC que se puede reasignar: id estable, nombre para la pantalla y tecla de fabrica (nombre del Input System).</summary>
    public readonly struct KeyBindingInfo
    {
        public readonly string Id, Label, DefaultKey;
        public KeyBindingInfo(string id, string label, string defaultKey) { Id = id; Label = label; DefaultKey = defaultKey; }
    }

    /// <summary>
    /// Tabla pura de las teclas reasignables de PC (Ajustes → Teclas) y de como se escriben. Es la fuente de los nombres de fabrica
    /// (los mismos de Docs/GAME_DESIGN.md → Controles). Los textos del grimorio y de la ayuda llevan marcas <c>{k:id}</c> que
    /// <see cref="Resolve"/> cambia por la tecla vigente, asi reflejan lo reasignado. Sin Unity: se prueba en EditMode.
    /// </summary>
    public static class KeyBindingTable
    {
        public const string Prefix = "{k:";

        public static readonly KeyBindingInfo[] All =
        {
            new KeyBindingInfo("moveup", "Caminar adelante", "w"),
            new KeyBindingInfo("movedown", "Caminar atrás", "s"),
            new KeyBindingInfo("moveleft", "Caminar a la izquierda", "a"),
            new KeyBindingInfo("moveright", "Caminar a la derecha", "d"),
            new KeyBindingInfo("jump", "Saltar", "space"),
            new KeyBindingInfo("run", "Correr", "leftShift"),
            new KeyBindingInfo("crouch", "Agacharse (alterna)", "c"),
            new KeyBindingInfo("zoom", "Zoom (mantenida)", "leftAlt"),
            new KeyBindingInfo("interact", "Agarrar / interactuar", "e"),
            new KeyBindingInfo("reload", "Recargar tinta", "r"),
            new KeyBindingInfo("ink", "Cambiar la tinta", "v"),
            new KeyBindingInfo("throw", "Arrojar", "q"),
            new KeyBindingInfo("flip", "Dar vuelta la hoja", "f"),
            new KeyBindingInfo("focus", "Vista completa / dibujar en lo sostenido", "tab"),
            new KeyBindingInfo("book", "Abrir o cerrar el grimorio", "t"),
            new KeyBindingInfo("bookfocus", "Fijar el grimorio a la vista", "b"),
            new KeyBindingInfo("pageprev", "Página anterior", "z"),
            new KeyBindingInfo("pagenext", "Página siguiente", "x"),
            new KeyBindingInfo("hotbar1", "Barra: objeto 1", "1"),
            new KeyBindingInfo("hotbar2", "Barra: objeto 2", "2"),
            new KeyBindingInfo("hotbar3", "Barra: objeto 3", "3"),
            new KeyBindingInfo("reset", "Reiniciar el mundo", "backspace"),
            new KeyBindingInfo("debug", "Panel de depuración", "f3"),
        };

        public static int IndexOf(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return i;
            return -1;
        }

        public static string DefaultKey(string id)
        {
            int i = IndexOf(id);
            return i < 0 ? "?" : All[i].DefaultKey;
        }

        /// <summary>Camino del Input System de una tecla de teclado: <c>&lt;Keyboard&gt;/e</c>.</summary>
        public static string Path(string keyName) => "<Keyboard>/" + keyName;

        /// <summary>Nombre de la tecla de un camino (<c>&lt;Keyboard&gt;/leftShift</c> → <c>leftShift</c>); el mismo texto si no tiene barra.</summary>
        public static string KeyOfPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            int slash = path.LastIndexOf('/');
            return slash < 0 ? path : path.Substring(slash + 1);
        }

        /// <summary>Como se escribe una tecla en pantalla (en español): <c>space</c> → Espacio, <c>leftShift</c> → Shift izq., <c>e</c> → E.</summary>
        public static string Display(string keyName)
        {
            switch (keyName)
            {
                case null: case "": return "—";
                case "space": return "Espacio";
                case "leftShift": return "Shift izq.";
                case "rightShift": return "Shift der.";
                case "leftCtrl": return "Ctrl izq.";
                case "rightCtrl": return "Ctrl der.";
                case "leftAlt": return "Alt izq.";
                case "rightAlt": return "Alt der.";
                case "tab": return "Tab";
                case "backspace": return "Retroceso";
                case "enter": return "Enter";
                case "numpadEnter": return "Enter (num.)";
                case "escape": return "Esc";
                case "delete": return "Supr";
                case "insert": return "Ins";
                case "home": return "Inicio";
                case "end": return "Fin";
                case "pageUp": return "Re Pág";
                case "pageDown": return "Av Pág";
                case "upArrow": return "↑";
                case "downArrow": return "↓";
                case "leftArrow": return "←";
                case "rightArrow": return "→";
                case "backquote": return "`";
                case "minus": return "-";
                case "equals": return "=";
                case "comma": return ",";
                case "period": return ".";
                case "slash": return "/";
                case "semicolon": return ";";
                case "quote": return "'";
                case "capsLock": return "Bloq Mayús";
            }
            if (keyName.Length == 1) return keyName.ToUpperInvariant();
            if (keyName.StartsWith("digit", StringComparison.Ordinal) && keyName.Length == 6) return keyName.Substring(5);
            if (keyName.StartsWith("numpad", StringComparison.Ordinal) && keyName.Length > 6) return "Num " + keyName.Substring(6);
            return char.ToUpperInvariant(keyName[0]) + keyName.Substring(1);
        }

        /// <summary>
        /// Cambia cada marca <c>{k:id}</c> por la tecla que da <paramref name="keyOf"/> (null: la de fabrica). Una marca desconocida queda como
        /// esta. Sin allocations cuando el texto no tiene marcas.
        /// </summary>
        public static string Resolve(string text, Func<string, string> keyOf = null)
        {
            if (string.IsNullOrEmpty(text)) return text;
            int at = text.IndexOf(Prefix, StringComparison.Ordinal);
            if (at < 0) return text;
            var sb = new StringBuilder(text.Length);
            int from = 0;
            while (at >= 0)
            {
                int end = text.IndexOf('}', at);
                if (end < 0) break;
                string id = text.Substring(at + Prefix.Length, end - at - Prefix.Length);
                sb.Append(text, from, at - from);
                if (IndexOf(id) < 0) sb.Append(text, at, end - at + 1);
                else sb.Append(Display(keyOf != null ? keyOf(id) : DefaultKey(id)));
                from = end + 1;
                at = text.IndexOf(Prefix, from, StringComparison.Ordinal);
            }
            sb.Append(text, from, text.Length - from);
            return sb.ToString();
        }

        /// <summary>Lo guardado: pares id → tecla. Texto <c>id=tecla;id=tecla</c> (nombres sin ; ni =); ignora lo que no entiende.</summary>
        public static string Serialize(IEnumerable<KeyValuePair<string, string>> overrides)
        {
            var sb = new StringBuilder();
            foreach (var kv in overrides)
            {
                if (IndexOf(kv.Key) < 0 || string.IsNullOrEmpty(kv.Value) || kv.Value == DefaultKey(kv.Key)) continue;
                if (sb.Length > 0) sb.Append(';');
                sb.Append(kv.Key).Append('=').Append(kv.Value);
            }
            return sb.ToString();
        }

        public static Dictionary<string, string> Deserialize(string saved)
        {
            var result = new Dictionary<string, string>();
            if (string.IsNullOrEmpty(saved)) return result;
            foreach (string part in saved.Split(';'))
            {
                int eq = part.IndexOf('=');
                if (eq <= 0 || eq == part.Length - 1) continue;
                string id = part.Substring(0, eq);
                if (IndexOf(id) >= 0) result[id] = part.Substring(eq + 1);
            }
            return result;
        }
    }
}

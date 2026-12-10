using System.Text;

namespace SpellSimulator.Net
{
    /// <summary>
    /// salas26: formato del código de sala. El código lo genera el servicio de salas (Lobby): 6 caracteres en mayúsculas, ya sin los que se
    /// confunden (el servicio rechaza letras como L o B). Acá solo se limpia lo que escribe la persona (espacios, guiones, minúsculas,
    /// caracteres invisibles que agrega algún teclado) y se muestra agrupado de a tres para dictarlo fácil («K7M 4QX»).
    /// </summary>
    public static class RoomCodeMath
    {
        /// <summary>Largo del código de Lobby.</summary>
        public const int Length = 6;
        /// <summary>Lo máximo que acepta el campo (con espacios o guion entre los grupos).</summary>
        public const int MaxTyped = 9;

        /// <summary>Deja solo letras y números ASCII, en mayúsculas. «k7m-4qx » → «K7M4QX».</summary>
        public static string Normalize(string typed)
        {
            if (string.IsNullOrEmpty(typed)) return "";
            var sb = new StringBuilder(typed.Length);
            foreach (char raw in typed)
            {
                char c = char.ToUpperInvariant(raw);
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>Para mostrar y dictar: dos grupos de tres («K7M 4QX»). Otro largo se muestra limpio; una IP directa, tal cual.</summary>
        public static string Display(string code)
        {
            if (string.IsNullOrEmpty(code) || code.IndexOf(':') >= 0) return code ?? ""; // IP directa de pruebas («127.0.0.1:7777»): tal cual
            string c = Normalize(code);
            return c.Length == Length ? c.Substring(0, 3) + " " + c.Substring(3) : c;
        }

        /// <summary>Menos que esto no puede ser un código: se avisa sin consultar al servicio.</summary>
        public const int MinLength = 4;

        /// <summary>
        /// Null si el código escrito puede ser uno de verdad; si no, qué le falta. Solo frena lo que seguro está mal (vacío o muy corto):
        /// el largo exacto lo valida el servicio, por si algún día cambia.
        /// </summary>
        public static string Problem(string typed)
        {
            string c = Normalize(typed);
            if (c.Length == 0) return "Escribí el código de la sala.";
            if (c.Length < MinLength) return "Al código le faltan caracteres: tiene " + Length + " (letras y números).";
            return null;
        }

        /// <summary>Texto del anfitrión con el código para invitar.</summary>
        public static string HostLine(string code, bool isPrivate)
        {
            string shown = Display(code);
            if (string.IsNullOrEmpty(shown)) return isPrivate ? "Sala privada." : "";
            return isPrivate
                ? "Sala privada: no aparece en la lista. Código para invitar: " + shown
                : "Tu sala aparece en la lista. Código: " + shown;
        }
    }
}

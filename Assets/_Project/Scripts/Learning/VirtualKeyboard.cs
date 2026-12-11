using System.Text;

namespace SpellSimulator.Learning
{
    /// <summary>
    /// Teclado virtual flotante del grimorio para nombrar hechizos en VR (ADR-034): una grilla de teclas que se tocan con el puntero. Logica pura (sin Unity);
    /// el grimorio solo dibuja las teclas y llama a <see cref="Press"/>. La primera letra y la que sigue a un espacio salen en mayuscula.
    /// </summary>
    public static class VirtualKeyboard
    {
        public const int Columns = 6, Rows = 5;
        public const string Space = " ", Backspace = "\b";

        /// <summary>Teclas en orden de lectura (Columns x Rows): a–z, ñ, espacio, borrar y guion.</summary>
        private static readonly string[] Keys = BuildKeys();

        public static int KeyCount => Keys.Length;

        public static string KeyAt(int index) => index >= 0 && index < Keys.Length ? Keys[index] : null;

        /// <summary>Texto de la tecla en pantalla (el espacio y el borrar llevan palabra).</summary>
        public static string Label(int index)
        {
            string k = KeyAt(index);
            if (k == null) return "";
            if (k == Space) return "Esp";
            if (k == Backspace) return "Borrar";
            return k;
        }

        /// <summary>Aplica una tecla al texto: letra (con mayuscula automatica), espacio o borrar. Respeta el largo maximo y no deja espacios dobles ni al principio.</summary>
        public static string Press(string text, int keyIndex, int maxLength = SpellLibrary.MaxNameLength)
        {
            text = text ?? "";
            string key = KeyAt(keyIndex);
            if (key == null) return text;
            if (key == Backspace) return text.Length == 0 ? text : text.Substring(0, text.Length - 1);
            if (text.Length >= maxLength) return text;
            if (key == Space) return text.Length == 0 || text[text.Length - 1] == ' ' ? text : text + " ";
            bool capital = text.Length == 0 || text[text.Length - 1] == ' ';
            return text + (capital ? key.ToUpperInvariant() : key);
        }

        private static string[] BuildKeys()
        {
            var keys = new string[Columns * Rows];
            int n = 0;
            for (char c = 'a'; c <= 'z'; c++) keys[n++] = c.ToString();
            keys[n++] = "ñ";
            keys[n++] = Space;
            keys[n++] = Backspace;
            keys[n++] = "-";
            return keys;
        }
    }
}

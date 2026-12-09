using System.Collections.Generic;

namespace SpellSimulator.Learning
{
    /// <summary>
    /// Nombres sugeridos para un hechizo propio (ui25, C5): en VR (y sin teclado) no se puede escribir, así que el grimorio ofrece
    /// una lista para elegir. Salen del elemento del hechizo: primero los sustantivos solos y después cada uno con un complemento que
    /// no cambia con el género («Brasa veloz», «Ola del norte»). Sin los ya usados ni el nombre actual. Lógica pura (tests: GrimoireNamesTests).
    /// </summary>
    public static class GrimoireNames
    {
        private static readonly string[] Fire = { "Llama", "Brasa", "Chispa", "Hoguera", "Fénix", "Ascua" };
        private static readonly string[] Water = { "Ola", "Marea", "Lluvia", "Rocío", "Torrente", "Manantial" };
        private static readonly string[] Wind = { "Brisa", "Ráfaga", "Torbellino", "Céfiro", "Vendaval", "Remolino" };
        private static readonly string[] Earth = { "Roca", "Muro", "Raíz", "Piedra", "Cumbre", "Terrón" };
        private static readonly string[] Light = { "Destello", "Aurora", "Faro", "Lucero", "Halo", "Reflejo" };
        private static readonly string[] Any = { "Conjuro", "Sello", "Runa", "Trazo", "Hechizo", "Encanto" };

        /// <summary>Complementos que sirven para cualquier sustantivo (sin concordancia de género).</summary>
        private static readonly string[] Complements = { "veloz", "del alba", "del norte", "mayor", "errante", "del bosque", "doble", "lunar", "del ocaso", "menor" };

        /// <summary>Sustantivos del elemento (ids de SpellDef.Element: fire, water, wind, earth, light; otro → genéricos).</summary>
        public static IReadOnlyList<string> Nouns(string element)
        {
            switch (element)
            {
                case "fire": return Fire;
                case "water": return Water;
                case "wind": return Wind;
                case "earth": return Earth;
                case "light": return Light;
                default: return Any;
            }
        }

        /// <summary>Cuántos nombres distintos puede sugerir para un elemento (sin descontar los usados).</summary>
        public static int Total(string element) => Nouns(element).Count * (Complements.Length + 1);

        /// <summary>
        /// Hasta <paramref name="count"/> nombres de la página <paramref name="page"/> (de a <paramref name="count"/>, da la vuelta al
        /// llegar al final), sin <paramref name="current"/> ni los de <paramref name="taken"/> (sin distinguir mayúsculas). Todos entran
        /// en <see cref="SpellLibrary.MaxNameLength"/>.
        /// </summary>
        public static List<string> Suggestions(string element, string current, IEnumerable<string> taken, int count, int page = 0)
        {
            var result = new List<string>();
            if (count <= 0) return result;
            var used = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(current)) used.Add(current.Trim());
            if (taken != null) foreach (string t in taken) if (!string.IsNullOrEmpty(t)) used.Add(t.Trim());

            var all = new List<string>();
            IReadOnlyList<string> nouns = Nouns(element);
            foreach (string n in nouns) all.Add(n);
            foreach (string c in Complements)
                foreach (string n in nouns) all.Add(n + " " + c);
            all.RemoveAll(n => used.Contains(n) || n.Length > SpellLibrary.MaxNameLength);
            if (all.Count == 0) return result;

            int pages = (all.Count + count - 1) / count;
            int start = ((page % pages) + pages) % pages * count;
            for (int i = start; i < all.Count && result.Count < count; i++) result.Add(all[i]);
            return result;
        }
    }
}

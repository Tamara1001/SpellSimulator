using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace SpellSimulator.Learning
{
    /// <summary>
    /// Progreso del jugador (SYSTEMS_DESIGN 7): glifos descubiertos y libros leidos. Logica pura + JSON; el guardado en
    /// disco lo hace Discovery. Descubrir no bloquea nada: un glifo sin descubrir igual funciona si se dibuja bien.
    /// </summary>
    public class DiscoveryState
    {
        private readonly HashSet<string> glyphs = new HashSet<string>();
        private readonly HashSet<string> books = new HashSet<string>();
        private readonly HashSet<string> spells = new HashSet<string>();
        private readonly HashSet<string> marks = new HashSet<string>();

        public int GlyphCount => glyphs.Count;
        public bool Knows(string glyph) => glyphs.Contains(glyph);
        public bool HasRead(string book) => books.Contains(book);
        public IEnumerable<string> Glyphs => glyphs;

        // ---- Hechizos descubiertos por experimentacion (el resto se desbloquea por libro o es inicial).
        public int SpellCount => spells.Count;
        public bool KnowsSpell(string spellId) => spells.Contains(spellId);
        public IEnumerable<string> Spells => spells;

        /// <summary>Devuelve true si era nuevo.</summary>
        public bool DiscoverSpell(string spellId) => !string.IsNullOrEmpty(spellId) && spells.Add(spellId);

        /// <summary>Devuelve true si era nuevo.</summary>
        public bool Discover(string glyph) => !string.IsNullOrEmpty(glyph) && glyphs.Add(glyph);

        public bool MarkRead(string book) => !string.IsNullOrEmpty(book) && books.Add(book);

        // ---- Marcas del mundo que quedan hechas para siempre (p. ej. la lampara de la luz del Archivo, una vez prendida).
        public bool HasMark(string id) => marks.Contains(id);
        public IEnumerable<string> Marks => marks;

        /// <summary>Devuelve true si era nueva.</summary>
        public bool Mark(string id) => !string.IsNullOrEmpty(id) && marks.Add(id);

        public static DiscoveryState Starting(IEnumerable<string> startingGlyphs)
        {
            var state = new DiscoveryState();
            foreach (var g in startingGlyphs) state.Discover(g);
            return state;
        }

        public string ToJson()
        {
            var root = new JObject
            {
                ["version"] = 3,
                ["glyphs"] = new JArray(glyphs.OrderBy(g => g)),
                ["books"] = new JArray(books.OrderBy(b => b)),
                ["spells"] = new JArray(spells.OrderBy(b => b)),
                ["marks"] = new JArray(marks.OrderBy(m => m))
            };
            return root.ToString();
        }

        public static DiscoveryState FromJson(string json)
        {
            var state = new DiscoveryState();
            var root = JObject.Parse(json);
            if (root["glyphs"] is JArray g) foreach (var id in g) state.Discover((string)id);
            if (root["books"] is JArray b) foreach (var id in b) state.MarkRead((string)id);
            // Version 1 (partidas anteriores) no trae "spells": queda vacio.
            if (root["spells"] is JArray sp) foreach (var id in sp) state.DiscoverSpell((string)id);
            // Version 2 no trae "marks": queda vacio.
            if (root["marks"] is JArray mk) foreach (var id in mk) state.Mark((string)id);
            return state;
        }
    }
}

using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace SpellSimulator.Learning
{
    /// <summary>Un libro de la biblioteca: que glifos ensena.</summary>
    public class BookInfo
    {
        public string Id;
        public string Title;
        public Color Color;
        public readonly List<string> Glyphs = new List<string>();
        /// <summary>Hechizos (Data/Spells) que ensena; vacio en los libros de glifos.</summary>
        public readonly List<string> Spells = new List<string>();
        /// <summary>Portales (Data/Portals) cuya identidad anota; solo informativo (ADR-035).</summary>
        public readonly List<string> Portals = new List<string>();
        /// <summary>
        /// Paginas de texto propias del libro (piso-dibujo20: el libro basico «Sigilo, símbolo y círculo»), en orden. Glyph es opcional: un glifo
        /// que ilustra la pagina, sin ensenarlo (no se copia al grimorio).
        /// </summary>
        public readonly List<BookPage> Pages = new List<BookPage>();
        /// <summary>Apertura opcional del libro (hoja tras el indice): titulo y cuerpo en voz de la maestra.</summary>
        public string IntroHeading, IntroBody;
        /// <summary>Consejo de cierre opcional («Lo que aprendiste»).</summary>
        public string Outro;
        /// <summary>Glifo del diccionario que se dibuja chico junto al rotulo de cada hoja (el «sello» del libro).</summary>
        public string Emblem;
    }

    /// <summary>Pagina de texto de un libro (Data/Lore/glifos.json, "pages": titulo, cuerpo y glifo de ilustracion opcional).</summary>
    public class BookPage
    {
        public string Heading;
        public string Body;
        public string Glyph;
    }

    /// <summary>
    /// Textos del grimorio (Data/Lore/glifos.json): nombre y explicacion en español de cada glifo, glifos iniciales y
    /// libros de la biblioteca. Es data, no codigo (CLAUDE.md: el significado de los glifos es data).
    /// </summary>
    public class GlyphLore
    {
        private readonly Dictionary<string, (string name, string text)> glyphs = new Dictionary<string, (string, string)>();
        public readonly List<string> Starting = new List<string>();
        public readonly List<BookInfo> Books = new List<BookInfo>();

        private readonly Dictionary<string, (string tip, string[] related, string how)> extras = new Dictionary<string, (string, string[], string)>();

        public IEnumerable<string> Ids => glyphs.Keys;

        /// <summary>Nota de la maestra al margen del glifo (null si no tiene).</summary>
        public string Tip(string id) => extras.TryGetValue(id, out var e) ? e.tip : null;
        /// <summary>Glifos parientes que se muestran en miniatura (vacio si no hay).</summary>
        public string[] Related(string id) => extras.TryGetValue(id, out var e) && e.related != null ? e.related : System.Array.Empty<string>();
        /// <summary>Como se dibuja el glifo (null si no hay texto propio).</summary>
        public string How(string id) => extras.TryGetValue(id, out var e) ? e.how : null;

        public static GlyphLore FromJson(string json)
        {
            var root = JObject.Parse(json);
            var lore = new GlyphLore();
            if (root["glyphs"] is JObject g)
                foreach (var p in g.Properties())
                {
                    lore.glyphs[p.Name] = ((string)p.Value["name"] ?? p.Name, (string)p.Value["text"] ?? "");
                    var rel = p.Value["related"] is JArray ra ? ra.ToObject<string[]>() : null;
                    string tip = (string)p.Value["tip"], how = (string)p.Value["how"];
                    if (tip != null || rel != null || how != null) lore.extras[p.Name] = (tip, rel, how);
                }
            if (root["starting"] is JArray s) foreach (var id in s) lore.Starting.Add((string)id);
            if (root["books"] is JArray books)
                foreach (var b in books)
                {
                    var info = new BookInfo { Id = (string)b["id"], Title = (string)b["title"], Color = new Color(0.5f, 0.3f, 0.2f) };
                    if (b["color"] is JArray c && c.Count >= 3) info.Color = new Color((float)c[0], (float)c[1], (float)c[2]);
                    info.IntroHeading = (string)b["introHeading"];
                    info.IntroBody = (string)b["introBody"];
                    info.Outro = (string)b["outro"];
                    info.Emblem = (string)b["emblem"];
                    if (b["glyphs"] is JArray ids) foreach (var id in ids) info.Glyphs.Add((string)id);
                    if (b["spells"] is JArray spells) foreach (var id in spells) info.Spells.Add((string)id);
                    if (b["portals"] is JArray portals) foreach (var id in portals) info.Portals.Add((string)id);
                    if (b["pages"] is JArray pages)
                        foreach (var p in pages)
                            info.Pages.Add(new BookPage { Heading = (string)p["heading"] ?? "", Body = (string)p["body"] ?? "", Glyph = (string)p["glyph"] });
                    lore.Books.Add(info);
                }
            return lore;
        }

        public bool Has(string id) => glyphs.ContainsKey(id);
        public string Name(string id) => glyphs.TryGetValue(id, out var g) ? g.name : id;
        public string Text(string id) => glyphs.TryGetValue(id, out var g) ? g.text : "";
        public BookInfo Book(string id) => Books.Find(b => b.Id == id);
    }
}

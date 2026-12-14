using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using SpellSimulator.Casting;
using SpellSimulator.DebugTools;
using SpellSimulator.Interfaces;
using SpellSimulator.Player;

namespace SpellSimulator.Learning
{
    /// <summary>
    /// Libro de la biblioteca: E lo abre en el lector de libros (UI Toolkit) y su ultima pagina ensena los glifos, que
    /// aparecen en el grimorio. En VR (sin lector) los ensena al apretarlo.
    /// </summary>
    public class LibraryBook : MonoBehaviour, IPressable, IHudInfo
    {
        /// <summary>(libro, glifos nuevos) al leerlo.</summary>
        public static event Action<LibraryBook, int> BookRead;

        [SerializeField] private string bookId;

        public string BookId => bookId;

        public void SetBook(string id) { bookId = id; info = null; readPrompt = null; hudName = null; }

        private BookInfo info;

        private BookInfo Info => info ??= Discovery.Instance != null ? Discovery.Instance.Lore.Book(bookId) : null;

        private string readPrompt, rereadPrompt;

        // ---- Numeracion (B2): "Libro X de Y" y cuantos faltan por leer.
        private string hudName;
        private int hudUnread = -1;
        private Light glow;
        private float glowPhase;
        private const float GlowMin = 0.045f, GlowMax = 0.16f, GlowSpeed = 1.6f;
        private Rendering.OutlineHighlight outline;
        private bool wasRead;
        // Libro abierto sobre el atril (libros23): se arma cuando ya hay datos (Discovery), una sola vez.
        private VrHeldBook lecternView;
        private bool lecternTried;

        /// <summary>El libro abierto sobre el atril (null si este libro no esta en un atril). Para el harness.</summary>
        public VrHeldBook LecternView => lecternView;

        /// <summary>Numero de este libro (1..Total) segun el orden de glifos.json.</summary>
        public int Number
        {
            get
            {
                var lore = Discovery.Instance != null ? Discovery.Instance.Lore : null;
                return lore == null ? 0 : lore.Books.FindIndex(b => b.Id == bookId) + 1;
            }
        }

        /// <summary>Total de libros de conocimiento.</summary>
        public int Total => Discovery.Instance != null ? Discovery.Instance.Lore.Books.Count : 0;

        /// <summary>Libros que el jugador todavia no leyo.</summary>
        public static int CountUnread()
        {
            var d = Discovery.Instance;
            if (d == null) return 0;
            int n = 0;
            for (int i = 0; i < d.Lore.Books.Count; i++) if (!d.State.HasRead(d.Lore.Books[i].Id)) n++;
            return n;
        }

        public string HudName
        {
            get
            {
                var info = Info;
                if (info == null) return "Libro";
                int unread = CountUnread();
                if (hudName == null || unread != hudUnread)
                {
                    hudUnread = unread;
                    hudName = unread > 0
                        ? $"Libro {Number} de {Total}: {info.Title} (faltan {unread} por leer)"
                        : $"Libro {Number} de {Total}: {info.Title} (leíste todos)";
                }
                return hudName;
            }
        }

        public Color HudColor => Info != null ? Info.Color : new Color(0.55f, 0.35f, 0.2f);
        public string HudHints => "E: leer";
        public float HudGauge => -1f;

        // ---- Brillo sutil para que se note que se puede leer: una luz calida que late despacio.
        private void Awake()
        {
            if (!TryGetComponent<World.Indestructible>(out _)) gameObject.AddComponent<World.Indestructible>(); // los libros de los tutoriales no se rompen
            var go = new GameObject("BrilloLibro");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            glow = go.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.82f, 0.5f);
            glow.range = 0.45f;
            glow.intensity = GlowMin;
            glow.shadows = LightShadows.None;
            glowPhase = Mathf.Abs(transform.position.x * 3.1f + transform.position.z * 1.7f);
            outline = Rendering.OutlineHighlight.Mark(gameObject, Rendering.OutlineHighlight.BookWidth, Rendering.OutlineHighlight.BookColor);
        }

        private void OnEnable() => BookRead += OnAnyBookRead;
        private void OnDisable() => BookRead -= OnAnyBookRead;

        /// <summary>Al leerlo, el del atril se rearma con las notas nuevas («Ya leíste este libro»), en la misma hoja.</summary>
        private void OnAnyBookRead(LibraryBook book, int learned)
        {
            if (lecternView == null) return;
            var info = Info;
            if (info != null && Discovery.Instance != null) lecternView.Refresh(BuildPages(info));
        }

        /// <summary>
        /// Todos los libros que estan en un atril (los que no tienen Rigidbody: no se caen ni se llevan) se ven abiertos en su
        /// primera doble pagina, en PC y en VR (libros23). Agarrarlo o apretarlo lo sigue abriendo en la mano o en el lector.
        /// </summary>
        private void TryOpenOnLectern()
        {
            lecternTried = true;
            if (TryGetComponent<Rigidbody>(out _)) return;
            var info = Info;
            if (info == null) { lecternTried = false; return; }
            lecternView = VrHeldBook.CreateOnLectern(gameObject, info.Title, info.Color, BuildPages(info), Learn);
        }

        private void OnDestroy()
        {
            if (lecternView != null) Destroy(lecternView.gameObject);
        }

        private void Update()
        {
            if (!lecternTried && Discovery.Instance != null) TryOpenOnLectern();
            // Contorno: sin leer = mas ancho/vivo y pulsando; leido = calmo (se refresca al instante al aprender).
            if (outline != null)
            {
                var d = Discovery.Instance;
                bool read = d != null && d.State.HasRead(bookId);
                if (!read) outline.SetStrength(0.75f + 0.25f * Mathf.Sin(Time.time * 3f + glowPhase));
                else if (!wasRead) outline.SetStrength(0f);
                wasRead = read;
            }
            if (glow == null) return;
            float k = 0.5f + 0.5f * Mathf.Sin(Time.time * GlowSpeed + glowPhase);
            glow.intensity = Mathf.Lerp(GlowMin, GlowMax, k);
        }

        // Textos armados una sola vez: el interactor los pide en cada frame (sin GC).
        public string GetPressPrompt()
        {
            var info = Info;
            if (info == null) return "";
            if (readPrompt == null)
            {
                readPrompt = $"Leer \"{info.Title}\"";
                rereadPrompt = $"Releer \"{info.Title}\"";
            }
            return Discovery.Instance.State.HasRead(bookId) ? rereadPrompt : readPrompt;
        }

        /// <summary>
        /// Abre el libro en el lector (portada, una doble pagina por glifo y el cierre con "Aprender este conocimiento").
        /// Sin lector (VR, escena sin UI) se aprende directamente como antes.
        /// </summary>
        public void Press()
        {
            var info = Info;
            if (info == null) return;
            // VR: por defecto se abre en la mano como libro 3D (grimorio → Opciones → Libros); si no se puede, el lector en panel.
            if (PlatformDetector.IsVR && PlayerSettings.VrBooksInHand
                && VrHeldBook.TryOpenFromPress(gameObject, info.Title, info.Color, BuildPages(info), Learn)) return;
            if (UI.BookReaderUI.Open(info.Title, BuildPages(info), Learn)) return;
            if (PlatformDetector.IsVR || Discovery.Instance.State.HasRead(bookId)) return;
            Learn();
        }

        /// <summary>Paginas del lector de este libro (null si no hay datos). Para el harness.</summary>
        internal List<UI.ReaderPage> HarnessPages()
        {
            var info = Info;
            return info != null && Discovery.Instance != null ? BuildPages(info) : null;
        }

        private List<UI.ReaderPage> BuildPages(BookInfo info)
        {
            var lore = Discovery.Instance.Lore;
            var state = Discovery.Instance.State;
            var pages = new List<UI.ReaderPage>(info.Glyphs.Count + info.Pages.Count + 2);
            var contents = new StringBuilder();
            foreach (var p in info.Pages) contents.Append("·  ").Append(p.Heading).Append('\n');
            foreach (var g in info.Glyphs) contents.Append("·  ").Append(lore.Name(g)).Append('\n');
            foreach (var id in info.Spells) contents.Append("·  ").Append(SpellName(id)).Append('\n');
            foreach (var id in info.Portals) contents.Append("·  ").Append(PortalName(id)).Append('\n');
            pages.Add(new UI.ReaderPage
            {
                CoverTitle = info.Title,
                CoverSubtitle = $"Libro {Number} de {Total}  ·  " + (info.Pages.Count > 0 && info.Glyphs.Count == 0
                    ? $"{info.Pages.Count} páginas para empezar"
                    : info.Portals.Count > 0
                    ? $"{info.Portals.Count} caminos anotados"
                    : info.Spells.Count > 0
                    ? $"{info.Spells.Count} hechizos explicados"
                    : info.Glyphs.Count == 1 ? "un glifo explicado" : $"{info.Glyphs.Count} glifos explicados"),
                Related = ContentsMinis(info, lore),
                Kicker = "Contenido",
                Heading = info.Title,
                Body = contents.ToString().TrimEnd(),
                Note = (state.HasRead(bookId) ? "Ya leíste este libro. " : "") + (CountUnread() > 0 ? $"Faltan {CountUnread()} de {Total} libros por leer." : "Leíste todos los libros."),
            });
            if (!string.IsNullOrEmpty(info.IntroBody))
                pages.Add(new UI.ReaderPage { Kicker = "Antes de empezar", Heading = info.IntroHeading ?? info.Title, Body = info.IntroBody, Related = ContentsMinis(info, lore) });
            // Paginas de texto (libro basico): el glifo solo ilustra, no se aprende.
            foreach (var p in info.Pages)
                pages.Add(new UI.ReaderPage
                {
                    Kicker = string.IsNullOrEmpty(p.Glyph) ? "Para empezar" : null,
                    GlyphId = string.IsNullOrEmpty(p.Glyph) ? null : p.Glyph,
                    Heading = p.Heading,
                    Body = p.Body,
                });
            foreach (var g in info.Glyphs)
                pages.Add(new UI.ReaderPage
                {
                    GlyphId = g,
                    Heading = lore.Name(g),
                    Body = lore.How(g) ?? lore.Text(g),
                    Note = state.Knows(g) ? "Ya conocías este glifo." : null,
                    Tip = lore.Tip(g),
                    Related = Minis(lore, lore.Related(g)),
                    Examples = Examples(g),
                });
            foreach (var id in info.Spells)
            {
                var spell = SpellCatalog.Shared?.Get(id);
                pages.Add(new UI.ReaderPage
                {
                    Kicker = spell != null ? $"{spell.ElementName} · dificultad {spell.Difficulty}" : null,
                    Heading = SpellName(id),
                    Strokes = spell != null ? SealStrokes(spell) : null,
                    Body = spell != null ? $"{spell.Description}\n\n{spell.HowTo}" : "",
                    Tip = spell != null && !string.IsNullOrEmpty(spell.Hint) ? spell.Hint : null,
                    Related = spell != null ? GlyphMinis(lore, spell.GlyphIds()) : null,
                });
            }
            foreach (var id in info.Portals)
            {
                PortalDefinition portal = PortalKnowledge.Shared?.Find(id);
                pages.Add(new UI.ReaderPage
                {
                    Kicker = "Camino",
                    Heading = PortalName(id),
                    Strokes = portal != null ? PortalStrokes(portal) : null,
                    Related = portal != null && portal.Identity.IsValid ? GlyphMinis(lore, IdentityIds(portal)) : null,
                    Body = portal == null ? "" : "Para llegar hasta acá, girá los anillos de otro portal hasta:\n\n" + IdentityText(portal) +
                        "\n\nEl sigilo va al centro del sello y los signos sobre el anillo.",
                });
            }
            pages.Add(BuildClosing(info, lore, state));
            foreach (var pg in pages) { pg.Accent = info.Color; pg.HasAccent = true; pg.EmblemGlyph = info.Emblem; }
            return pages;
        }

        /// <summary>Ultima hoja: «Lo que aprendiste» con lo del libro dibujado en miniatura, un consejo y el libro que sigue.</summary>
        private UI.ReaderPage BuildClosing(BookInfo info, GlyphLore lore, DiscoveryState state)
        {
            bool read = state.HasRead(bookId);
            var minis = new List<UI.ReaderMini>();
            string what, tail;
            if (info.Portals.Count > 0)
            {
                what = "los caminos anotados";
                tail = "Al aprender este conocimiento, los caminos quedan en la sección Portales de tu grimorio. Es solo una guía: cualquier combinación se puede probar.";
                foreach (var id in info.Portals)
                {
                    PortalDefinition portal = PortalKnowledge.Shared?.Find(id);
                    if (minis.Count < 4) minis.Add(new UI.ReaderMini { Strokes = portal != null ? PortalStrokes(portal) : null, Label = PortalName(id) });
                }
            }
            else if (info.Spells.Count > 0)
            {
                what = "los hechizos del libro";
                tail = read ? "Ya los conocías. Podés repasarlos en la sección Hechizos de tu grimorio."
                    : "Al aprender este conocimiento, los hechizos pasan a la sección Hechizos de tu grimorio, con el dibujo del sello y cómo hacerlo.";
                foreach (var id in info.Spells)
                {
                    var spell = SpellCatalog.Shared?.Get(id);
                    if (minis.Count < 4) minis.Add(new UI.ReaderMini { Strokes = spell != null ? SealStrokes(spell) : null, Label = SpellName(id) });
                }
            }
            else if (info.Glyphs.Count == 0)
            {
                return new UI.ReaderPage
                {
                    CoverTitle = "Lo que aprendiste",
                    CoverSubtitle = info.Title,
                    Kicker = "Para practicar",
                    Heading = "Ahora, a dibujar",
                    Body = "Seguí los atriles: calcá el sigilo, el símbolo y el círculo, aprendé a borrar y, en el último, juntá todo en un sello de verdad." + NextBookText(info, lore),
                    Tip = info.Outro,
                };
            }
            else
            {
                int unknown = 0;
                foreach (var g in info.Glyphs) if (!state.Knows(g)) unknown++;
                what = "los glifos del libro";
                tail = unknown > 0
                    ? $"Al aprender este conocimiento, {(unknown == 1 ? "el glifo nuevo pasa" : $"los {unknown} glifos nuevos pasan")} a tu grimorio. Desde ahí podés repasarlos y cargarlos en un sello."
                    : "Ya los conocías todos. Podés repasarlos en tu grimorio.";
                foreach (var g in info.Glyphs) if (minis.Count < 4) minis.Add(new UI.ReaderMini { GlyphId = g, Label = lore.Name(g) });
            }
            return new UI.ReaderPage
            {
                CoverTitle = "Lo que aprendiste",
                CoverSubtitle = info.Title,
                Related = minis,
                Kicker = "Para seguir",
                Heading = read ? $"Repasaste {what}" : $"Ya tenés {what}",
                Body = tail + NextBookText(info, lore),
                Tip = info.Outro,
            };
        }

        private string NextBookText(BookInfo info, GlyphLore lore)
        {
            int n = Number;
            return n > 0 && n < lore.Books.Count ? $"\n\nEl próximo libro de la biblioteca: «{lore.Books[n].Title}»." : "";
        }

        /// <summary>Hasta dos hechizos del catalogo que usan este glifo, dibujados como sello.</summary>
        /// <summary>Indice ilustrado: un dibujito por cada glifo, hechizo o camino del libro (hasta cuatro).</summary>
        private static List<UI.ReaderMini> ContentsMinis(BookInfo info, GlyphLore lore)
        {
            var list = new List<UI.ReaderMini>();
            foreach (var g in info.Glyphs) if (list.Count < 4) list.Add(new UI.ReaderMini { GlyphId = g, Label = lore.Name(g) });
            foreach (var id in info.Spells)
            {
                var spell = SpellCatalog.Shared?.Get(id);
                if (list.Count < 4 && spell != null) list.Add(new UI.ReaderMini { Strokes = SealStrokes(spell), Label = spell.Name });
            }
            foreach (var id in info.Portals)
            {
                PortalDefinition portal = PortalKnowledge.Shared?.Find(id);
                if (list.Count < 4 && portal != null) list.Add(new UI.ReaderMini { Strokes = PortalStrokes(portal), Label = PortalName(id) });
            }
            return list.Count > 0 ? list : null;
        }

        private static List<UI.ReaderMini> Examples(string glyph)
        {
            var cat = SpellCatalog.Shared;
            if (cat == null) return null;
            List<UI.ReaderMini> list = null;
            foreach (var spell in cat.All)
            {
                bool uses = false;
                foreach (var id in spell.GlyphIds()) if (id == glyph) { uses = true; break; }
                if (!uses) continue;
                var strokes = SealStrokes(spell);
                if (strokes == null) continue;
                (list ??= new List<UI.ReaderMini>()).Add(new UI.ReaderMini { Strokes = strokes, Label = spell.Name });
                if (list.Count >= 2) break;
            }
            return list;
        }

        private static IEnumerable<string> IdentityIds(PortalDefinition portal)
        {
            yield return portal.Identity.Sigil;
            foreach (string s in portal.Identity.Signs) yield return s;
        }

        /// <summary>Los glifos distintos que usa un sello, en miniatura (hasta cuatro).</summary>
        private static List<UI.ReaderMini> GlyphMinis(GlyphLore lore, IEnumerable<string> ids)
        {
            var list = new List<UI.ReaderMini>();
            var seen = new HashSet<string>();
            foreach (var id in ids)
                if (!string.IsNullOrEmpty(id) && list.Count < 4 && seen.Add(id)) list.Add(new UI.ReaderMini { GlyphId = id, Label = lore.Name(id) });
            return list.Count > 0 ? list : null;
        }

        private static List<UI.ReaderMini> Minis(GlyphLore lore, string[] ids)
        {
            if (ids == null || ids.Length == 0) return null;
            var list = new List<UI.ReaderMini>(ids.Length);
            foreach (var id in ids) list.Add(new UI.ReaderMini { GlyphId = id, Label = lore.Name(id) });
            return list;
        }

        private static string SpellName(string id) => SpellCatalog.Shared?.Get(id)?.Name ?? id;

        /// <summary>
        /// Sello completo de un hechizo (sigilo, signos y anillo) en [0,1] para la pagina izquierda del lector (KI-208).
        /// Mismos trazos que la seccion Hechizos del grimorio (<see cref="SpellStrokeBuilder"/>).
        /// </summary>
        private static List<List<Vector2>> SealStrokes(SpellDef def)
        {
            var dictionary = UI.BookReaderUI.Dictionary;
            if (dictionary == null) return null;
            List<List<Vector2>> ring = SpellStrokeBuilder.Build(def, id => dictionary.Dictionary.Get(id)?.TemplateStrokes);
            return BookSealMath.ToUnitSquare(ring);
        }

        /// <summary>Sello de un portal: su sigilo al centro y sus signos repartidos sobre el anillo (KI-208).</summary>
        private static List<List<Vector2>> PortalStrokes(PortalDefinition portal)
        {
            if (!portal.Identity.IsValid) return null;
            var def = new SpellDef { Sigil = portal.Identity.Sigil };
            string[] signs = portal.Identity.Signs;
            for (int i = 0; i < signs.Length; i++) def.Signs.Add(new SpellSign(signs[i], BookSealMath.SignAngle(i, signs.Length), 0f));
            return SealStrokes(def);
        }

        private static string PortalName(string id) => PortalKnowledge.Shared?.Find(id)?.DisplayName ?? id;

        /// <summary>"Sigilo + signo + signo" con los nombres del grimorio.</summary>
        internal static string IdentityText(PortalDefinition portal)
        {
            var lore = Discovery.Instance != null ? Discovery.Instance.Lore : null;
            string sigil = lore != null ? lore.Name(portal.Identity.Sigil) : portal.Identity.Sigil;
            var signs = new List<string>();
            foreach (string s in portal.Identity.Signs) signs.Add(lore != null ? lore.Name(s) : s);
            return sigil + "  +  " + string.Join("  +  ", signs);
        }

        private void Learn()
        {
            var info = Info;
            if (info == null || Discovery.Instance == null) return;
            bool wasRead = Discovery.Instance.State.HasRead(bookId);
            if (wasRead) return;
            int learned = Discovery.Instance.Read(info);
            // Libro de hechizos: aprender = leerlo (el grimorio desbloquea sus hechizos por libro leido).
            if (info.Spells.Count > 0) learned = wasRead ? 0 : info.Spells.Count;
            if (info.Portals.Count > 0) learned = wasRead ? 0 : info.Portals.Count;
            var names = info.Portals.Count > 0
                ? string.Join(", ", info.Portals.ConvertAll(PortalName))
                : info.Spells.Count > 0
                ? string.Join(", ", info.Spells.ConvertAll(SpellName))
                : string.Join(", ", info.Glyphs.ConvertAll(g => Discovery.Instance.Lore.Name(g)));
            // ui25-textos (A8): sin la T, que es de PC.
            string where = info.Portals.Count > 0 ? "la sección Portales del grimorio" : info.Spells.Count > 0 ? "la sección Hechizos del grimorio" : "el grimorio";
            DiagnosticBus.OnDiagnosticsUpdated?.Invoke(learned > 0
                ? $"<b>[Libro] {info.Title}</b>\nAprendiste: {names}. Abrí {where} para verlos."
                : $"<b>[Libro] {info.Title}</b>\nYa conocías: {names}.");
            BookRead?.Invoke(this, learned);
        }
    }
}

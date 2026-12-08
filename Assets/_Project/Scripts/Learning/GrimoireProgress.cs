using System;
using System.Collections.Generic;

namespace SpellSimulator.Learning
{
    /// <summary>Cuantos se conocen de cuantos hay (glifos, hechizos, caminos o libros leidos).</summary>
    public readonly struct GrimoireTally
    {
        public readonly int Known, Total;

        public GrimoireTally(int known, int total)
        {
            Known = known;
            Total = total;
        }

        /// <summary>Fraccion 0..1 (0 si no hay ninguno).</summary>
        public float Fraction => Total > 0 ? Known / (float)Total : 0f;
    }

    /// <summary>De donde viene un glifo aprendido (pagina del glifo, «Aprendido en»).</summary>
    public enum LearnedSource { Starting, Book, Drawing }

    /// <summary>
    /// Progreso del grimorio (rework E1): contadores, que libro ensena lo que falta, «Aprendido en», «Aparece en» y el proximo libro
    /// para seguir aprendiendo. Logica pura sobre la data de <see cref="GlyphLore"/> (libros) y <see cref="SpellDef"/>; el estado se
    /// pasa como predicados (<see cref="DiscoveryState.Knows"/>, <see cref="DiscoveryState.HasRead"/>...). Se usa al cambiar de pagina,
    /// nunca por cuadro.
    /// </summary>
    public static class GrimoireProgress
    {
        /// <summary>Cuenta cuantos ids cumplen <paramref name="known"/>.</summary>
        public static GrimoireTally Tally(IEnumerable<string> ids, Func<string, bool> known)
        {
            int k = 0, n = 0;
            if (ids == null) return new GrimoireTally(0, 0);
            foreach (string id in ids)
            {
                n++;
                if (known != null && known(id)) k++;
            }
            return new GrimoireTally(k, n);
        }

        /// <summary>Libros leidos de todos los libros.</summary>
        public static GrimoireTally Books(IReadOnlyList<BookInfo> books, Func<string, bool> hasRead)
        {
            int k = 0, n = books != null ? books.Count : 0;
            for (int i = 0; i < n; i++)
                if (hasRead != null && hasRead(books[i].Id)) k++;
            return new GrimoireTally(k, n);
        }

        /// <summary>Primer libro (en el orden de glifos.json) que ensena ese glifo; null si ninguno.</summary>
        public static BookInfo BookTeachingGlyph(IReadOnlyList<BookInfo> books, string glyph) =>
            FirstBook(books, glyph, b => b.Glyphs);

        /// <summary>Primer libro que ensena ese hechizo; null si ninguno (inicial o propio).</summary>
        public static BookInfo BookTeachingSpell(IReadOnlyList<BookInfo> books, string spellId) =>
            FirstBook(books, spellId, b => b.Spells);

        /// <summary>Primer libro que anota ese portal; null si ninguno.</summary>
        public static BookInfo BookNotingPortal(IReadOnlyList<BookInfo> books, string portalId) =>
            FirstBook(books, portalId, b => b.Portals);

        /// <summary>
        /// «Aprendido en»: inicial si estaba entre los glifos de arranque; si no, el primer libro LEIDO que lo ensena; si no, se
        /// descubrio dibujandolo. (El estado no guarda la fuente: si se dibujo y despues se leyo su libro, dice el libro.)
        /// </summary>
        public static LearnedSource LearnedIn(string glyph, ICollection<string> starting, IReadOnlyList<BookInfo> books,
            Func<string, bool> hasRead, out BookInfo book)
        {
            book = null;
            if (starting != null && starting.Contains(glyph)) return LearnedSource.Starting;
            if (books != null)
                for (int i = 0; i < books.Count; i++)
                    if (books[i].Glyphs.Contains(glyph) && hasRead != null && hasRead(books[i].Id))
                    {
                        book = books[i];
                        return LearnedSource.Book;
                    }
            return LearnedSource.Drawing;
        }

        /// <summary>«Aparece en»: hechizos de <paramref name="spells"/> que usan el glifo, en su orden. Llena <paramref name="result"/> (se limpia).</summary>
        public static void SpellsUsing(string glyph, IReadOnlyList<SpellDef> spells, List<SpellDef> result)
        {
            result.Clear();
            if (spells == null || string.IsNullOrEmpty(glyph)) return;
            for (int i = 0; i < spells.Count; i++)
            {
                SpellDef s = spells[i];
                if (s == null) continue;
                if (s.Sigil == glyph) { result.Add(s); continue; }
                for (int k = 0; k < s.Signs.Count; k++)
                    if (s.Signs[k].Id == glyph) { result.Add(s); break; }
            }
        }

        /// <summary>Cuantas cosas nuevas (glifos, hechizos o caminos que todavia no se conocen) ensenaria ese libro.</summary>
        public static int NewIn(BookInfo book, Func<string, bool> knowsGlyph, Func<string, bool> knowsSpell, Func<string, bool> knowsPortal)
        {
            if (book == null) return 0;
            return CountUnknown(book.Glyphs, knowsGlyph) + CountUnknown(book.Spells, knowsSpell) + CountUnknown(book.Portals, knowsPortal);
        }

        /// <summary>
        /// «Para seguir aprendiendo»: el primer libro sin leer que ensena algo nuevo; si todos los sin leer repiten lo sabido, el primero
        /// sin leer; null si se leyeron todos.
        /// </summary>
        public static BookInfo NextBook(IReadOnlyList<BookInfo> books, Func<string, bool> hasRead,
            Func<string, bool> knowsGlyph, Func<string, bool> knowsSpell, Func<string, bool> knowsPortal)
        {
            if (books == null) return null;
            BookInfo firstUnread = null;
            for (int i = 0; i < books.Count; i++)
            {
                BookInfo b = books[i];
                if (hasRead != null && hasRead(b.Id)) continue;
                if (firstUnread == null) firstUnread = b;
                if (NewIn(b, knowsGlyph, knowsSpell, knowsPortal) > 0) return b;
            }
            return firstUnread;
        }

        private static BookInfo FirstBook(IReadOnlyList<BookInfo> books, string id, Func<BookInfo, List<string>> list)
        {
            if (books == null || string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < books.Count; i++)
                if (list(books[i]).Contains(id)) return books[i];
            return null;
        }

        private static int CountUnknown(List<string> ids, Func<string, bool> known)
        {
            int n = 0;
            for (int i = 0; i < ids.Count; i++)
                if (known == null || !known(ids[i])) n++;
            return n;
        }
    }
}

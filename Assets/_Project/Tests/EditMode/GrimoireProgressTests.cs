using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Learning;

namespace SpellSimulator.Tests
{
    public class GrimoireProgressTests
    {
        private static BookInfo Book(string id, string[] glyphs = null, string[] spells = null, string[] portals = null)
        {
            var b = new BookInfo { Id = id, Title = id };
            if (glyphs != null) b.Glyphs.AddRange(glyphs);
            if (spells != null) b.Spells.AddRange(spells);
            if (portals != null) b.Portals.AddRange(portals);
            return b;
        }

        private static List<BookInfo> Library() => new List<BookInfo>
        {
            Book("elements", new[] { "fire", "water", "earth" }),
            Book("movement", new[] { "column", "pull" }),
            Book("fire-spells", spells: new[] { "flame_shot" }),
            Book("roads", portals: new[] { "tower" }),
        };

        [Test]
        public void Tally_CuentaConocidosYTotal()
        {
            var known = new HashSet<string> { "fire", "column" };
            GrimoireTally t = GrimoireProgress.Tally(new[] { "fire", "water", "column", "pull" }, known.Contains);
            Assert.AreEqual(2, t.Known);
            Assert.AreEqual(4, t.Total);
            Assert.AreEqual(0.5f, t.Fraction, 1e-5f);
            Assert.AreEqual(0f, GrimoireProgress.Tally(null, known.Contains).Fraction);
        }

        [Test]
        public void Books_CuentaLeidos()
        {
            var read = new HashSet<string> { "roads" };
            GrimoireTally t = GrimoireProgress.Books(Library(), read.Contains);
            Assert.AreEqual(1, t.Known);
            Assert.AreEqual(4, t.Total);
        }

        [Test]
        public void LibroQueEnsena_GlifoHechizoYPortal()
        {
            var lib = Library();
            Assert.AreEqual("movement", GrimoireProgress.BookTeachingGlyph(lib, "pull").Id);
            Assert.AreEqual("fire-spells", GrimoireProgress.BookTeachingSpell(lib, "flame_shot").Id);
            Assert.AreEqual("roads", GrimoireProgress.BookNotingPortal(lib, "tower").Id);
            Assert.IsNull(GrimoireProgress.BookTeachingGlyph(lib, "light"));
            Assert.IsNull(GrimoireProgress.BookTeachingGlyph(null, "fire"));
        }

        [Test]
        public void AprendidoEn_InicialLibroLeidoODibujando()
        {
            var lib = Library();
            var starting = new List<string> { "fire" };
            var read = new HashSet<string> { "movement" };
            Assert.AreEqual(LearnedSource.Starting, GrimoireProgress.LearnedIn("fire", starting, lib, read.Contains, out _));
            Assert.AreEqual(LearnedSource.Book, GrimoireProgress.LearnedIn("pull", starting, lib, read.Contains, out BookInfo b));
            Assert.AreEqual("movement", b.Id);
            // Lo ensena un libro que NO se leyo: se descubrio dibujando.
            Assert.AreEqual(LearnedSource.Drawing, GrimoireProgress.LearnedIn("water", starting, lib, read.Contains, out BookInfo none));
            Assert.IsNull(none);
        }

        [Test]
        public void AparecenEn_HechizosQueUsanElGlifo()
        {
            var a = new SpellDef { Id = "a", Sigil = "fire" };
            a.Signs.Add(new SpellSign("column", 0f, 0f));
            var b = new SpellDef { Id = "b", Sigil = "water" };
            b.Signs.Add(new SpellSign("column", 0f, 0f));
            b.Signs.Add(new SpellSign("column", 180f, 0f));
            var c = new SpellDef { Id = "c", Sigil = "earth" };
            var result = new List<SpellDef> { c };
            GrimoireProgress.SpellsUsing("column", new List<SpellDef> { a, b, c }, result);
            CollectionAssert.AreEqual(new[] { a, b }, result); // sin repetir b aunque tenga dos columnas; limpia lo que habia
            GrimoireProgress.SpellsUsing("fire", new List<SpellDef> { a, b, c }, result);
            CollectionAssert.AreEqual(new[] { a }, result);
        }

        [Test]
        public void ProximoLibro_ElPrimeroSinLeerConAlgoNuevo()
        {
            var lib = Library();
            var read = new HashSet<string>();
            var glyphs = new HashSet<string> { "fire", "water", "earth" }; // ya sabe todo lo de «elements»
            var spells = new HashSet<string>();
            var portals = new HashSet<string>();
            Assert.AreEqual("movement", GrimoireProgress.NextBook(lib, read.Contains, glyphs.Contains, spells.Contains, portals.Contains).Id);
            Assert.AreEqual(2, GrimoireProgress.NewIn(lib[1], glyphs.Contains, spells.Contains, portals.Contains));
        }

        [Test]
        public void ProximoLibro_SinNadaNuevoDevuelveElPrimeroSinLeer_YNullSiLeyoTodo()
        {
            var lib = Library();
            var all = new HashSet<string> { "fire", "water", "earth", "column", "pull", "flame_shot", "tower" };
            var read = new HashSet<string> { "elements" };
            Assert.AreEqual("movement", GrimoireProgress.NextBook(lib, read.Contains, all.Contains, all.Contains, all.Contains).Id);
            read.UnionWith(new[] { "movement", "fire-spells", "roads" });
            Assert.IsNull(GrimoireProgress.NextBook(lib, read.Contains, all.Contains, all.Contains, all.Contains));
        }

        [Test]
        public void Layout_PaginasYCeldas()
        {
            Assert.AreEqual(1, GrimoireLayout.PageCount(0, 9));
            Assert.AreEqual(3, GrimoireLayout.PageCount(27, 9));
            Assert.AreEqual(4, GrimoireLayout.PageCount(28, 9));
            Assert.AreEqual(2, GrimoireLayout.PageOf(18, 9));

            // 3x3 en 0.21 m de ancho, de 0.09 a -0.12: celdas de 0.07 x 0.07.
            Vector2 first = GrimoireLayout.GridCell(0, 3, 3, 0.21f, 0.09f, -0.12f);
            Vector2 center = GrimoireLayout.GridCell(4, 3, 3, 0.21f, 0.09f, -0.12f);
            Vector2 nextPage = GrimoireLayout.GridCell(9, 3, 3, 0.21f, 0.09f, -0.12f);
            Assert.AreEqual(-0.07f, first.x, 1e-5f);
            Assert.AreEqual(0.055f, first.y, 1e-5f);
            Assert.AreEqual(0f, center.x, 1e-5f);
            Assert.AreEqual(-0.015f, center.y, 1e-5f);
            Assert.AreEqual(first, nextPage); // la celda 9 es la primera de la pagina siguiente
            Vector2 size = GrimoireLayout.GridCellSize(3, 3, 0.21f, 0.09f, -0.12f, 0.006f);
            Assert.AreEqual(0.064f, size.x, 1e-5f);
        }

        [Test]
        public void Layout_FilasQueEntran()
        {
            Assert.AreEqual(0.04f, GrimoireLayout.FitStep(0.1f, -0.1f, 3, 0.04f), 1e-5f);   // sobra lugar: paso maximo
            Assert.AreEqual(0.025f, GrimoireLayout.FitStep(0.1f, -0.1f, 9, 0.04f), 1e-5f);  // no entran: se aprietan
            Assert.AreEqual(0.02f, GrimoireLayout.RowY(0.1f, 0.04f, 2), 1e-5f);
        }
    }
}

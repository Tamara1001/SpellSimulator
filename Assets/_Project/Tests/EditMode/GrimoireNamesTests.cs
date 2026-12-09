using System.Collections.Generic;
using NUnit.Framework;
using SpellSimulator.Learning;

namespace SpellSimulator.Tests
{
    /// <summary>ui25: nombres sugeridos para renombrar un hechizo propio sin teclado (VR) y filas de botones del grimorio sin superponerse.</summary>
    public class GrimoireNamesTests
    {
        [Test]
        public void Sugerencias_SonDelElemento_DistintasYEntranEnElLargo()
        {
            List<string> names = GrimoireNames.Suggestions("fire", "Fuego propio", null, 6);
            Assert.AreEqual(6, names.Count);
            Assert.AreEqual("Llama", names[0], "primero los sustantivos solos");
            Assert.AreEqual(names.Count, new HashSet<string>(names).Count);
            foreach (string n in names)
            {
                Assert.LessOrEqual(n.Length, SpellLibrary.MaxNameLength);
                Assert.AreEqual(n, SpellLibrary.CleanName(n), "el nombre pasa tal cual por CleanName");
            }
        }

        [Test]
        public void Sugerencias_SaltanElNombreActualYLosUsados_SinMayusculas()
        {
            List<string> names = GrimoireNames.Suggestions("water", "ola", new[] { "MAREA", "Lluvia" }, 3);
            CollectionAssert.AreEqual(new[] { "Rocío", "Torrente", "Manantial" }, names);
        }

        [Test]
        public void Sugerencias_PaginanYDanLaVuelta()
        {
            int total = GrimoireNames.Total("wind");
            int pages = (total + 5) / 6;
            List<string> first = GrimoireNames.Suggestions("wind", null, null, 6, 0);
            List<string> second = GrimoireNames.Suggestions("wind", null, null, 6, 1);
            foreach (string n in second) CollectionAssert.DoesNotContain(first, n, "dos páginas seguidas repiten nombres");
            CollectionAssert.AreEqual(first, GrimoireNames.Suggestions("wind", null, null, 6, pages), "la página siguiente a la última es la primera");
            CollectionAssert.AreEqual(GrimoireNames.Suggestions("wind", null, null, 6, pages - 1), GrimoireNames.Suggestions("wind", null, null, 6, -1));
        }

        [Test]
        public void ElementoDesconocido_UsaNombresGenericos()
        {
            Assert.AreEqual("Conjuro", GrimoireNames.Suggestions("void", null, null, 1)[0]);
            Assert.AreEqual("Conjuro", GrimoireNames.Suggestions(null, null, null, 1)[0]);
            CollectionAssert.IsEmpty(GrimoireNames.Suggestions("fire", null, null, 0));
        }

        [Test]
        public void FilaDeBotones_NoSeSuperponeNiSaleDelAncho()
        {
            const float width = 0.22f, gap = 0.008f, maxWidth = 0.094f, center = 0f;
            for (int count = 1; count <= 4; count++)
            {
                float w = GrimoireLayout.RowButtonWidth(count, width, gap, maxWidth);
                Assert.LessOrEqual(w, maxWidth + 1e-6f);
                float left = GrimoireLayout.RowButtonX(0, count, w, gap, center) - w / 2f;
                float right = GrimoireLayout.RowButtonX(count - 1, count, w, gap, center) + w / 2f;
                Assert.GreaterOrEqual(left, center - width / 2f - 1e-6f, $"{count} botones: se sale por la izquierda");
                Assert.LessOrEqual(right, center + width / 2f + 1e-6f, $"{count} botones: cruza el lomo");
                Assert.AreEqual(-left, right, 1e-6f, "el grupo queda centrado");
                for (int i = 0; i + 1 < count; i++)
                {
                    float a = GrimoireLayout.RowButtonX(i, count, w, gap, center) + w / 2f;
                    float b = GrimoireLayout.RowButtonX(i + 1, count, w, gap, center) - w / 2f;
                    Assert.AreEqual(gap, b - a, 1e-6f, $"{count} botones: {i} y {i + 1} se pisan");
                }
            }
        }

        [Test]
        public void FilaDeBotones_PocosBotonesNoSeEstiran()
        {
            Assert.AreEqual(0.094f, GrimoireLayout.RowButtonWidth(1, 0.22f, 0.008f, 0.094f), 1e-6f);
            Assert.AreEqual(0f, GrimoireLayout.RowButtonWidth(0, 0.22f, 0.008f, 0.094f));
            Assert.AreEqual((0.22f - 0.016f) / 3f, GrimoireLayout.RowButtonWidth(3, 0.22f, 0.008f, 0.094f), 1e-6f);
        }
    }
}

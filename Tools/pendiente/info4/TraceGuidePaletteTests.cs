using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>Paleta unica de la tinta guia de los tutoriales (Docs/TRAZA_UNIFICADA_PLAN.md).</summary>
    public class TraceGuidePaletteTests
    {
        private static readonly Color[] Guides =
        {
            TraceGuidePalette.Earth, TraceGuidePalette.Fire, TraceGuidePalette.Water,
            TraceGuidePalette.Wind, TraceGuidePalette.Light, TraceGuidePalette.Crystal,
        };

        private static float Dist(Color a, Color b) => Mathf.Sqrt((a.r - b.r) * (a.r - b.r) + (a.g - b.g) * (a.g - b.g) + (a.b - b.b) * (a.b - b.b));

        [Test]
        public void CadaGuia_EsMasOscuraQueElPapel_EnLosTresCanales()
        {
            Color p = TraceGuidePalette.Paper;
            foreach (Color c in Guides)
            {
                Assert.Less(c.r, p.r - 0.03f, c.ToString());
                Assert.Less(c.g, p.g - 0.03f, c.ToString());
                Assert.Less(c.b, p.b - 0.03f, c.ToString());
                Assert.That(TraceGuidePalette.Luminance(c), Is.InRange(0.4f, 0.75f), "tono medio: " + c);
            }
        }

        [Test]
        public void NingunaGuia_SeConfundeConUnaTintaDelJugador()
        {
            Color pen = new Color(0.12f, 0.08f, 0.06f);   // ToolDefinition.fullInkColor
            Color[] inks = { pen, InkKindInfo.Color(InkKind.Normal), InkKindInfo.Color(InkKind.Powerful), InkKindInfo.Color(InkKind.Resistant) };
            foreach (Color c in Guides)
                foreach (Color ink in inks)
                    Assert.GreaterOrEqual(Dist(c, ink), 0.3f, c + " contra la tinta " + ink);
        }

        [Test]
        public void LasGuias_SeDistinguenEntreSi()
        {
            for (int i = 0; i < Guides.Length; i++)
                for (int j = i + 1; j < Guides.Length; j++)
                    Assert.GreaterOrEqual(Dist(Guides[i], Guides[j]), 0.2f, Guides[i] + " / " + Guides[j]);
        }

        [Test]
        public void ColorPorSigilo_YLeccionDeLosCalcos()
        {
            Assert.AreEqual(TraceGuidePalette.Wind, TraceGuidePalette.For("wind-directs-air"));
            Assert.AreEqual(TraceGuidePalette.Earth, TraceGuidePalette.For("earth"));
            Assert.AreEqual(TraceGuidePalette.Neutral, TraceGuidePalette.For("magic-circle"));
            Assert.AreEqual(TraceGuidePalette.Neutral, TraceGuidePalette.For(null));
            Assert.AreEqual("earth", TraceGuidePalette.LessonOfGlyph("column"), "la columna del piso 1 es de la leccion de tierra");
            Assert.AreEqual("earth", TraceGuidePalette.LessonOfGlyph("ring"));
            Assert.AreEqual("fire", TraceGuidePalette.LessonOfGlyph("fire"));
        }
    }
}

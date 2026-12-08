using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using SpellSimulator.Canvas;
using SpellSimulator.Casting;
using SpellSimulator.Glyphs;
using SpellSimulator.Interfaces;
using SpellSimulator.Player;
using SpellSimulator.Rendering;

namespace SpellSimulator.Learning
{
    /// <summary>Grimorio (ver Grimoire.cs): parte «Navigation».</summary>
    public partial class Grimoire
    {
        // ---------------------------------------------------------------- navegacion

        /// <summary>Flechas / rueda: pasa de glifo, de pagina del indice o de hoja de la seccion.</summary>
        private void Step(int delta)
        {
            switch (screen)
            {
                case GrimoireScreen.GlyphDetail:
                {
                    int i = glyphs.IndexOf(glyph);
                    int n = i + delta;
                    if (i >= 0 && n >= 0 && n < glyphs.Count) Go(GrimoireScreen.GlyphDetail, glyphs[n]);
                    break;
                }
                case GrimoireScreen.GlyphIndex:
                {
                    int next = indexPage + delta;
                    if (next >= 0 && next < IndexPageCount()) { indexPage = next; Go(GrimoireScreen.GlyphIndex); }
                    break;
                }
                case GrimoireScreen.SpellDetail:
                {
                    int i = spells.IndexOf(spell);
                    int n = i + delta;
                    if (i >= 0 && n >= 0 && n < spells.Count) { spell = spells[n]; spellPage = n / SpellsPerPage; Go(GrimoireScreen.SpellDetail); }
                    break;
                }
                case GrimoireScreen.Spells:
                {
                    int next = spellPage + delta;
                    if (next >= 0 && next < SpellPageCount()) { spellPage = next; Go(GrimoireScreen.Spells); }
                    break;
                }
                case GrimoireScreen.Magic:
                case GrimoireScreen.Seals:
                case GrimoireScreen.Controls:
                {
                    int next = spread + delta;
                    if (next >= 0 && next < Spreads(screen).Length) { spread = next; Go(screen); }
                    break;
                }
            }
        }

        /// <summary>Cambia de pantalla y avisa (sonido de pasar pagina).</summary>
        private void Go(GrimoireScreen next, string id = null)
        {
            if (next != screen && (next == GrimoireScreen.Magic || next == GrimoireScreen.Seals || next == GrimoireScreen.Controls)) spread = 0;
            Show(next, id);
            PageTurned?.Invoke();
        }

        /// <summary>Abre una pantalla desde codigo (harness / tests). No suena.</summary>
        public void ShowScreen(GrimoireScreen next, int sheet = 0)
        {
            spread = Mathf.Max(0, sheet);
            indexPage = Mathf.Max(0, sheet);
            spellPage = Mathf.Max(0, sheet);
            if (next == GrimoireScreen.SpellDetail) { RefreshSpells(); spell = spells.Count > 0 ? spells[Mathf.Min(sheet, spells.Count - 1)] : null; if (spell == null) next = GrimoireScreen.Spells; }
            if (IsOpen) Show(next, next == GrimoireScreen.GlyphDetail && glyphs.Count > 0 ? glyphs[0] : null);
        }

        private static GrimoireSpread[] Spreads(GrimoireScreen s) =>
            s == GrimoireScreen.Magic ? GrimoireTexts.Magic : s == GrimoireScreen.Seals ? GrimoireTexts.Seals : GrimoireTexts.Controls;

        private int IndexPageCount() => Mathf.Max(1, Mathf.CeilToInt((glyphs.Count + CircleExtraSlots()) / (float)IndexPageSize));

        /// <summary>El Circulo Magico (siempre primero) ocupa 2 casillas de la grilla: 1 casilla extra.</summary>
        private int CircleExtraSlots() => glyphs.Count > 0 && glyphs[0] == Casting.StampPattern.MagicCircleId ? 1 : 0;

        /// <summary>Casilla de la grilla (0-based, 2 columnas) donde empieza el glifo k.</summary>
        private int SlotOf(int k) => k == 0 ? 0 : k + CircleExtraSlots();

        /// <summary>Glifos descubiertos: sigilos primero y despues signos, en el orden del diccionario.</summary>
        private void RefreshGlyphs()
        {
            glyphs.Clear();
            var discovery = Discovery.Instance;
            if (discovery == null || dictionary == null) return;
            foreach (var kind in new[] { GlyphKind.Sigil, GlyphKind.Sign })
                foreach (var entry in dictionary.Dictionary.Entries)
                    if (entry.Kind == kind && discovery.State.Knows(entry.Id) && entry.TemplateStrokes.Count > 0)
                        glyphs.Add(entry.Id);
            // El Circulo Magico va primero (arriba de todo) aunque no este en el modelo ONNX.
            int circle = glyphs.IndexOf(Casting.StampPattern.MagicCircleId);
            if (circle > 0) { glyphs.RemoveAt(circle); glyphs.Insert(0, Casting.StampPattern.MagicCircleId); }
        }

        private void OnDiscovered(string glyphId, string source)
        {
            if (!IsOpen) return;
            RefreshGlyphs();
            Show(screen, glyph);
        }
    }
}

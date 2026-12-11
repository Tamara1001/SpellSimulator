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
    /// <summary>Grimorio (ver Grimoire.cs): parte «Screens».</summary>
    public partial class Grimoire
    {
        // ---------------------------------------------------------------- pantallas

        /// <summary>Dibuja una pantalla: limpia la pagina izquierda, rotula los textos y reasigna botones y adornos.</summary>
        private void Show(GrimoireScreen s, string id = null)
        {
            screen = s;
            glyph = id;
            if (renaming && s != GrimoireScreen.SpellDetail) EndRename(false);
            if (s != GrimoireScreen.SpellDetail) { deleteArmed = false; namePickFor = null; }
            leftBar.Clear();
            leftCanvas.Clear();
            strokeQueue.Clear();
            strokeIndex = 0;
            strokeBudget = 0f;
            strokeRate = 0f;
            HidePools();
            HideAvatarPreview();
            for (int side = 0; side < 2; side++)
            {
                titles[side].text = "";
                SetBody(side, "", BodyTop, BodyBottom);
            }

            switch (s)
            {
                case GrimoireScreen.Menu: ShowMenu(); return;
                case GrimoireScreen.Magic:
                case GrimoireScreen.Seals: ShowSpread(s); break;
                case GrimoireScreen.GlyphIndex: ShowIndex(); break;
                case GrimoireScreen.GlyphDetail: ShowDetail(id); break;
                case GrimoireScreen.Character: ShowCharacter(); return;
                case GrimoireScreen.Spells: ShowSpells(); break;
                case GrimoireScreen.Portals: ShowPortals(); break;
                case GrimoireScreen.SpellDetail: ShowSpellDetail(); break;
                case GrimoireScreen.Players: ShowPlayers(); break;
            }
            PlaceMenuButton();
        }

        private void ShowMenu()
        {
            var discovery = Discovery.Instance;
            int total = discovery != null ? CountLore(discovery.Lore) : glyphs.Count;

            // Izquierda: titulo, sello animado (doble anillo + un sigilo) y una leyenda.
            SetTitle(Left, "Grimorio");
            Label(Left, 0f, BodyTop - 0.008f, ContentWidth, 0.02f, $"<i><color={GrimoireTexts.Faded}>de sellos, sigilos y signos</color></i>", SmallSize, TextAlignmentOptions.Center);
            Vector2 center = new Vector2(0.5f, 0.45f);
            QueueRing(center, 0.088f, 0.0055f);
            QueueRing(center, 0.079f, 0.0028f);
            string emblem = FirstSigil();
            if (emblem != null) QueueTemplate(dictionary.Dictionary.Get(emblem).TemplateStrokes, center, 0.1f);
            PlaceOrnament(Left, 0f, -0.123f, 0.13f);
            // ui25-textos (A5): la pista de la portada con los controles del dispositivo en uso (T y B son de PC).
            string coverHint = ControlHintProgress.Text("<i>T</i> cierra   ·   <i>B</i> a pantalla", "<i>Y</i> cierra   ·   «Fijar» lo deja quieto",
                "juntá y separá las palmas: cierra");
            Label(Left, 0f, BarY, ContentWidth, 0.024f, $"<color={GrimoireTexts.Faded}>{coverHint}</color>", SmallSize, TextAlignmentOptions.Center);

            // Derecha: indice de secciones.
            SetTitle(Right, "Índice");
            float w = ContentWidth * 0.86f, h = 0.034f;
            string n = $"<color={GrimoireTexts.Gold}>";
            RefreshSpells();
            h = 0.028f;
            int portalsKnown = KnownPortals().Count;
            Place(Right, 0f, 0.108f, w, h, $"{n}I</color>   Magia", ButtonSize, () => Go(GrimoireScreen.Magic));
            Place(Right, 0f, 0.0785f, w, h, $"{n}II</color>   Glifos   <size=75%>({glyphs.Count} de {total})</size>", ButtonSize, () => Go(GrimoireScreen.GlyphIndex));
            Place(Right, 0f, 0.049f, w, h, $"{n}III</color>   Sellos", ButtonSize, () => Go(GrimoireScreen.Seals));
            Place(Right, 0f, 0.0195f, w, h, $"{n}IV</color>   Hechizos   <size=75%>({spells.Count})</size>", ButtonSize, () => Go(GrimoireScreen.Spells));
            Place(Right, 0f, -0.010f, w, h, $"{n}V</color>   Portales   <size=75%>({portalsKnown})</size>", ButtonSize, () => Go(GrimoireScreen.Portals));
            // En partida en red: quiénes están en la sala (en VR es la única lista; en PC también está la J).
            if (Core.PlayerRoster.Available)
            {
                Core.PlayerRoster.Fill(roster);
                Place(Right, 0f, -0.0395f, w, h, $"{n}VI</color>   Jugadores   <size=75%>({roster.Count})</size>", ButtonSize, () => Go(GrimoireScreen.Players));
            }
            // Las ayudas de primeras veces y la chuleta de controles se apagan solas: este botón las vuelve a mostrar
            // (tooltips-primeras18; lo mismo que la fila de Ajustes del menú).
            if (ControlHintProgress.AnyLearned)
                Place(Right, 0f, -0.1f, w * 0.8f, 0.022f, $"<color={GrimoireTexts.Faded}>Volver a mostrar ayudas</color>", SmallSize, ShowHintsAgain);
            PlaceOrnament(Right, 0f, -0.145f, 0.1f);
        }

        private readonly List<Core.PlayerRosterEntry> roster = new List<Core.PlayerRosterEntry>(8);

        private void ShowHintsAgain()
        {
            ControlHintProgress.ResetAll();
            Hud.Notify("hints-reset", "Las ayudas se vuelven a mostrar", 3f);
            Refresh();
        }

        /// <summary>Jugadores de la sala, con su vida y sus desmayos tal como estaban al abrir la página (Volver al índice y entrar la refresca).</summary>
        private void ShowPlayers()
        {
            Core.PlayerRoster.Fill(roster);
            SetTitle(Left, "Jugadores");
            string code = Core.PlayerRoster.RoomCode;
            string codeLine = string.IsNullOrEmpty(code) ? "" : "Código de la sala: <b>" + code + "</b> (pasáselo a quien quiera entrar).\n\n";
            SetBody(Left, codeLine + "Quienes están en la sala con vos.\n\nLa vida y los desmayos son los de cuando abriste esta página: para verlos de nuevo, volvé al índice y entrá otra vez.", BodyTop, BodyBottom);
            SetTitle(Right, Core.PlayerRoster.Header(roster.Count));
            if (roster.Count == 0) return;
            SetBody(Right, Core.PlayerListMath.Text(roster, false).Replace("\n", "\n\n"), BodyTop, BodyBottom);
        }

        private List<Casting.PortalDefinition> KnownPortals() =>
            PortalKnowledge.Known(PortalKnowledge.Shared, Discovery.Instance != null ? Discovery.Instance.Lore.Books : null, bookRead);

        /// <summary>Portales anotados por los libros de caminos leidos (solo informativo, ADR-035).</summary>
        private void ShowPortals()
        {
            List<Casting.PortalDefinition> known = KnownPortals();
            int total = Discovery.Instance != null ? PortalKnowledge.Total(PortalKnowledge.Shared, Discovery.Instance.Lore.Books) : known.Count;
            SetTitle(Left, "Portales");
            SetBody(Left, GrimoireTexts.PortalsIntro(known.Count, total), BodyTop, BodyBottom);
            SetTitle(Right, "Caminos anotados");
            if (known.Count == 0) { SetBody(Right, GrimoireTexts.NoPortals, BodyTop, BodyBottom); return; }
            var text = new System.Text.StringBuilder();
            for (int k = 0; k < known.Count; k++)
            {
                if (k > 0) text.Append("\n\n");
                text.Append(GrimoireTexts.PortalEntry(known[k].DisplayName, IdentityParts(known[k], true), IdentityParts(known[k], false)));
            }
            SetBody(Right, text.ToString(), BodyTop, BodyBottom);
        }

        private static string IdentityParts(Casting.PortalDefinition portal, bool sigil)
        {
            var lore = Discovery.Instance != null ? Discovery.Instance.Lore : null;
            if (sigil) return lore != null ? lore.Name(portal.Identity.Sigil) : portal.Identity.Sigil;
            var names = new List<string>();
            foreach (string s in portal.Identity.Signs) names.Add(lore != null ? lore.Name(s) : s);
            return string.Join("  +  ", names);
        }

        private void ShowSpread(GrimoireScreen s)
        {
            GrimoireSpread[] all = Spreads(s);
            spread = Mathf.Clamp(spread, 0, all.Length - 1);
            GrimoireSpread sheet = all[spread];
            float size = BodySize;
            SetTitle(Left, sheet.LeftTitle);
            SetBody(Left, Player.PlayerInputReader.Resolve(sheet.LeftBody), BodyTop, BodyBottom, size);
            SetTitle(Right, sheet.RightTitle);
            float rightBottom = BodyBottom;
            if (s == GrimoireScreen.Seals)
            {
                // Atajo a los glifos (para cargar una estampa).
                rightBottom = -0.095f;
                Place(Right, 0f, -0.116f, ContentWidth * 0.7f, 0.03f, "Ir a Glifos", ButtonSize, () => Go(GrimoireScreen.GlyphIndex));
            }
            SetBody(Right, Player.PlayerInputReader.Resolve(sheet.RightBody), BodyTop, rightBottom, size);
            Pager(spread, all.Length, () => Step(-1), () => Step(1));
        }

        private void ShowIndex()
        {
            var discovery = Discovery.Instance;
            int total = discovery != null ? CountLore(discovery.Lore) : glyphs.Count;
            int sigils = 0;
            for (int k = 0; k < glyphs.Count; k++)
                if (dictionary.Dictionary.Get(glyphs[k]).Kind == GlyphKind.Sigil) sigils++;

            SetTitle(Left, "Glifos");
            SetBody(Left, GrimoireTexts.GlyphIntro(glyphs.Count, total, sigils, glyphs.Count - sigils), BodyTop, BodyBottom);

            int pages = IndexPageCount();
            indexPage = Mathf.Clamp(indexPage, 0, pages - 1);
            SetTitle(Right, "Descubiertos");
            if (glyphs.Count == 0)
            {
                SetBody(Right, "Aún no descubriste ningún glifo.\n\nLeé los libros de la biblioteca o dibujá bien un glifo nuevo para descubrirlo.", BodyTop, BodyBottom);
                return;
            }
            float colW = ContentWidth / 2f - 0.004f;
            for (int g = 0; g < glyphs.Count; g++)
            {
                int slot = SlotOf(g);
                if (slot / IndexPageSize != indexPage) continue;
                int k = slot % IndexPageSize;
                string id = glyphs[g];
                // Dos columnas, de arriba abajo. El Circulo Magico (g == 0, slot 0) ocupa las dos columnas.
                bool wide = g == 0 && CircleExtraSlots() == 1;
                float x = wide ? 0f : (k % IndexColumns == 0 ? -ContentWidth / 4f : ContentWidth / 4f);
                float y = 0.092f - k / IndexColumns * 0.041f;
                string name = discovery != null ? discovery.Lore.Name(id) : id;
                Place(Right, x, y, wide ? ContentWidth - 0.004f : colW, 0.031f, name, ButtonSize * (wide ? 1.05f : 0.92f), () => Go(GrimoireScreen.GlyphDetail, id));
            }
            Pager(indexPage, pages, () => Step(-1), () => Step(1));
        }

        private void ShowDetail(string id)
        {
            var discovery = Discovery.Instance;
            var entry = dictionary.Dictionary.Get(id);
            bool sigil = entry.Kind == GlyphKind.Sigil;
            string name = discovery != null ? discovery.Lore.Name(id) : id;
            string text = discovery != null ? discovery.Lore.Text(id) : "";
            int i = glyphs.IndexOf(id);

            // Izquierda: el glifo dibujandose, con su clase arriba y la posicion abajo.
            SetTitle(Left, sigil ? "Sigilo" : "Signo");
            QueueTemplate(entry.TemplateStrokes, new Vector2(0.5f, 0.5f), 0.19f);
            // Barra de abajo (ui25): «Índice» · «Glifos» (vuelve a la lista) · «Probar», repartidos sin pisarse.
            AddLeftBar("Glifos", () =>
            {
                indexPage = i >= 0 ? SlotOf(i) / IndexPageSize : 0;
                Go(GrimoireScreen.GlyphIndex);
            });
            // Laboratorio 20 (L20d): en el puesto del laboratorio, «Probar» elige este glifo en el sello del banco.
            if (CanTryGlyph(id)) AddLeftBar("Probar", () => TryGlyph(id));

            // Derecha: nombre, clase, texto y acciones.
            SetTitle(Right, name);
            string kind = sigil ? "Sigilo: elige el elemento del sello." : "Signo: da forma, tamaño o rumbo.";
            SetBody(Right, $"<i><color={GrimoireTexts.Faded}>{kind}</color></i>\n\n{text}", BodyTop, -0.09f);
            // Cargar el glifo que se ve en la estampa que se lleva en la mano.
            Place(Right, 0f, -0.112f, ContentWidth * 0.86f, 0.031f, "Cargar en el sello", ButtonSize, () =>
            {
                if (World.Stamp.Held != null) World.Stamp.Held.Load(id);
                else DebugTools.DiagnosticBus.OnDiagnosticsUpdated?.Invoke("<b>[Sello]</b> " + ControlHintProgress.Text("Agarrá un sello (E) y volvé a apretar el botón.",
                    "Agarrá un sello (gatillo de abajo) y volvé a apretar el botón.", "Agarrá un sello (cerrá la mano) y volvé a tocar el botón."));
            });
            Pager(i, glyphs.Count, () => Step(-1), () => Step(1));
        }
    }
}

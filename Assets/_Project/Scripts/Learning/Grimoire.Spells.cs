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
    /// <summary>Grimorio (ver Grimoire.cs): parte «Spells».</summary>
    public partial class Grimoire
    {
        // ---------------------------------------------------------------- hechizos (ADR-034)

        private void LoadSpells()
        {
            var texts = new List<string>();
            if (spellFiles != null)
                for (int i = 0; i < spellFiles.Length; i++)
                    if (spellFiles[i] != null) texts.Add(spellFiles[i].text);
#if UNITY_EDITOR
            // Tolerante: si nadie corrio el setup, en el Editor se leen directo de la carpeta de datos.
            if (texts.Count == 0)
                foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:TextAsset", new[] { "Assets/_Project/Data/Spells" }))
                {
                    var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                    if (asset != null) texts.Add(asset.text);
                }
#endif
            catalog = SpellCatalog.FromJsons(texts, msg => Debug.LogWarning("[Hechizos] " + msg));
            SpellCatalog.Shared = catalog;
            bookRead = IsBookRead;
            PortalKnowledge.Shared = portalsFile != null ? Casting.PortalRecipes.Load(portalsFile.text) : Casting.PortalRecipes.LoadDefault();
            library = SpellLibraryStore.Load(msg => Debug.LogWarning("[Hechizos] " + msg));
            foreach (SpellDef own in library.Items) catalog.AddPlayer(own);
        }

        private static bool IsBookRead(string book) => Discovery.Instance != null && Discovery.Instance.State.HasRead(book);

        /// <summary>Hechizos desbloqueados: los iniciales y los de libros ya leidos.</summary>
        private void RefreshSpells()
        {
            spells.Clear();
            if (catalog == null) return;
            // La copia del laboratorio lista todos los hechizos, también los que el jugador todavía no conoce.
            if (labFixed) { for (int i = 0; i < catalog.All.Count; i++) spells.Add(catalog.All[i]); }
            else catalog.Unlocked(bookRead, spells);
        }

        private int SpellPageCount() => Mathf.Max(1, Mathf.CeilToInt(spells.Count / (float)SpellsPerPage));

        /// <summary>Pista de un hechizo que todavia no se conoce; cambia al pasar de pagina de la lista.</summary>
        private string NextRumor()
        {
            if (catalog == null) return "";
            var hints = new List<string>();
            foreach (SpellDef def in catalog.All)
                if (def.Origin != SpellLibrary.PlayerOrigin && !spells.Contains(def) && !string.IsNullOrWhiteSpace(def.Hint)) hints.Add(def.Hint);
            return hints.Count == 0 ? "" : hints[Mathf.Abs(spellPage) % hints.Count];
        }

        private void ShowSpells()
        {
            RefreshSpells();
            int total = catalog != null ? catalog.All.Count : 0;
            SetTitle(Left, "Hechizos");
            SetBody(Left, GrimoireTexts.SpellIntro(spells.Count, total) + GrimoireTexts.Rumor(NextRumor()), BodyTop, BodyBottom + 0.04f);
            Place(Left, 0f, BarY + 0.04f, ContentWidth * 0.9f, BarHeight, "Guardar el último dibujo", ButtonSize * 0.9f, SaveLastCast);

            SetTitle(Right, labFixed ? "Todos los hechizos" : "Conocidos");
            if (spells.Count == 0)
            {
                SetBody(Right, GrimoireTexts.NoSpells, BodyTop, BodyBottom);
                return;
            }
            int pages = SpellPageCount();
            spellPage = Mathf.Clamp(spellPage, 0, pages - 1);
            float w = ContentWidth * 0.92f;
            for (int k = 0; k < SpellsPerPage; k++)
            {
                int index = spellPage * SpellsPerPage + k;
                if (index >= spells.Count) break;
                SpellDef def = spells[index];
                float rowY = 0.092f - k * 0.041f;
                string rowText = $"{def.Name}   <size=70%><color={GrimoireTexts.Faded}>{def.ElementName}</color></size>";
                if (labFixed)
                {
                    // Copia del laboratorio: el nombre abre la página del hechizo y «Cargar» lo pasa al banco de sellos.
                    float nameW = w * 0.68f, loadW = w * 0.3f;
                    Place(Right, -w * 0.5f + nameW * 0.5f, rowY, nameW, 0.031f, rowText, ButtonSize * 0.9f, () => { spell = def; Go(GrimoireScreen.SpellDetail); });
                    Place(Right, w * 0.5f - loadW * 0.5f, rowY, loadW, 0.031f, "Cargar", ButtonSize * 0.9f, () => RequestLabLoad(def));
                    continue;
                }
                Place(Right, 0f, rowY, w, 0.031f, rowText, ButtonSize * 0.95f, () => { spell = def; Go(GrimoireScreen.SpellDetail); });
            }
            Pager(spellPage, pages, () => Step(-1), () => Step(1));
        }

        private void ShowSpellDetail()
        {
            if (spell == null) { ShowSpells(); return; }
            int i = spells.IndexOf(spell);
            SetTitle(Left, spell.Name);
            // El sello completo dibujandose: sigilo, signos y el circulo casi cerrado al final.
            QueueSpell(spell, new Vector2(0.5f, 0.47f), SpellRadius);
            AddLeftBar("Hechizos", () =>
            {
                spellPage = i >= 0 ? i / SpellsPerPage : 0;
                Go(GrimoireScreen.Spells);
            });

            SetTitle(Right, spell.Name);
            if (spell.Origin == SpellLibrary.PlayerOrigin && renaming && virtualKeys)
            {
                ShowVirtualKeyboard();
                return;
            }
            if (spell.Origin == SpellLibrary.PlayerOrigin && namePickFor == spell)
            {
                ShowNamePicker(spell);
                return;
            }
            SetBody(Right, GrimoireTexts.SpellPage(spell), BodyTop, BodyBottom + 0.04f);
            // Cargar el hechizo completo (circulo con su hueco + glifos) en el sello que se lleva en la mano.
            SpellDef shown = spell;
            if (labFixed)
            {
                Place(Right, 0f, -0.112f, ContentWidth * 0.86f, 0.031f, "Cargar en el laboratorio", ButtonSize, () => RequestLabLoad(shown));
                Pager(i, spells.Count, () => Step(-1), () => Step(1));
                return;
            }
            Place(Right, 0f, -0.112f, ContentWidth * 0.86f, 0.031f, "Cargar en el sello", ButtonSize, () =>
            {
                if (World.Stamp.Held == null) { Hud.Notify("stampspell", "Necesitás un sello en la mano", 2.5f); return; }
                World.Stamp.Held.LoadSpell(shown.Id, shown.Name, SpellStrokeBuilder.Build(shown, TemplateOf));
            });
            if (spell.Origin == SpellLibrary.PlayerOrigin)
            {
                SpellDef own = spell;
                float rowWidth = ContentWidth * 0.86f;
                if (renaming)
                {
                    titles[Right].text = renameText + "<color=" + GrimoireTexts.Faded + ">|</color>";
                    ButtonRow(Right, -0.150f, rowWidth, rowWidth, ButtonSize * 0.85f, new (string, Action)[]
                    {
                        ("Aceptar", () => EndRename(true)),
                        ("Cancelar", () => EndRename(false)),
                    });
                    return;
                }
                // ui25 (D2, C5): «Renombrar» va al lado de «Borrar hechizo», en la misma página y en todos los modos (en VR abre la lista
                // de nombres). Antes estaba solo en PC, en la barra izquierda, cruzando el lomo encima de «Borrar».
                // Al pedir confirmación queda solo «¿Seguro? Tocá de nuevo», a todo el ancho (no entra en medio renglón).
                if (deleteArmed)
                    Place(Right, 0f, -0.150f, rowWidth, BarHeight, "¿Seguro? Tocá de nuevo", ButtonSize * 0.9f, () => DeleteSpell(own));
                else
                    ButtonRow(Right, -0.150f, rowWidth, rowWidth, ButtonSize * 0.85f, new (string, Action)[]
                    {
                        ("Renombrar", BeginRename),
                        ("Borrar hechizo", () => DeleteSpell(own)),
                    });
                return;
            }
            Pager(i, spells.Count, () => Step(-1), () => Step(1));
        }

        // ---------------------------------------------------------------- hechizos propios (guardar, renombrar, borrar)

        /// <summary>Guarda lo dibujado en el ultimo hechizo lanzado como hechizo propio y abre su pagina.</summary>
        private void SaveLastCast()
        {
            if (spellCaster == null) spellCaster = FindFirstObjectByType<SpellCaster>();
            CastSnapshot snap = spellCaster != null ? spellCaster.LastCast : null;
            if (snap == null) { Hud.Notify("savespell", "Lanzá un hechizo primero: se guarda el último que lanzaste", 3f); return; }
            if (!library.CanAdd) { Hud.Notify("savespell", $"Ya tenés {SpellLibrary.MaxSpells} hechizos propios: borrá alguno", 3f); return; }
            const float gap = 34f;
            var strokes = SpellRecording.ToRingUnits(snap.Strokes, snap.RingCenterUV, snap.WorldSize, snap.Spell.sealRadius, gap);
            SpellDef def = strokes != null ? library.Add(null, SpellRecording.ElementId(snap.Spell.element), strokes, gap, snap.Spell.primaryManifestation) : null;
            if (def == null) { Hud.Notify("savespell", "No se pudo guardar ese hechizo", 3f); return; }
            catalog.AddPlayer(def);
            SpellLibraryStore.Save(library, msg => Debug.LogWarning("[Hechizos] " + msg));
            Hud.Notify("savespell", $"Hechizo guardado: {def.Name}", 3f);
            RefreshSpells();
            spell = def;
            spellPage = Mathf.Max(0, spells.IndexOf(def)) / SpellsPerPage;
            Go(GrimoireScreen.SpellDetail);
        }

        private void DeleteSpell(SpellDef own)
        {
            if (!deleteArmed) { deleteArmed = true; deleteArmedAt = Time.unscaledTime; Refresh(); return; }
            deleteArmed = false;
            library.Remove(own.Id);
            catalog.RemovePlayer(own.Id);
            SpellLibraryStore.Save(library, msg => Debug.LogWarning("[Hechizos] " + msg));
            Hud.Notify("savespell", $"Hechizo borrado: {own.Name}", 2.5f);
            RefreshSpells();
            spell = null;
            spellPage = Mathf.Clamp(spellPage, 0, SpellPageCount() - 1);
            Go(GrimoireScreen.Spells);
        }

        // ---------------------------------------------------------------- nombres sugeridos (ui25, C5: renombrar sin teclado)

        /// <summary>Nombres por página en la lista y grilla en que se muestran (2 columnas x 3 filas).</summary>
        private const int NamePickCount = 6, NamePickColumns = 2, NamePickRows = 3;

        /// <summary>Hechizo para el que está abierta la lista de nombres (null: cerrada).</summary>
        private SpellDef namePickFor;
        private int namePickPage;

        /// <summary>
        /// Página derecha con nombres para elegir: en VR (y sin teclado) no se puede escribir. Un toque elige; «Otros nombres» pasa a
        /// la siguiente tanda y «Cancelar» vuelve a la página del hechizo. Los nombres salen de <see cref="GrimoireNames"/>.
        /// </summary>
        private void ShowNamePicker(SpellDef own)
        {
            SetBody(Right, $"<i><color={GrimoireTexts.Faded}>Elegí un nombre nuevo</color></i>", BodyTop, BodyTop - 0.024f);
            var taken = new List<string>(spells.Count);
            foreach (SpellDef s in spells) taken.Add(s.Name);
            List<string> names = GrimoireNames.Suggestions(own.Element, own.Name, taken, NamePickCount, namePickPage);
            const float top = 0.082f, bottom = -0.128f;
            Vector2 size = GrimoireLayout.GridCellSize(NamePickColumns, NamePickRows, ContentWidth, top, bottom, RowGap);
            for (int k = 0; k < names.Count; k++)
            {
                string name = names[k];
                Vector2 c = GrimoireLayout.GridCell(k, NamePickColumns, NamePickRows, ContentWidth, top, bottom);
                Place(Right, c.x, c.y, size.x, 0.031f, name, ButtonSize * 0.9f, () => PickName(own, name));
            }
            float rowWidth = ContentWidth * 0.86f;
            ButtonRow(Right, -0.150f, rowWidth, rowWidth, ButtonSize * 0.85f, new (string, Action)[]
            {
                ("Otros nombres", () => { namePickPage++; Refresh(); }),
                ("Cancelar", () => { namePickFor = null; Refresh(); }),
            });
        }

        /// <summary>Teclado virtual (VR): grilla de teclas en la pagina derecha; el texto se ve en el titulo. «Sugerir» abre la lista de nombres.</summary>
        private void ShowVirtualKeyboard()
        {
            titles[Right].text = renameText + "<color=" + GrimoireTexts.Faded + ">|</color>";
            const float top = 0.100f, bottom = -0.132f;
            int cols = VirtualKeyboard.Columns, rows = VirtualKeyboard.Rows;
            Vector2 size = GrimoireLayout.GridCellSize(cols, rows, ContentWidth, top, bottom, RowGap);
            for (int k = 0; k < VirtualKeyboard.KeyCount; k++)
            {
                int key = k;
                Vector2 c = GrimoireLayout.GridCell(k, cols, rows, ContentWidth, top, bottom);
                bool wide = VirtualKeyboard.KeyAt(k) == VirtualKeyboard.Backspace;
                Place(Right, c.x, c.y, size.x, size.y, VirtualKeyboard.Label(k), ButtonSize * (wide ? 0.6f : 0.95f), () =>
                {
                    renameText = VirtualKeyboard.Press(renameText, key);
                    if (titles[Right] != null) titles[Right].text = renameText + "<color=" + GrimoireTexts.Faded + ">|</color>";
                });
            }
            float rowWidth = ContentWidth * 0.94f;
            ButtonRow(Right, BarY, rowWidth, rowWidth, ButtonSize * 0.85f, new (string, Action)[]
            {
                ("Aceptar", () => EndRename(true)),
                ("Sugerir", () => { SpellDef own = spell; EndRename(false); namePickFor = own; namePickPage = 0; Refresh(); }),
                ("Cancelar", () => EndRename(false)),
            });
        }

        private void PickName(SpellDef own, string name)
        {
            namePickFor = null;
            if (library.Rename(own.Id, name))
            {
                SpellLibraryStore.Save(library, msg => Debug.LogWarning("[Hechizos] " + msg));
                Hud.Notify("rename", $"Ahora se llama {own.Name}", 2.5f);
            }
            Refresh();
        }

        private void BeginRename()
        {
            if (spell == null) return;
            deleteArmed = false;
            // Sin teclado fisico (VR, o un PC sin teclado): teclado virtual flotante que se toca con el puntero.
            if (PlatformDetector.IsVR || Keyboard.current == null)
            {
                renaming = true;
                virtualKeys = true;
                renameText = spell.Name;
                Refresh();
                return;
            }
            if (!focused) { Hud.Notify("rename", "Abrí el grimorio a pantalla completa (Esc) para renombrar", 3f); return; }
            renaming = true;
            renameText = spell.Name;
            gateBeforeRename = input.Gate;
            input.Gate = InputGate.Typing;
            Keyboard.current.onTextInput += OnTextInput;
            Refresh();
        }

        private void EndRename(bool accept)
        {
            if (!renaming) return;
            renaming = false;
            if (!virtualKeys)
            {
                if (Keyboard.current != null) Keyboard.current.onTextInput -= OnTextInput;
                if (input != null) input.Gate = gateBeforeRename;
            }
            virtualKeys = false;
            if (accept && spell != null && library.Rename(spell.Id, renameText))
            {
                SpellLibraryStore.Save(library, msg => Debug.LogWarning("[Hechizos] " + msg));
            }
            if (screen == GrimoireScreen.SpellDetail) Refresh();
        }

        private void OnTextInput(char c)
        {
            if (!renaming) return;
            if (c == '\b') { if (renameText.Length > 0) renameText = renameText.Substring(0, renameText.Length - 1); }
            else if (!char.IsControl(c) && c != '<' && c != '>' && renameText.Length < SpellLibrary.MaxNameLength) renameText += c;
            if (titles[Right] != null) titles[Right].text = renameText + "<color=" + GrimoireTexts.Faded + ">|</color>";
        }

        private void UpdateRename()
        {
            if (virtualKeys) return;
            Keyboard kb = Keyboard.current;
            if (kb == null) { EndRename(false); return; }
            if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) EndRename(true);
            else if (input.IsPressingEscapeRaw) EndRename(false);
        }

        /// <summary>Radio del anillo del sello dibujado en la pagina (m).</summary>
        private const float SpellRadius = 0.098f;

        private List<List<Vector2>> TemplateOf(string id) => dictionary.Dictionary.Get(id).TemplateStrokes;

        /// <summary>Encola los trazos del hechizo (unidades de anillo) centrados en center (UV de la pagina), con el mismo suavizado y remuestreo que los glifos.</summary>
        private void QueueSpell(SpellDef def, Vector2 center, float radiusMeters)
        {
            List<List<Vector2>> strokes = SpellStrokeBuilder.Build(def, TemplateOf);
            for (int s = 0; s < strokes.Count; s++)
            {
                GrimoireStrokeMath.Smooth(strokes[s], GrimoireStrokeMath.SmoothRadiusFor(strokes[s].Count), tmpSmooth);
                tmpPath.Clear();
                for (int i = 0; i < tmpSmooth.Count; i++) tmpPath.Add(tmpSmooth[i] * radiusMeters);
                tmpResampled.Clear();
                GrimoireStrokeMath.Resample(tmpPath, GrimoireStrokeMath.StepMeters, tmpResampled);
                for (int i = 0; i < tmpResampled.Count; i++)
                {
                    Vector2 p = tmpResampled[i];
                    strokeQueue.Add((new Vector2(center.x + p.x / PageWidth, center.y + p.y / PageHeight), i == 0, SigilLineWidth));
                }
            }
        }
    }
}

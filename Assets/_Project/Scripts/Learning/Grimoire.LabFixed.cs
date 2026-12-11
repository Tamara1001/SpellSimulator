using System;
using UnityEngine;

namespace SpellSimulator.Learning
{
    /// <summary>
    /// Grimorio (ver Grimoire.cs): parte «LabFixed». Copia propia del laboratorio (Tamara: «una copia del grimorio fija, siempre abierta
    /// en HECHIZOS, con todos los hechizos aunque no los conozca, y un botón para cargarlo al laboratorio»). Es el mismo libro
    /// (mismas páginas, botones y pantallas) pero: no es el <see cref="Instance"/> del jugador, no se cierra, no se agarra, no vuelve
    /// al inventario, lista TODOS los hechizos del catálogo y cada uno tiene «Cargar» (evento <see cref="LabLoadRequested"/>; lo
    /// escucha el atril del laboratorio y lo carga en el banco de sellos: nunca lanza). Comparte catálogo y biblioteca con el del jugador.
    /// </summary>
    public partial class Grimoire
    {
        [SerializeField, Tooltip("Copia fija del laboratorio: siempre abierta en Hechizos, con todos los hechizos y «Cargar» en el laboratorio. La marca el generador del mapa.")]
        private bool labFixed;

        /// <summary>«Cargar en el laboratorio» de un hechizo: lo escucha el atril del laboratorio (<c>LabGrimoireLectern</c>).</summary>
        public static event Action<SpellDef> LabLoadRequested;

        /// <summary>True en la copia fija del laboratorio.</summary>
        public bool IsLabCopy => labFixed;

        /// <summary>La copia del laboratorio (null fuera del laboratorio o antes de que arranque).</summary>
        public static Grimoire LabCopy { get; private set; }

        /// <summary>La copia ya tomó el catálogo del jugador y se abrió en Hechizos.</summary>
        public bool LabReady { get; private set; }

        /// <summary>Cuántos hechizos lista la copia (todos los del catálogo, para el smoke).</summary>
        public int ListedSpellCount => spells.Count;

        /// <summary>Lo llama el generador del mapa (Editor) justo después de copiar los campos del grimorio del jugador.</summary>
        public void MarkAsLabCopy() => labFixed = true;

        private int labCatalogCount = -1;

        /// <summary>Pide cargar el hechizo en el laboratorio. Sin atril escuchando (fuera del laboratorio) avisa.</summary>
        private void RequestLabLoad(SpellDef def)
        {
            if (def == null) return;
            if (LabLoadRequested == null) { SpellSimulator.Player.Hud.Notify("labspell", "El laboratorio no está disponible", 2.5f); return; }
            LabLoadRequested(def);
        }

        /// <summary>Por frame de la copia: espera al grimorio del jugador (catálogo compartido), se abre en Hechizos y mantiene hover y trazo.</summary>
        private void UpdateLabFixed()
        {
            if (!LabReady)
            {
                Grimoire main = Instance;
                if (main == null || main == this || main.catalog == null || root == null) return;
                catalog = main.catalog;
                library = main.library;
                bookRead = IsBookRead;
                body.isKinematic = true;
                SetGrabbable(false);
                root.localPosition = Vector3.zero;
                root.localRotation = Quaternion.identity;
                root.gameObject.SetActive(true);
                LabCopy = this;
                LabReady = true;
                RefreshGlyphs();
                labCatalogCount = catalog.All.Count;
                RefreshSpells();
                Show(GrimoireScreen.Spells);
                return;
            }
            // Un hechizo propio nuevo o borrado en el libro del jugador: se rearma la lista.
            if (catalog.All.Count != labCatalogCount)
            {
                labCatalogCount = catalog.All.Count;
                RefreshSpells();
                if (screen == GrimoireScreen.SpellDetail && (spell == null || !spells.Contains(spell))) spell = null;
                Show(spell == null && screen == GrimoireScreen.SpellDetail ? GrimoireScreen.Spells : screen, glyph);
            }
            UpdateHover();
            AnimateStroke();
        }
    }
}

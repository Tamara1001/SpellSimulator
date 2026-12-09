using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    public static partial class MapStructures
    {
        /// <summary>
        /// Plantillas de trazos del código de un portal, sigilo primero y después los signos (los mismos que lleva grabados en el
        /// escalón y en los anillos). Lo usa el mapa del valle (MapTowerMap) para dibujar el símbolo de cada portal en lugar de
        /// su nombre de código. False si no hay diccionario de glifos o el portal no tiene identidad en portals.json.
        /// </summary>
        internal static bool PortalCodeStrokes(string id, List<List<List<Vector2>>> into)
        {
            into.Clear();
            var dictionary = GlyphDictionaryOrNull();
            var signs = new List<string>();
            if (dictionary == null || !PortalIdentity(id, out string sigil, signs)) return false;
            signs.Insert(0, sigil);
            foreach (string symbol in signs)
            {
                var strokes = dictionary.Get(symbol).TemplateStrokes;
                if (strokes != null && strokes.Count > 0) into.Add(strokes);
            }
            return into.Count > 0;
        }
    }
}

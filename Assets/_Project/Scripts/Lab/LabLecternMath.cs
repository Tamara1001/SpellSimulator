using System.Collections.Generic;

namespace SpellSimulator.Lab
{
    /// <summary>
    /// Laboratorio 20 (L20d): qué cambia en el sello del banco cuando se toca «Probar» en la página de un glifo del grimorio. Un
    /// sigilo pasa a ser el sigilo del sello. Un signo pasa a ser el tipo de signo y, si el sello no tenía signos, se ponen
    /// <see cref="TrialSignCount"/> para que se vea.
    /// </summary>
    public static class LabLecternMath
    {
        /// <summary>Signos que se ponen al probar un signo en un sello sin signos.</summary>
        public const int TrialSignCount = 4;

        /// <summary>
        /// Cambio para probar <paramref name="glyphId"/>. False si el banco no tiene ese glifo (p. ej. el círculo mágico). Con
        /// <paramref name="signCount"/> ≥ 0, también hay que poner esa cantidad de signos (−1 = dejarla como está).
        /// </summary>
        public static bool Trial(string glyphId, IReadOnlyList<string> sigils, IReadOnlyList<string> signs, int currentSignCount,
            out LabSealVarId variable, out int index, out int signCount)
        {
            variable = LabSealVarId.Sigil;
            index = -1;
            signCount = -1;
            if (string.IsNullOrEmpty(glyphId)) return false;
            index = IndexOf(sigils, glyphId);
            if (index >= 0) return true;
            index = IndexOf(signs, glyphId);
            if (index < 0) return false;
            variable = LabSealVarId.SignType;
            if (currentSignCount <= 0) signCount = TrialSignCount;
            return true;
        }

        private static int IndexOf(IReadOnlyList<string> ids, string id)
        {
            if (ids == null) return -1;
            for (int i = 0; i < ids.Count; i++) if (ids[i] == id) return i;
            return -1;
        }
    }
}

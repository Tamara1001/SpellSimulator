using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Color unico de «trazá este hechizo» (Docs/TRAZA_UNIFICADA_PLAN.md, aprobado por Tamara el 2026-12-07): la tinta guia de TODOS los
    /// tutoriales (torre, Archivo, zonas, hojitas) sale del sigilo del hechizo que se ensenia. Tonos medios: mas oscuros que el papel en los
    /// tres canales (el pincel mezcla con «gana el mas oscuro»: si no, no se veria) y lejos de las tintas del jugador, que siempre quedan arriba.
    /// </summary>
    public static class TraceGuidePalette
    {
        public static readonly Color Earth = new Color(0.69f, 0.48f, 0.24f);    // ocre        #B07A3E
        public static readonly Color Fire = new Color(0.92f, 0.45f, 0.15f);     // bermellon   #EB7326
        public static readonly Color Water = new Color(0.25f, 0.55f, 0.78f);    // celeste     #408CC7
        public static readonly Color Wind = new Color(0.37f, 0.66f, 0.29f);     // verde hoja  #5EA84A
        public static readonly Color Light = new Color(0.85f, 0.65f, 0.13f);    // dorado      #D9A621
        public static readonly Color Crystal = new Color(0.58f, 0.44f, 0.78f);  // lila        #9470C7
        /// <summary>Sigilos sin elemento (circulo magico) o desconocidos.</summary>
        public static readonly Color Neutral = new Color(0.55f, 0.50f, 0.58f);

        /// <summary>Papel de los lienzos (aproximado de las capturas KI-184): la guia tiene que ser mas oscura en cada canal.</summary>
        public static readonly Color Paper = new Color(0.96f, 0.93f, 0.82f);

        /// <summary>Color de la guia para un sigilo del diccionario (ids de Data/Dictionary/sigils).</summary>
        public static Color For(string sigil)
        {
            switch (sigil)
            {
                case "earth": return Earth;
                case "fire": return Fire;
                case "water": return Water;
                case "wind-directs-air":
                case "wind-underfoot":
                case "aeroform": return Wind;
                case "light": return Light;
                case "crystal": return Crystal;
                default: return Neutral;
            }
        }

        /// <summary>True si el id es un sigilo con color propio.</summary>
        public static bool Known(string sigil) => !string.IsNullOrEmpty(sigil) && For(sigil) != Neutral;

        /// <summary>
        /// Sigilo de la leccion de un calco suelto: un glifo que es un sigilo es el suyo; los demas (columna, anillo) son parte de la leccion
        /// de tierra del piso 1 de la torre.
        /// </summary>
        public static string LessonOfGlyph(string glyphId) => Known(glyphId) ? glyphId : "earth";

        /// <summary>Luminancia relativa (Rec. 709), para los tests.</summary>
        public static float Luminance(Color c) => 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
    }
}

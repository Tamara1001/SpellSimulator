using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.UI
{
    /// <summary>
    /// Una doble pagina del lector de libros (<see cref="BookReaderUI"/>). La izquierda muestra la ilustracion: el glifo
    /// <see cref="GlyphId"/> trazado desde el diccionario, o una portada con <see cref="CoverTitle"/>, o un ornamento.
    /// La derecha muestra <see cref="Kicker"/> (si falta y hay glifo: "Sigilo"/"Signo"), <see cref="Heading"/>,
    /// <see cref="Body"/> y una <see cref="Note"/> al pie (por ejemplo "Ya conocias este glifo").
    /// </summary>
    public class ReaderPage
    {
        public string Kicker;
        public string Heading;
        public string Body;
        public string Note;
        /// <summary>Glifo del diccionario a ilustrar en la pagina izquierda (null: portada u ornamento).</summary>
        public string GlyphId;
        /// <summary>
        /// Dibujo propio en [0,1] (Y arriba) cuando no hay GlyphId: el sello de un hechizo o de un portal (KI-208).
        /// </summary>
        public List<List<Vector2>> Strokes;
        /// <summary>Titulo grande de portada en la pagina izquierda (si no hay glifo).</summary>
        public string CoverTitle;
        public string CoverSubtitle;
        /// <summary>Nota de la maestra al margen (cuadro propio bajo el cuerpo); null si no hay.</summary>
        public string Tip;
        /// <summary>Miniaturas bajo el dibujo de la pagina izquierda (parientes del glifo, lo aprendido en el cierre).</summary>
        public List<ReaderMini> Related;
        /// <summary>Color del libro: acentua rotulo, nota y regla. Solo vale con <see cref="HasAccent"/>.</summary>
        public Color Accent;
        public bool HasAccent;
        /// <summary>Glifo que se dibuja chico junto al rotulo de la hoja derecha (emblema del libro).</summary>
        public string EmblemGlyph;
        /// <summary>«Se usa en»: sellos de hechizos de ejemplo bajo los parientes.</summary>
        public List<ReaderMini> Examples;
    }

    /// <summary>Miniatura de la pagina izquierda: un glifo del diccionario o trazos propios (sello), con su nombre.</summary>
    public class ReaderMini
    {
        public string GlyphId;
        public List<List<Vector2>> Strokes;
        public string Label;
    }
}

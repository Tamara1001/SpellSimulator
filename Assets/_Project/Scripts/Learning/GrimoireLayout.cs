using UnityEngine;

namespace SpellSimulator.Learning
{
    /// <summary>
    /// Diagramacion calculada del grimorio (rework E1): reemplaza las coordenadas escritas a mano de cada pantalla. Coordenadas locales
    /// de la pagina (metros, origen en su centro, Y arriba), las mismas que usa <c>Grimoire.Place</c>. Logica pura, sin estado.
    /// </summary>
    public static class GrimoireLayout
    {
        /// <summary>Paginas para <paramref name="items"/> elementos de a <paramref name="perPage"/> (minimo 1).</summary>
        public static int PageCount(int items, int perPage) =>
            perPage <= 0 ? 1 : Mathf.Max(1, (items + perPage - 1) / perPage);

        /// <summary>Pagina en la que cae el elemento <paramref name="index"/>.</summary>
        public static int PageOf(int index, int perPage) => perPage <= 0 || index < 0 ? 0 : index / perPage;

        /// <summary>Y de la fila <paramref name="row"/> de una pila de filas que empieza en <paramref name="top"/> y baja de a <paramref name="step"/>.</summary>
        public static float RowY(float top, float step, int row) => top - row * step;

        /// <summary>
        /// Paso entre filas para que <paramref name="rows"/> filas entren entre <paramref name="top"/> y <paramref name="bottom"/>, sin pasar
        /// de <paramref name="maxStep"/> (si sobran pocas filas no se separan de mas).
        /// </summary>
        public static float FitStep(float top, float bottom, int rows, float maxStep)
        {
            if (rows <= 1) return maxStep;
            return Mathf.Min(maxStep, (top - bottom) / (rows - 1));
        }

        /// <summary>
        /// Centro de la celda <paramref name="index"/> (dentro de su pagina) de una grilla de <paramref name="columns"/> x <paramref name="rows"/>
        /// que ocupa el rectangulo de ancho <paramref name="width"/> centrado en X=0, de <paramref name="top"/> a <paramref name="bottom"/>.
        /// Se llena por filas, de izquierda a derecha y de arriba abajo.
        /// </summary>
        public static Vector2 GridCell(int index, int columns, int rows, float width, float top, float bottom)
        {
            columns = Mathf.Max(1, columns);
            rows = Mathf.Max(1, rows);
            int k = ((index % (columns * rows)) + columns * rows) % (columns * rows);
            float cellW = width / columns, cellH = (top - bottom) / rows;
            return new Vector2(-width / 2f + cellW * (k % columns + 0.5f), top - cellH * (k / columns + 0.5f));
        }

        /// <summary>Tamano de una celda de esa grilla (ancho, alto) menos <paramref name="gap"/> de separacion.</summary>
        public static Vector2 GridCellSize(int columns, int rows, float width, float top, float bottom, float gap) =>
            new Vector2(Mathf.Max(0f, width / Mathf.Max(1, columns) - gap), Mathf.Max(0f, (top - bottom) / Mathf.Max(1, rows) - gap));

        /// <summary>
        /// Ancho de cada boton de una fila de <paramref name="count"/> botones iguales que tiene que entrar en <paramref name="width"/>,
        /// separados <paramref name="gap"/>, sin pasar de <paramref name="maxWidth"/> (ui25: la barra de abajo de una pagina; antes cada
        /// pantalla ponia su X a mano y «Probar» quedaba encima de «Menú», y «Renombrar» cruzaba el lomo).
        /// </summary>
        public static float RowButtonWidth(int count, float width, float gap, float maxWidth)
        {
            if (count <= 0) return 0f;
            return Mathf.Max(0f, Mathf.Min(maxWidth, (width - gap * (count - 1)) / count));
        }

        /// <summary>
        /// Centro X del boton <paramref name="index"/> de esa fila: el grupo queda centrado en <paramref name="centerX"/>, de izquierda a
        /// derecha, con <paramref name="gap"/> entre botones de ancho <paramref name="buttonWidth"/>.
        /// </summary>
        public static float RowButtonX(int index, int count, float buttonWidth, float gap, float centerX)
        {
            if (count <= 0) return centerX;
            float total = count * buttonWidth + (count - 1) * gap;
            return centerX - total / 2f + buttonWidth / 2f + index * (buttonWidth + gap);
        }
    }
}

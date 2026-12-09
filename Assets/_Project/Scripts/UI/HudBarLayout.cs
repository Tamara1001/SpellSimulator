using UnityEngine;

namespace SpellSimulator.UI
{
    /// <summary>
    /// Estándar de la barra contextual de PC (barras25), en unidades de la referencia 1080 de <c>SpellPanelSettings</c> (escala por
    /// alto). Lógica pura: las medidas espejan los tokens de <c>.hud--pc</c> en SpellUI.uss (si cambia uno, cambiar el otro) y las
    /// usan los tests para comprobar que nada se pisa. En juego, <see cref="HudController"/> mide la barra ya armada y centra la mano
    /// derecha con <see cref="Balance"/>.
    /// <para>Barra (abajo, de izquierda a derecha): [cinturón] grimorio · mano izquierda | 3 slots de la mano derecha (centrados) |
    /// tinta. Tarjeta (encima, centrada): una columna por mano ocupada, la izquierda a la izquierda.</para>
    /// </summary>
    public static class HudBarLayout
    {
        // ---- Barra
        /// <summary>Ancho de un slot (marco de 64 + aire para el nombre) y su margen a cada lado.</summary>
        public const float SlotWidth = 72f, SlotMargin = 2f;
        /// <summary>Padding horizontal de una bandeja.</summary>
        public const float TrayPadX = 12f;
        /// <summary>Alto de la barra: padding 14 + marco 64 + nombre 17 + padding 6.</summary>
        public const float BarHeight = 101f;
        /// <summary>Separación entre grupos (mano izquierda | mano derecha | tinta) y dentro de un grupo (grimorio · mano izquierda).</summary>
        public const float GroupGap = 20f, InnerGap = 8f;
        /// <summary>Distintivo del cinturón (34 + margen 6) y slot chico de cartucho (58 + 2 + 2).</summary>
        public const float BeltBadgeWidth = 40f, MiniCartWidth = 62f;
        /// <summary>Distancia de la barra al borde de abajo.</summary>
        public const float BottomMargin = 16f;

        // ---- Tarjeta
        /// <summary>Separación entre la tarjeta y la barra.</summary>
        public const float CardGap = 10f;
        /// <summary>Padding horizontal de la tarjeta y separación entre sus dos columnas (con la raya en el medio).</summary>
        public const float CardPadX = 16f, ColumnGap = 25f;
        /// <summary>Ancho máximo del contenido: una sola mano; con las dos, la derecha y la izquierda.</summary>
        public const float SingleColumnMax = 536f, MainColumnMax = 416f, SecColumnMax = 440f;
        /// <summary>Alto de la tarjeta: padding 8 + nombre 24 + filas de pistas de 26 (2, a lo sumo 3 con la hoja) + padding 8.</summary>
        public const float CardRowHeight = 26f, CardHeadHeight = 24f, CardPadY = 8f;
        public const int MaxHintRows = 3;

        /// <summary>Alto lógico de referencia y el ancho más angosto que se soporta (4:3 con escala por alto).</summary>
        public const float ReferenceHeight = 1080f, NarrowestWidth = 1440f;

        /// <summary>Ancho de una bandeja de <paramref name="slots"/> slots del ancho dado.</summary>
        public static float TrayWidth(int slots, float slotOuter = SlotWidth + 2f * SlotMargin) => 2f * TrayPadX + Mathf.Max(0, slots) * slotOuter;

        /// <summary>
        /// Espaciadores para centrar la mano derecha: lo que tiene a la izquierda (<paramref name="leftContent"/>) y a la derecha
        /// (<paramref name="rightContent"/>) tienen que pesar igual. Solo crece el lado más liviano; valores negativos o NaN cuentan como 0.
        /// </summary>
        public static void Balance(float leftContent, float rightContent, out float padLeft, out float padRight)
        {
            float l = leftContent > 0f ? leftContent : 0f, r = rightContent > 0f ? rightContent : 0f; // NaN cuenta como 0
            padLeft = Mathf.Max(0f, r - l);
            padRight = Mathf.Max(0f, l - r);
        }

        /// <summary>Un tramo horizontal [X, X + Width], relativo al centro de la pantalla.</summary>
        public struct Span
        {
            public float X, Width;
            public float Right => X + Width;
            public float Center => X + Width * 0.5f;
            public Span(float x, float width) { X = x; Width = width; }
            /// <summary>True si se pisa con <paramref name="other"/> (tocarse en el borde no cuenta).</summary>
            public bool Overlaps(Span other) => X < other.Right - 1e-3f && other.X < Right - 1e-3f;
        }

        /// <summary>Dónde queda cada grupo de la barra.</summary>
        public struct Bar
        {
            public Span Belt, Book, Secondary, Main, Ink;
            public bool HasBelt;
            /// <summary>De la izquierda del primero a la derecha del último, contando el espaciador de equilibrio.</summary>
            public Span Whole;
        }

        /// <summary>
        /// Barra con la mano derecha centrada en x = 0. <paramref name="cartSlots"/>: 1 sin cinturón (el cartucho grande), 3 con
        /// cinturón (los chicos).
        /// </summary>
        public static Bar ComputeBar(bool belt, int cartSlots)
        {
            var bar = new Bar { HasBelt = belt };
            float mainW = TrayWidth(3);
            bar.Main = new Span(-mainW * 0.5f, mainW);
            float secW = TrayWidth(1);
            bar.Secondary = new Span(bar.Main.X - GroupGap - secW, secW);
            bar.Book = new Span(bar.Secondary.X - InnerGap - secW, secW);
            float left = bar.Book.X;
            if (belt) { bar.Belt = new Span(left - BeltBadgeWidth, BeltBadgeWidth); left = bar.Belt.X; }
            float inkW = cartSlots >= 3 ? TrayWidth(3, MiniCartWidth) : TrayWidth(1);
            bar.Ink = new Span(bar.Main.Right + GroupGap, inkW);
            float right = bar.Ink.Right;
            // El espaciador del lado liviano deja la barra simétrica: su centro sigue en la mano derecha.
            float half = Mathf.Max(-left, right);
            bar.Whole = new Span(-half, half * 2f);
            return bar;
        }

        /// <summary>
        /// Ancho de la tarjeta para el ancho natural del contenido de cada columna (0 = esa mano está vacía). Cada columna se recorta
        /// a su tope; con las dos, se suman la separación y la raya.
        /// </summary>
        public static float CardWidth(float secContent, float mainContent)
        {
            bool sec = secContent > 0f, main = mainContent > 0f;
            if (!sec && !main) return 0f;
            float inner;
            if (sec && main) inner = Mathf.Min(secContent, SecColumnMax) + ColumnGap + Mathf.Min(mainContent, MainColumnMax);
            else inner = Mathf.Min(sec ? secContent : mainContent, SingleColumnMax);
            return inner + 2f * CardPadX;
        }

        /// <summary>Alto de la tarjeta con <paramref name="hintRows"/> filas de pistas en la columna más alta (se recorta a <see cref="MaxHintRows"/>).</summary>
        public static float CardHeight(int hintRows) => 2f * CardPadY + CardHeadHeight + Mathf.Clamp(hintRows, 0, MaxHintRows) * CardRowHeight;

        /// <summary>Alto total del bloque de abajo (borde + barra + separación + tarjeta), en unidades de referencia.</summary>
        public static float BlockHeight(int hintRows) => BottomMargin + BarHeight + CardGap + CardHeight(hintRows);

        /// <summary>Tarjeta centrada en pantalla.</summary>
        public static Span Card(float secContent, float mainContent)
        {
            float w = CardWidth(secContent, mainContent);
            return new Span(-w * 0.5f, w);
        }
    }
}

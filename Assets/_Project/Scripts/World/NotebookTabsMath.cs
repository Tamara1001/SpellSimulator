using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Pestañas de colores de los cuadernos (hojear18, pedido de Tamara: como los separadores de una carpeta acordeón): una por
    /// hoja, sobresaliendo del borde de arriba y escalonadas de izquierda a derecha; la de la hoja actual sobresale mas.
    /// Pura (sin escena), con test EditMode. Medidas en metros, con la hoja centrada en el origen (x a la derecha, y arriba).
    /// </summary>
    public static class NotebookTabsMath
    {
        /// <summary>Cuanto sobresale una pestaña sobre el borde de arriba.</summary>
        public const float Height = 0.016f;
        /// <summary>Cuanto sobresale la de la hoja actual.</summary>
        public const float CurrentHeight = 0.024f;
        /// <summary>Cuanto se mete detras de la hoja (no queda flotando sobre el canto).</summary>
        public const float Overlap = 0.004f;
        /// <summary>Margen libre a cada lado del borde de arriba.</summary>
        public const float Margin = 0.012f;
        /// <summary>Ancho maximo de una pestaña (cuadernos grandes con pocas hojas).</summary>
        public const float MaxWidth = 0.03f;
        /// <summary>Fraccion del paso que ocupa cada pestaña (el resto es el aire entre una y otra).</summary>
        public const float Fill = 0.88f;

        /// <summary>
        /// Lugar de la pestaña <paramref name="index"/> de <paramref name="count"/>: centro en x, alto del canto donde nace y ancho.
        /// En un cuaderno redondo (<paramref name="round"/>, diametro = <paramref name="width"/>) el canto baja hacia los costados.
        /// </summary>
        public static void Layout(int index, int count, float width, float halfHeight, bool round, out float centerX, out float baseY, out float tabWidth)
        {
            count = Mathf.Max(1, count);
            float usable = Mathf.Max(0.01f, (round ? width * 0.7f : width) - 2f * Margin);
            float step = usable / count;
            tabWidth = Mathf.Min(MaxWidth, step * Fill);
            centerX = -usable / 2f + step * (Mathf.Clamp(index, 0, count - 1) + 0.5f);
            if (round)
            {
                float r = width / 2f;
                baseY = Mathf.Sqrt(Mathf.Max(0f, r * r - centerX * centerX));
            }
            else baseY = halfHeight;
        }

        /// <summary>Cuanto sobresale la pestaña (la de la hoja actual, mas).</summary>
        public static float TabHeight(bool current) => current ? CurrentHeight : Height;

        /// <summary>
        /// Pestaña bajo el punto (en el plano de las pestañas), o -1. Solo la parte que sobresale cuenta: lo que queda detras de la hoja
        /// es de la hoja (se dibuja ahi).
        /// </summary>
        public static int Pick(Vector2 local, int count, int current, float width, float halfHeight, bool round)
        {
            for (int i = 0; i < count; i++)
            {
                Layout(i, count, width, halfHeight, round, out float cx, out float baseY, out float w);
                if (Mathf.Abs(local.x - cx) > w / 2f) continue;
                if (local.y < baseY || local.y > baseY + TabHeight(i == current)) continue;
                return i;
            }
            return -1;
        }
    }
}

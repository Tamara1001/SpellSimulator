using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Carteles chicos de VR (pista junto a lo apuntado y cartel de cada mano; tanda paneles24). Puro, sin escena:
    /// <list type="bullet">
    /// <item><see cref="ContainText"/>: el fondo se mide con el texto ya medido y siempre lo contiene, con margen. Antes salía del
    /// <c>textBounds</c> solo, que con el cartel todavía oculto venía vacío o viejo y el fondo quedaba corto.</item>
    /// <item><see cref="Resolve"/>: un cartel que pisa algo de más prioridad (la barra o los botones de la muñeca, la ayuda de la palma,
    /// otro cartel ya puesto) se corre al costado libre más cercano; si hay que correrlo demasiado, se oculta.</item>
    /// </list>
    /// Los rectángulos de <see cref="Resolve"/> van en el plano de la vista a 1 m (x/z, y/z desde los ojos), así comparan lo que se ve.
    /// </summary>
    public static class TooltipLayoutMath
    {
        /// <summary>Separación mínima entre carteles en el plano de la vista (~0,6°).</summary>
        public const float Gap = 0.01f;
        /// <summary>Lo más que se corre un cartel antes de ocultarlo (~19°): más lejos ya no se entiende de qué es.</summary>
        public const float MaxShift = 0.35f;

        /// <summary>
        /// Rectángulo del fondo (en el espacio del cartel): el del texto según su tamaño preferido y el pivote del cartel, unido a los
        /// límites que dio la malla si son válidos, más el margen. Nunca más chico que <paramref name="minSize"/>.
        /// </summary>
        public static Rect ContainText(Vector2 pivot, Vector2 preferred, bool hasBounds, Vector2 boundsCenter, Vector2 boundsSize,
            Vector2 pad, Vector2 minSize)
        {
            float w = Mathf.Max(preferred.x, 0f), h = Mathf.Max(preferred.y, 0f);
            float xMin, yMin, xMax, yMax;
            if (hasBounds && boundsSize.x > 0f && boundsSize.y > 0f)
            {
                // avisos28: la malla real manda. Antes se unía con el rectángulo «preferido» supuesto desde el pivote; si el texto no caía
                // justo ahí (alineación, íconos, línea vacía) el fondo salía más grande que el texto y corrido (el «cuadrado sin acomodar»).
                // Solo si la malla es más angosta que el tamaño preferido en un eje (TMP recortó algo) se amplía a ese tamaño, centrado.
                xMin = boundsCenter.x - boundsSize.x * 0.5f; xMax = boundsCenter.x + boundsSize.x * 0.5f;
                yMin = boundsCenter.y - boundsSize.y * 0.5f; yMax = boundsCenter.y + boundsSize.y * 0.5f;
                if (w > boundsSize.x * 1.0001f) { float c = (xMin + xMax) * 0.5f; xMin = c - w * 0.5f; xMax = c + w * 0.5f; }
                if (h > boundsSize.y * 1.0001f) { float c = (yMin + yMax) * 0.5f; yMin = c - h * 0.5f; yMax = c + h * 0.5f; }
            }
            else
            {
                xMin = -pivot.x * w; yMin = -pivot.y * h; xMax = xMin + w; yMax = yMin + h;
            }
            xMin -= pad.x; xMax += pad.x; yMin -= pad.y; yMax += pad.y;
            float cx = (xMin + xMax) * 0.5f, cy = (yMin + yMax) * 0.5f;
            float sw = Mathf.Max(xMax - xMin, minSize.x), sh = Mathf.Max(yMax - yMin, minSize.y);
            return new Rect(cx - sw * 0.5f, cy - sh * 0.5f, sw, sh);
        }

        /// <summary>True si <paramref name="a"/> y <paramref name="b"/> se pisan o quedan a menos de <paramref name="gap"/>.</summary>
        public static bool Overlaps(Rect a, Rect b, float gap) =>
            a.xMin < b.xMax + gap && a.xMax > b.xMin - gap && a.yMin < b.yMax + gap && a.yMax > b.yMin - gap;

        /// <summary>True si <paramref name="r"/> no pisa ninguno de los primeros <paramref name="count"/> de <paramref name="blockers"/>.</summary>
        public static bool IsFree(Rect r, Rect[] blockers, int count, float gap)
        {
            for (int i = 0; i < count; i++) if (Overlaps(r, blockers[i], gap)) return false;
            return true;
        }

        /// <summary>
        /// Corrimiento más chico (hasta <paramref name="maxShift"/>) para que <paramref name="tip"/> no pise ningún bloqueo. Prueba pegarlo a
        /// cada lado de cada bloqueo, primero a los costados y después arriba o abajo; a igual distancia gana el costado. False = no hay
        /// lugar cerca: ocultarlo. Sin allocations.
        /// </summary>
        public static bool Resolve(Rect tip, Rect[] blockers, int count, float gap, float maxShift, out Vector2 shift)
        {
            shift = Vector2.zero;
            if (blockers == null || count <= 0 || IsFree(tip, blockers, count, gap)) return true;
            float best = float.PositiveInfinity;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < count; i++)
                {
                    Rect b = blockers[i];
                    float lo = pass == 0 ? b.xMin - gap - tip.xMax : b.yMin - gap - tip.yMax;
                    float hi = pass == 0 ? b.xMax + gap - tip.xMin : b.yMax + gap - tip.yMin;
                    for (int s = 0; s < 2; s++)
                    {
                        float d = s == 0 ? lo : hi;
                        float mag = Mathf.Abs(d);
                        // Un poco más para no quedar justo en el borde (Overlaps es estricto con el margen).
                        d += Mathf.Sign(d) * 0.0005f;
                        if (mag >= best || mag > maxShift) continue;
                        Vector2 cand = pass == 0 ? new Vector2(d, 0f) : new Vector2(0f, d);
                        Rect moved = new Rect(tip.position + cand, tip.size);
                        if (!IsFree(moved, blockers, count, gap)) continue;
                        best = mag;
                        shift = cand;
                    }
                }
            }
            return !float.IsPositiveInfinity(best);
        }

        /// <summary>Punto del mundo pasado al plano de la vista a 1 m (x/z, y/z) desde la cabeza; false si queda detrás o casi en los ojos.</summary>
        public static bool ToView(Vector3 local, out Vector2 view)
        {
            if (local.z < 0.05f) { view = Vector2.zero; return false; }
            view = new Vector2(local.x / local.z, local.y / local.z);
            return true;
        }
    }
}

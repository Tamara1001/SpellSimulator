using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Medida de la manga de las manitos (<see cref="VrFloatingHands"/>): el óvalo que encierra toda la piel que queda adentro. Antes era un
    /// círculo con el radio promedio de la muñeca y, como la muñeca es ovalada, la piel asomaba por los costados. Lógica pura.
    /// </summary>
    public static class SleeveFitMath
    {
        /// <summary>Radio de la tela de adentro en la boca, en unidades de la manga (primer punto de <c>VrFloatingHands.SleeveProfile</c>).</summary>
        public const float InnerRadius = 0.86f;

        /// <summary>Holgura entre la piel y la tela de adentro.</summary>
        public const float Slack = 1.05f;

        /// <summary>
        /// Óvalo para los puntos (m, corte transversal de la muñeca): centro, giro (radianes) de su primer semieje y los dos semiejes de la
        /// manga, de modo que ningún punto pase <see cref="InnerRadius"/>. False con menos de 3 puntos o si están alineados.
        /// </summary>
        public static bool Fit(List<Vector2> skin, out Vector2 center, out float angle, out Vector2 radii)
        {
            center = Vector2.zero; angle = 0f; radii = Vector2.zero;
            if (skin == null || skin.Count < 3) return false;
            float mx = 0f, my = 0f;
            foreach (Vector2 p in skin) { mx += p.x; my += p.y; }
            mx /= skin.Count; my /= skin.Count;
            float xx = 0f, yy = 0f, xy = 0f;
            foreach (Vector2 p in skin)
            {
                float dx = p.x - mx, dy = p.y - my;
                xx += dx * dx; yy += dy * dy; xy += dx * dy;
            }
            angle = 0.5f * Mathf.Atan2(2f * xy, xx - yy);
            float c = Mathf.Cos(angle), s = Mathf.Sin(angle);

            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (Vector2 p in skin)
            {
                float x = p.x * c + p.y * s, y = p.y * c - p.x * s;
                x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x);
                y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
            }
            float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f, a = (x1 - x0) * 0.5f, b = (y1 - y0) * 0.5f;
            if (a < 1e-4f || b < 1e-4f) return false;

            float farthest = 0f;
            foreach (Vector2 p in skin)
            {
                float x = (p.x * c + p.y * s - cx) / a, y = (p.y * c - p.x * s - cy) / b;
                farthest = Mathf.Max(farthest, Mathf.Sqrt(x * x + y * y));
            }
            float grow = farthest * Slack / InnerRadius;
            center = new Vector2(cx * c - cy * s, cx * s + cy * c);
            radii = new Vector2(a * grow, b * grow);
            return true;
        }
    }
}

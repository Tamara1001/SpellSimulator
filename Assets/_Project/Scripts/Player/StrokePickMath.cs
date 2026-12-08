using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Core;

namespace SpellSimulator.Player
{
    /// <summary>
    /// G9 (manos8): el trazo más cercano a un punto del lienzo, para borrarlo con la sacudida. Los trazos están en UV; la distancia
    /// se mide en metros (UV por el tamaño del lienzo), así un lienzo apaisado no estira el radio. Pura, sin allocations.
    /// </summary>
    public static class StrokePickMath
    {
        /// <summary>Distancia máxima (m) entre la mano proyectada en el lienzo y el trazo para borrarlo.</summary>
        public const float EraseRadius = 0.1f;

        /// <summary>
        /// Índice del trazo con algún tramo a menos de <paramref name="maxMeters"/> de <paramref name="uv"/>, el más cercano
        /// (empate: el más nuevo). -1 si no hay ninguno.
        /// </summary>
        public static int NearestStroke(IReadOnlyList<Stroke> strokes, Vector2 uv, Vector2 metersPerUv, float maxMeters)
        {
            int best = -1;
            float bestSq = maxMeters * maxMeters;
            if (strokes == null) return best;
            Vector2 p = Vector2.Scale(uv, metersPerUv);
            for (int i = 0; i < strokes.Count; i++)
            {
                List<Vector2> points = strokes[i]?.Points;
                if (points == null || points.Count == 0) continue;
                Vector2 a = Vector2.Scale(points[0], metersPerUv);
                float d = (p - a).sqrMagnitude;
                for (int j = 1; j < points.Count; j++)
                {
                    Vector2 b = Vector2.Scale(points[j], metersPerUv);
                    d = Mathf.Min(d, SegmentSq(p, a, b));
                    a = b;
                }
                if (d <= bestSq) { bestSq = d; best = i; }
            }
            return best;
        }

        private static float SegmentSq(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float len = ab.sqrMagnitude;
            float t = len < 1e-12f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / len);
            return (p - (a + ab * t)).sqrMagnitude;
        }
    }
}

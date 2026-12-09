using System;
using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Core;

namespace SpellSimulator.Recognition
{
    /// <summary>Resultado de comparar un candidato con un ejemplo (ShapeMatcherResult de la referencia).</summary>
    public struct ShapeMatch
    {
        public bool Available;
        /// <summary>Mezcla directa 0.55 $P + 0.45 chamfer: elige la rotacion.</summary>
        public float Confidence;
        public float PScore;
        public float RotationDeg;
        public ChamferScore Chamfer;
    }

    public struct ChamferScore
    {
        public float Distance, Score, CandidateExplained, TemplateCovered, SoftDice, InkScore, ContaminationRisk;
        public float Unexplained => 1f - CandidateExplained;
    }

    /// <summary>Trazos normalizados al cuadrado unidad: mapa de distancias a la tinta y (bajo demanda) nube de puntos.</summary>
    public sealed class MatchShape
    {
        public readonly List<Vector2[]> Strokes;
        public readonly float[] DistanceMap;
        public readonly int[] InkPixels;
        private Vector2[] cloud;

        internal MatchShape(List<Vector2[]> strokes, float[] distanceMap, int[] inkPixels)
        {
            Strokes = strokes;
            DistanceMap = distanceMap;
            InkPixels = inkPixels;
        }

        /// <summary>La nube es la mitad cara: se arma solo si la tinta deja competir a esta rotacion.</summary>
        public Vector2[] PointCloud => cloud ??= ShapeMatcher.SampleCloud(Strokes);
    }

    /// <summary>
    /// Comparador de formas $P (nube de puntos voraz) + chamfer sobre mapa de distancias.
    /// Port de parser/shape-matcher/{constants,normalization,ink,scoring}.ts de la referencia. Logica pura.
    /// </summary>
    public static class ShapeMatcher
    {
        // parser/shape-matcher/constants.ts
        public const int PointCloudSize = 128;
        public const float PointDistanceNormalizer = 0.42f;
        public const int InkMapSize = 40;
        public const int InkRadius = 1;
        public const float ChamferDistanceNormalizer = 0.2f;
        public const float ExplainedDistance = 2.6f / InkMapSize;
        public const float SoftDistance = 2.2f / InkMapSize;
        // parser/shape-matcher/scoring.ts
        private const float PointCloudWeight = 0.55f;
        private const float ChamferWeight = 0.45f;

        /// <summary>Rotaciones de un glifo invariante (rotationSet de la referencia).</summary>
        public static readonly float[] FullRotations = { 0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f };

        /// <summary>Ajusta los trazos al cuadrado unidad (lado mayor = 1), los gira alrededor del centro y los rasteriza.</summary>
        public static MatchShape Prepare(IReadOnlyList<IReadOnlyList<Vector2>> strokes, float rotationDeg)
        {
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            for (int s = 0; s < strokes.Count; s++)
                for (int i = 0; i < strokes[s].Count; i++)
                {
                    min = Vector2.Min(min, strokes[s][i]);
                    max = Vector2.Max(max, strokes[s][i]);
                }

            float scale = Mathf.Max(max.x - min.x, max.y - min.y, 0.0001f);
            Vector2 center = (min + max) * 0.5f;
            Vector2 half = new Vector2(0.5f, 0.5f);

            var normalized = new List<Vector2[]>(strokes.Count);
            for (int s = 0; s < strokes.Count; s++)
            {
                var source = strokes[s];
                if (source.Count == 0) continue;
                var points = new Vector2[source.Count];
                for (int i = 0; i < source.Count; i++)
                {
                    Vector2 p = (source[i] - center) / scale + half;
                    points[i] = rotationDeg == 0f ? p : GeometryUtils.RotatePointAroundPivot(p, half, rotationDeg);
                }
                normalized.Add(points);
            }

            Rasterize(normalized, out float[] distanceMap, out int[] ink);
            return new MatchShape(normalized, distanceMap, ink);
        }

        /// <summary>
        /// Puntaje de un candidato (una forma por rotacion) contra un ejemplo (scoreRecognitionExample).
        /// Con <paramref name="chamferLeadsRotation"/> la tinta elige la rotacion y $P se calcula una sola vez.
        /// </summary>
        public static ShapeMatch Score(MatchShape[] rotated, float[] rotations, MatchShape example, bool chamferLeadsRotation = false)
        {
            var best = new ShapeMatch { Chamfer = new ChamferScore { Distance = 1f, ContaminationRisk = 1f } };
            if (example.InkPixels.Length == 0) return best;

            int from = 0, to = rotations.Length;
            var chamfers = new ChamferScore[rotations.Length];
            for (int r = 0; r < rotations.Length; r++) chamfers[r] = Chamfer(rotated[r], example);
            if (chamferLeadsRotation)
            {
                int leader = 0;
                for (int r = 1; r < rotations.Length; r++)
                    if (chamfers[r].Score > chamfers[leader].Score) leader = r;
                from = leader;
                to = leader + 1;
            }

            for (int r = from; r < to; r++)
            {
                // Una nube perfecta solo suma PointCloudWeight: si la tinta no alcanza, esta rotacion no puede ganar.
                if (PointCloudWeight + ChamferWeight * chamfers[r].Score <= best.Confidence) continue;
                float pScore = Mathf.Clamp01(1f - PointCloudDistance(rotated[r].PointCloud, example.PointCloud));
                float direct = Mathf.Clamp01(pScore * PointCloudWeight + chamfers[r].Score * ChamferWeight);
                if (direct <= best.Confidence) continue;
                best = new ShapeMatch { Available = true, Confidence = direct, PScore = pScore, RotationDeg = rotations[r], Chamfer = chamfers[r] };
            }
            return best;
        }

        // ---------------------------------------------------------------- nube de puntos ($P)

        /// <summary>Distancia voraz simetrica entre nubes, normalizada a [0, 1].</summary>
        public static float PointCloudDistance(Vector2[] a, Vector2[] b)
        {
            if (a.Length == 0 || b.Length == 0) return 1f;
            float raw = (Greedy(a, b) + Greedy(b, a)) * 0.5f;
            return Mathf.Clamp01(raw / PointDistanceNormalizer);
        }

        private static float Greedy(Vector2[] a, Vector2[] b)
        {
            bool[] Used = Buffers.Used;
            Array.Clear(Used, 0, b.Length);
            float total = 0f;
            for (int p = 0; p < a.Length; p++)
            {
                int bestIndex = -1;
                float bestSquared = float.MaxValue;
                Vector2 point = a[p];
                for (int i = 0; i < b.Length; i++)
                {
                    if (Used[i]) continue;
                    float dx = point.x - b[i].x, dy = point.y - b[i].y;
                    float squared = dx * dx + dy * dy;
                    if (squared < bestSquared)
                    {
                        bestSquared = squared;
                        bestIndex = i;
                    }
                }
                if (bestIndex < 0) continue;
                Used[bestIndex] = true;
                total += Mathf.Sqrt(bestSquared);
            }
            return total / Mathf.Max(1, Mathf.Min(a.Length, b.Length));
        }

        /// <summary>Reparte PointCloudSize puntos entre los trazos segun su longitud (minimo 1) y los muestrea parejos.</summary>
        internal static Vector2[] SampleCloud(List<Vector2[]> strokes)
        {
            int n = strokes.Count;
            if (n == 0) return new Vector2[0];

            var lengths = new float[n];
            float total = 0f;
            for (int s = 0; s < n; s++)
            {
                lengths[s] = Length(strokes[s]);
                total += lengths[s];
            }

            var counts = new int[n];
            for (int s = 0; s < n; s++) counts[s] = 1;
            int remaining = Mathf.Max(0, PointCloudSize - n);
            if (remaining > 0)
            {
                var fractions = new float[n];
                var order = new int[n];
                int sum = 0;
                for (int s = 0; s < n; s++)
                {
                    float share = total > 0.0001f ? lengths[s] / total * remaining : (float)remaining / n;
                    counts[s] += Mathf.FloorToInt(share);
                    fractions[s] = share - Mathf.Floor(share);
                    order[s] = s;
                    sum += counts[s];
                }
                remaining = PointCloudSize - sum;
                Array.Sort(order, (x, y) => fractions[y] != fractions[x] ? fractions[y].CompareTo(fractions[x]) : x.CompareTo(y));
                for (int k = 0; k < n && remaining > 0; k++, remaining--) counts[order[k]]++;
            }

            int size = 0;
            for (int s = 0; s < n; s++) size += counts[s];
            var cloud = new Vector2[size];
            int write = 0;
            for (int s = 0; s < n; s++) Resample(strokes[s], counts[s], cloud, ref write);
            return cloud;
        }

        private static float Length(Vector2[] points)
        {
            float length = 0f;
            for (int i = 1; i < points.Length; i++) length += Vector2.Distance(points[i - 1], points[i]);
            return length;
        }

        private static void Resample(Vector2[] points, int count, Vector2[] output, ref int write)
        {
            float total = Length(points);
            if (points.Length == 1 || count == 1 || total <= 0.0001f)
            {
                for (int i = 0; i < count; i++) output[write++] = points[0];
                return;
            }

            int segment = 1;
            float previous = 0f, next = Vector2.Distance(points[0], points[1]);
            for (int sample = 0; sample < count; sample++)
            {
                float target = total * sample / Mathf.Max(1, count - 1);
                while (segment < points.Length - 1 && next < target)
                {
                    segment++;
                    previous = next;
                    next += Vector2.Distance(points[segment - 1], points[segment]);
                }
                float local = Mathf.Clamp01((target - previous) / Mathf.Max(0.0001f, next - previous));
                output[write++] = Vector2.LerpUnclamped(points[segment - 1], points[segment], local);
            }
        }

        // ---------------------------------------------------------------- tinta y chamfer

        private const double Unreached = 1e20;
        /// <summary>
        /// Buffers de trabajo, uno por hilo (opt-faseB-cpu): la lectura del sello puede correr en un hilo de fondo mientras el
        /// hilo principal lee otro lienzo (red, laboratorio). Se crean la primera vez que cada hilo los usa y se reutilizan.
        /// </summary>
        private sealed class Scratch
        {
            public readonly bool[] Used = new bool[PointCloudSize * 4];
            public readonly bool[] Mask = new bool[InkMapSize * InkMapSize];
            public readonly double[] Squared = new double[InkMapSize * InkMapSize];
            public readonly double[] Line = new double[InkMapSize];
            public readonly double[] Transformed = new double[InkMapSize];
            public readonly int[] Vertices = new int[InkMapSize];
            public readonly double[] Breaks = new double[InkMapSize + 1];
        }

        [ThreadStatic] private static Scratch scratch;
        private static Scratch Buffers => scratch ??= new Scratch();

        private static void Rasterize(List<Vector2[]> strokes, out float[] distanceMap, out int[] inkPixels)
        {
            const int size = InkMapSize;
            Scratch buffers = Buffers;
            bool[] Mask = buffers.Mask;
            double[] Squared = buffers.Squared, Line = buffers.Line, Transformed = buffers.Transformed;
            Array.Clear(Mask, 0, Mask.Length);
            foreach (var stroke in strokes)
            {
                if (stroke.Length == 1)
                {
                    Mark(Mask, stroke[0].x, stroke[0].y);
                    continue;
                }
                for (int i = 1; i < stroke.Length; i++)
                {
                    float dx = stroke[i].x - stroke[i - 1].x, dy = stroke[i].y - stroke[i - 1].y;
                    int steps = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(dx * dx + dy * dy) * size * 2));
                    for (int k = 0; k <= steps; k++)
                    {
                        float t = (float)k / steps;
                        Mark(Mask, stroke[i - 1].x + dx * t, stroke[i - 1].y + dy * t);
                    }
                }
            }

            int ink = 0;
            for (int i = 0; i < Mask.Length; i++) if (Mask[i]) ink++;
            inkPixels = new int[ink];
            distanceMap = new float[size * size];
            if (ink == 0)
            {
                for (int i = 0; i < distanceMap.Length; i++) distanceMap[i] = 1f;
                return;
            }
            for (int i = 0, w = 0; i < Mask.Length; i++)
            {
                if (Mask[i]) inkPixels[w++] = i;
                Squared[i] = Mask[i] ? 0.0 : Unreached;
            }

            // Transformada de distancia exacta (Felzenszwalb y Huttenlocher): columnas y despues filas.
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++) Line[y] = Squared[y * size + x];
                LowerEnvelope(buffers);
                for (int y = 0; y < size; y++) Squared[y * size + x] = Transformed[y];
            }
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++) Line[x] = Squared[y * size + x];
                LowerEnvelope(buffers);
                for (int x = 0; x < size; x++) distanceMap[y * size + x] = Mathf.Min(1f, (float)Math.Sqrt(Transformed[x]) / size);
            }
        }

        private static void Mark(bool[] Mask, float x, float y)
        {
            int cx = Mathf.RoundToInt(Mathf.Clamp01(x) * (InkMapSize - 1));
            int cy = Mathf.RoundToInt(Mathf.Clamp01(y) * (InkMapSize - 1));
            for (int oy = -InkRadius; oy <= InkRadius; oy++)
                for (int ox = -InkRadius; ox <= InkRadius; ox++)
                {
                    if (ox * ox + oy * oy > InkRadius * InkRadius) continue;
                    int px = cx + ox, py = cy + oy;
                    if (px < 0 || px >= InkMapSize || py < 0 || py >= InkMapSize) continue;
                    Mask[py * InkMapSize + px] = true;
                }
        }

        private static void LowerEnvelope(Scratch buffers)
        {
            int[] Vertices = buffers.Vertices;
            double[] Breaks = buffers.Breaks, Line = buffers.Line, Transformed = buffers.Transformed;
            int top = 0;
            Vertices[0] = 0;
            Breaks[0] = -Unreached;
            Breaks[1] = Unreached;
            for (int i = 1; i < InkMapSize; i++)
            {
                double crossing = Crossing(Line, i, Vertices[top]);
                while (crossing <= Breaks[top])
                {
                    top--;
                    crossing = Crossing(Line, i, Vertices[top]);
                }
                top++;
                Vertices[top] = i;
                Breaks[top] = crossing;
                Breaks[top + 1] = Unreached;
            }

            top = 0;
            for (int i = 0; i < InkMapSize; i++)
            {
                while (Breaks[top + 1] < i) top++;
                int offset = i - Vertices[top];
                Transformed[i] = offset * offset + Line[Vertices[top]];
            }
        }

        private static double Crossing(double[] Line, int index, int vertex) =>
            (Line[index] + (double)index * index - (Line[vertex] + (double)vertex * vertex)) / (2 * index - 2 * vertex);

        public static ChamferScore Chamfer(MatchShape candidate, MatchShape template)
        {
            if (candidate.InkPixels.Length == 0 || template.InkPixels.Length == 0)
                return new ChamferScore { Distance = 1f, ContaminationRisk = 1f };

            Directed(candidate, template, out float toTemplate, out float explained);
            Directed(template, candidate, out float toCandidate, out float covered);

            int softCandidate = 0, softTemplate = 0, overlap = 0;
            for (int i = 0; i < candidate.DistanceMap.Length; i++)
            {
                bool a = candidate.DistanceMap[i] <= SoftDistance, b = template.DistanceMap[i] <= SoftDistance;
                if (a) softCandidate++;
                if (b) softTemplate++;
                if (a && b) overlap++;
            }

            var score = new ChamferScore
            {
                Distance = Mathf.Clamp01((toTemplate + toCandidate) * 0.5f / ChamferDistanceNormalizer),
                CandidateExplained = Mathf.Clamp01(explained),
                TemplateCovered = Mathf.Clamp01(covered),
                SoftDice = softCandidate > 0 && softTemplate > 0 ? Mathf.Clamp01(overlap * 2f / (softCandidate + softTemplate)) : 0f
            };
            score.Score = Mathf.Clamp01(1f - score.Distance);
            score.InkScore = Mathf.Clamp01(score.Score * 0.34f + score.CandidateExplained * 0.26f +
                                           score.TemplateCovered * 0.26f + score.SoftDice * 0.14f);
            score.ContaminationRisk = Mathf.Clamp01(
                Mathf.Clamp01((1f - score.CandidateExplained - 0.28f) / 0.42f) * 0.62f +
                Mathf.Clamp01((1f - score.TemplateCovered - 0.48f) / 0.34f) * 0.24f +
                Mathf.Clamp01((score.Distance - 0.5f) / 0.4f) * 0.14f);
            return score;
        }

        private static void Directed(MatchShape source, MatchShape target, out float average, out float explained)
        {
            float total = 0f;
            int near = 0;
            foreach (int pixel in source.InkPixels)
            {
                float d = target.DistanceMap[pixel];
                total += d;
                if (d <= ExplainedDistance) near++;
            }
            average = total / source.InkPixels.Length;
            explained = (float)near / source.InkPixels.Length;
        }
    }
}

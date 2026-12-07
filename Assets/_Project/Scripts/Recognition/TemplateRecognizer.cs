using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Glyphs;
using SpellSimulator.Parsing;

namespace SpellSimulator.Recognition
{
    public enum TemplateStatus { Unknown, Valid, ValidMessy, Ambiguous, Contaminated }

    /// <summary>Lectura de un candidato por plantillas (RecognizedSymbol de la referencia, solo lo que usa la mezcla).</summary>
    public struct TemplateResult
    {
        /// <summary>Mejor entrada (aceptada o no). Null si no hay plantillas.</summary>
        public GlyphEntry Best;
        public float Confidence;
        public bool Recognized;
        public TemplateStatus Status;
        /// <summary>Giro del glifo respecto de su plantilla (grados antihorarios, Y arriba), como GlyphPrediction.RotationDeg.</summary>
        public float RotationDeg;
        public float CandidateExplained, TemplateCovered, StructureScore;
    }

    /// <summary>
    /// Reconocedor determinista por plantillas del diccionario: $P + chamfer mezclados con estructura, capa, tamano y
    /// prolijidad. Port de parser/recognition/{examples,entries,features,thresholds,scoring,recognizeCandidates}.ts y
    /// parser/signRotation.ts de la referencia. Logica pura.
    /// </summary>
    public sealed class TemplateRecognizer
    {
        // parser/recognition/constants.ts y config.recognition
        public const float MinConfidence = 0.48f;
        public const float AmbiguityGap = 0.065f;
        public const float ContaminationThreshold = 0.5f;
        public const float MinTemplateCoverage = 0.55f;
        private const int SimpleSignStrokeLimit = 6;
        private const int SimpleSignFloorStrokeLimit = 2;
        private const float SimpleSignFloorScore = 0.86f;
        private const float SimpleSignFloorConfidence = 0.54f;
        private const float SimpleSignMinCoverage = 0.78f;
        private const string RegionSignId = "region";
        public const float RegionMinLineSpread = 0.14f;
        private const float RegionFullLineSpread = 0.26f;
        private const float RegionFlatConfidenceCap = 0.34f;
        private const float ShapeResampleStep = 0.12f;
        private const float StraightCurvatureLimit = 1.1f;
        private const float LoopCloseFraction = 0.24f;
        private const float SimplifiedStrokeMinLength = 0.07f;
        // parser/signRotation.ts
        private const float CanonicalSignAngleDeg = 270f;
        private const float SignToleranceDeg = 15f;
        private static readonly float[] SignRotations = { -SignToleranceDeg, 0f, SignToleranceDeg };

        internal struct Features
        {
            public float AspectRatio, Straightness, LoopRatio, LineSpread, OrientationDeg;
            public int StrokeCount;
            public float[] Profile;
        }

        internal sealed class Entry
        {
            public GlyphEntry Glyph;
            public Features Template;
            public readonly List<MatchShape> Examples = new List<MatchShape>(2);
        }

        private static readonly ConditionalWeakTable<GlyphDictionary, TemplateRecognizer> Cache =
            new ConditionalWeakTable<GlyphDictionary, TemplateRecognizer>();

        private readonly List<Entry> entries = new List<Entry>();

        internal IReadOnlyList<Entry> Entries => entries;

        /// <summary>Plantillas preparadas una sola vez por diccionario.</summary>
        public static TemplateRecognizer For(GlyphDictionary dictionary) => Cache.GetValue(dictionary, d => new TemplateRecognizer(d));

        private TemplateRecognizer(GlyphDictionary dictionary)
        {
            // Sigilos primero y despues signos, en orden estable (recognitionEntriesFor).
            var glyphs = new List<GlyphEntry>(dictionary.Entries);
            glyphs.Sort((a, b) => a.Kind != b.Kind ? a.Kind.CompareTo(b.Kind) : string.CompareOrdinal(a.Id, b.Id));
            foreach (var glyph in glyphs)
            {
                if (glyph.Kind == GlyphKind.Unknown || glyph.TemplateStrokes.Count == 0) continue;
                var entry = new Entry { Glyph = glyph, Template = FeaturesOf(glyph.TemplateStrokes) };
                entry.Examples.Add(ShapeMatcher.Prepare(glyph.TemplateStrokes, 0f));

                // Ejemplo simplificado: sin los trazos decorativos minimos.
                var simplified = new List<List<Vector2>>();
                foreach (var stroke in glyph.TemplateStrokes)
                    if (PathLength(stroke) >= SimplifiedStrokeMinLength) simplified.Add(stroke);
                if (simplified.Count >= 2 && simplified.Count != glyph.TemplateStrokes.Count)
                    entry.Examples.Add(ShapeMatcher.Prepare(simplified, 0f));
                entries.Add(entry);
            }
        }

        // ---------------------------------------------------------------- candidato

        /// <summary>El candidato en el marco con que se compara con un tipo de glifo (recognitionPlanForSymbol).</summary>
        internal sealed class Plan
        {
            /// <summary>Giro (antihorario) ya aplicado al candidato antes de comparar.</summary>
            public float BaseRotationDeg;
            public float[] Rotations;
            public MatchShape[] Shapes;
            public Features Features;
        }

        /// <summary>
        /// Los sigilos se comparan sin importar el giro. Los signos se llevan antes a la pose canonica (abajo del anillo)
        /// segun su posicion y solo se toleran +-15 grados: el giro es parte de lo que significan.
        /// </summary>
        internal static Plan BuildPlan(GlyphKind kind, SymbolCandidate candidate)
        {
            var strokes = new List<List<Vector2>>(candidate.Strokes.Strokes.Count);
            float baseRotation = kind == GlyphKind.Sign
                ? GeometryUtils.NormalizeAngleDeg(CanonicalSignAngleDeg - candidate.AngleDeg)
                : 0f;
            foreach (var stroke in candidate.Strokes.Strokes)
            {
                if (baseRotation == 0f) { strokes.Add(stroke.Points); continue; }
                var rotated = new List<Vector2>(stroke.Points.Count);
                foreach (var p in stroke.Points) rotated.Add(GeometryUtils.RotatePointAroundPivot(p, candidate.Center, baseRotation));
                strokes.Add(rotated);
            }

            var plan = new Plan
            {
                BaseRotationDeg = baseRotation,
                Rotations = kind == GlyphKind.Sign ? SignRotations : ShapeMatcher.FullRotations,
                Features = FeaturesOf(strokes)
            };
            plan.Shapes = new MatchShape[plan.Rotations.Length];
            for (int r = 0; r < plan.Rotations.Length; r++) plan.Shapes[r] = ShapeMatcher.Prepare(strokes, plan.Rotations[r]);
            return plan;
        }

        /// <summary>1 si la capa esta permitida; 0.72 en el borde entre capas; 0.34 en la equivocada (allowedLayerScore).</summary>
        internal static float LayerScore(GlyphEntry entry, SymbolCandidate candidate)
        {
            if (entry.AllowedLayers.Length == 0) return 0.75f;
            if (Array.IndexOf(entry.AllowedLayers, LayerName(candidate.Layer)) >= 0) return 1f;
            return candidate.NearBoundary ? 0.72f : 0.34f;
        }

        internal static string LayerName(RingLayer layer)
        {
            switch (layer)
            {
                case RingLayer.Center: return "center";
                case RingLayer.Middle: return "middle";
                case RingLayer.Outer: return "outer";
                default: return "boundary";
            }
        }

        private struct Scored
        {
            public GlyphEntry Glyph;
            public float Confidence, Structure, RotationDeg;
            public ShapeMatch Match;
        }

        private readonly ConditionalWeakTable<SymbolCandidate, StrongBox<TemplateResult>> results =
            new ConditionalWeakTable<SymbolCandidate, StrongBox<TemplateResult>>();

        /// <summary>Lectura por plantillas del candidato (memorizada: las hipotesis de agrupado repiten candidatos).</summary>
        public TemplateResult Recognize(SymbolCandidate candidate) =>
            results.GetValue(candidate, c => new StrongBox<TemplateResult>(Score(c))).Value;

        private TemplateResult Score(SymbolCandidate candidate)
        {
            Plan sigilPlan = null, signPlan = null;
            Scored best = default, second = default;
            float secondSameKind = 0f, bestOfSigil = 0f, secondOfSigil = 0f, bestOfSign = 0f, secondOfSign = 0f;

            foreach (var entry in entries)
            {
                bool sign = entry.Glyph.Kind == GlyphKind.Sign;
                Plan plan = sign ? signPlan ??= BuildPlan(GlyphKind.Sign, candidate) : sigilPlan ??= BuildPlan(GlyphKind.Sigil, candidate);

                Scored own = default;
                foreach (var example in entry.Examples)
                {
                    Scored scored = ScoreEntry(entry, example, candidate, plan);
                    if (own.Glyph == null || scored.Confidence > own.Confidence) own = scored;
                }

                if (sign) Rank(own.Confidence, ref bestOfSign, ref secondOfSign);
                else Rank(own.Confidence, ref bestOfSigil, ref secondOfSigil);

                if (best.Glyph == null || own.Confidence > best.Confidence) { second = best; best = own; }
                else if (second.Glyph == null || own.Confidence > second.Confidence) second = own;
            }

            if (best.Glyph == null) return new TemplateResult();
            secondSameKind = best.Glyph.Kind == GlyphKind.Sign ? secondOfSign : secondOfSigil;

            ChamferScore ink = best.Match.Chamfer;
            bool accepted = best.Confidence >= MinConfidence &&
                            ink.Unexplained <= ContaminationThreshold &&
                            ink.TemplateCovered >= MinTemplateCoverage &&
                            LayerScore(best.Glyph, candidate) >= 0.7f;
            TemplateStatus status = StatusOf(candidate, best, Mathf.Max(second.Confidence, secondSameKind), accepted);

            return new TemplateResult
            {
                Best = best.Glyph,
                Confidence = best.Confidence,
                Status = status,
                Recognized = best.Confidence >= MinConfidence && (status == TemplateStatus.Valid || status == TemplateStatus.ValidMessy),
                RotationDeg = best.RotationDeg,
                CandidateExplained = ink.CandidateExplained,
                TemplateCovered = ink.TemplateCovered,
                StructureScore = best.Structure
            };
        }

        private static void Rank(float value, ref float first, ref float second)
        {
            if (value > first) { second = first; first = value; }
            else if (value > second) second = value;
        }

        private static float Overdraw(SymbolCandidate candidate)
        {
            candidate.Strokes.GetBounds(out Vector2 min, out Vector2 max);
            float length = 0f;
            foreach (var s in candidate.Strokes.Strokes) length += GeometryUtils.StrokeLength(s);
            float perimeter = Mathf.Max(1e-6f, (max.x - min.x + max.y - min.y) * 2f);
            return Mathf.Clamp01(length / perimeter - 0.72f);
        }

        private static TemplateStatus StatusOf(SymbolCandidate candidate, in Scored best, float competitor, bool accepted)
        {
            ChamferScore ink = best.Match.Chamfer;
            bool contaminated =
                (ink.ContaminationRisk >= 0.62f && ink.Unexplained >= ContaminationThreshold * 0.68f) ||
                (candidate.SizeNorm >= 0.42f && ink.Unexplained >= ContaminationThreshold * 0.52f && best.Confidence < 0.7f) ||
                (ink.Unexplained >= 0.42f && ink.TemplateCovered <= 0.82f && best.Confidence < 0.72f) ||
                (ink.Unexplained >= ContaminationThreshold && ink.TemplateCovered >= MinTemplateCoverage);
            if (contaminated) return TemplateStatus.Contaminated;
            if (ink.TemplateCovered < MinTemplateCoverage)
                return best.Confidence >= MinConfidence * 0.9f ? TemplateStatus.Ambiguous : TemplateStatus.Unknown;
            if (best.Structure < 0.42f && best.Confidence < 0.7f) return TemplateStatus.Ambiguous;
            if (!accepted) return TemplateStatus.Unknown;

            bool clearInk = ink.InkScore >= 0.92f && ink.CandidateExplained >= 0.98f && ink.TemplateCovered >= 0.98f;
            if (!clearInk && best.Confidence - competitor < AmbiguityGap) return TemplateStatus.Ambiguous;
            bool messy = Overdraw(candidate) >= 0.24f || candidate.Neatness <= 0.74f ||
                         (ink.CandidateExplained >= 0.9f && ink.SoftDice < 0.74f);
            return messy ? TemplateStatus.ValidMessy : TemplateStatus.Valid;
        }

        private static Scored ScoreEntry(Entry entry, MatchShape example, SymbolCandidate candidate, Plan plan)
        {
            ShapeMatch match = ShapeMatcher.Score(plan.Shapes, plan.Rotations, example);
            ChamferScore ink = match.Chamfer;
            bool sign = entry.Glyph.Kind == GlyphKind.Sign;
            bool region = sign && entry.Glyph.Id == RegionSignId;
            Features template = entry.Template;
            Features features = plan.Features;

            float matcherConfidence = Mathf.Clamp01(match.PScore * 0.45f + ink.Score * 0.35f);
            float structure = Structure(sign, region, features, template, match, out float countScore, out float lineSpreadScore);
            float layer = LayerScore(entry.Glyph, candidate);
            float size = RangeScore(candidate.SizeNorm, 0.045f, 0.46f);

            bool simple = sign && template.StrokeCount <= SimpleSignStrokeLimit;
            float multiplier = simple ? 0.42f + countScore * 0.58f : 1f;
            float cap = simple && ink.TemplateCovered < SimpleSignMinCoverage ? 0.44f : 1f;
            if (structure < 0.18f && ink.TemplateCovered < 0.5f) cap = Mathf.Min(cap, 0.44f);
            if (region) cap = Mathf.Min(cap, RegionFlatConfidenceCap + lineSpreadScore * 0.66f);
            float floor = sign && !region && candidate.Layer != RingLayer.Center &&
                          template.StrokeCount <= SimpleSignFloorStrokeLimit && features.StrokeCount == template.StrokeCount &&
                          structure >= SimpleSignFloorScore && ink.TemplateCovered >= 0.34f && ink.CandidateExplained >= 0.3f
                ? SimpleSignFloorConfidence : 0f;

            float contextual = matcherConfidence * 0.66f + structure * 0.16f + layer * 0.09f + size * 0.04f + candidate.Neatness * 0.05f;
            float lifted = Mathf.Min(contextual, matcherConfidence + 0.04f);
            return new Scored
            {
                Glyph = entry.Glyph,
                Confidence = Mathf.Max(Mathf.Min(Mathf.Clamp01(lifted * multiplier), cap), floor),
                Structure = structure,
                RotationDeg = GeometryUtils.NormalizeAngleDeg(-(plan.BaseRotationDeg + match.RotationDeg)),
                Match = match
            };
        }

        private static float RangeScore(float value, float min, float max)
        {
            if (value < min) return Mathf.Clamp01(value / Mathf.Max(0.001f, min));
            return value > max ? Mathf.Clamp01(1f - (value - max) / Mathf.Max(0.001f, max)) : 1f;
        }

        // ---------------------------------------------------------------- estructura

        private static float Structure(bool sign, bool region, in Features candidate, in Features template, in ShapeMatch match,
            out float countScore, out float lineSpreadScore)
        {
            float blend = 1f - Mathf.Abs(match.RotationDeg % 180f + (match.RotationDeg < 0f ? 180f : 0f) - 90f) / 90f;
            float adjusted = Mathf.Exp(Mathf.Log(Mathf.Max(0.001f, candidate.AspectRatio)) * (1f - blend * 2f));
            float aspect = Mathf.Clamp01(1f - Mathf.Abs(Mathf.Log(adjusted / Mathf.Max(0.001f, template.AspectRatio))) / 1.1f);

            bool overdrawCompatible = match.Chamfer.CandidateExplained >= 0.9f && match.Chamfer.TemplateCovered >= 0.82f &&
                                      match.Chamfer.Unexplained <= 0.16f;
            countScore = candidate.StrokeCount > 0 && template.StrokeCount > 0
                ? Mathf.Clamp01(1f - (float)Mathf.Abs(candidate.StrokeCount - template.StrokeCount) / Mathf.Max(candidate.StrokeCount, template.StrokeCount))
                : 0f;
            float profile = ProfileCompatibility(candidate.Profile, template.Profile);
            if (overdrawCompatible && candidate.StrokeCount > template.StrokeCount)
            {
                countScore = Mathf.Max(countScore, 0.86f);
                profile = Mathf.Max(profile, 0.82f);
            }

            float axisDelta = Mathf.Abs(Mathf.DeltaAngle(candidate.OrientationDeg + match.RotationDeg, template.OrientationDeg));
            float axis = Mathf.Clamp01(1f - Mathf.Min(axisDelta, Mathf.Abs(180f - axisDelta)) / 90f);
            float shape = Mathf.Clamp01((1f - Mathf.Abs(candidate.Straightness - template.Straightness)) * 0.7f +
                                        (1f - Mathf.Abs(candidate.LoopRatio - template.LoopRatio)) * 0.3f);
            lineSpreadScore = region
                ? Mathf.Clamp01((candidate.LineSpread - RegionMinLineSpread) / Mathf.Max(0.001f, RegionFullLineSpread - RegionMinLineSpread))
                : 1f;

            float score;
            if (sign)
            {
                float strokes = template.StrokeCount <= SimpleSignStrokeLimit
                    ? countScore * 0.58f + profile * 0.42f
                    : countScore * 0.24f + profile * 0.76f;
                score = strokes * 0.68f + aspect * 0.2f + axis * 0.12f;
            }
            else score = shape * 0.5f + aspect * 0.2f + profile * 0.18f + countScore * 0.12f;

            if (region) score = Mathf.Min(score, RegionFlatConfidenceCap + lineSpreadScore * 0.66f);
            return Mathf.Clamp01(score);
        }

        private static float ProfileCompatibility(float[] a, float[] b)
        {
            int count = Mathf.Max(a.Length, b.Length);
            if (count == 0) return 1f;
            float distance = 0f;
            for (int i = 0; i < count; i++)
                distance += Mathf.Abs((i < a.Length ? a[i] : 0f) - (i < b.Length ? b[i] : 0f));
            return Mathf.Clamp01(1f - distance / 1.4f);
        }

        private static float PathLength(IReadOnlyList<Vector2> points)
        {
            float length = 0f;
            for (int i = 1; i < points.Count; i++) length += Vector2.Distance(points[i - 1], points[i]);
            return length;
        }

        internal static Features FeaturesOf(IReadOnlyList<IReadOnlyList<Vector2>> strokes)
        {
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = new Vector2(float.MinValue, float.MinValue);
            Vector2 sum = Vector2.zero;
            int count = 0;
            foreach (var stroke in strokes)
                foreach (var p in stroke)
                {
                    min = Vector2.Min(min, p);
                    max = Vector2.Max(max, p);
                    sum += p;
                    count++;
                }
            if (count == 0) { min = max = Vector2.zero; }
            Vector2 centroid = count > 0 ? sum / count : Vector2.zero;

            // Momentos de segundo orden: eje dominante y dispersion transversal a la linea.
            float xx = 0f, xy = 0f, yy = 0f;
            foreach (var stroke in strokes)
                foreach (var p in stroke)
                {
                    Vector2 d = p - centroid;
                    xx += d.x * d.x;
                    xy += d.x * d.y;
                    yy += d.y * d.y;
                }
            float lineSpread = 0f;
            if (count >= 3)
            {
                float trace = (xx + yy) / count;
                float root = Mathf.Sqrt(Mathf.Max(0f, (xx - yy) * (xx - yy) + 4f * xy * xy)) / count;
                float major = (trace + root) * 0.5f, minor = (trace - root) * 0.5f;
                if (major > 0.000001f * 0.000001f) lineSpread = Mathf.Clamp01(Mathf.Sqrt(Mathf.Max(0f, minor) / major));
            }

            var lengths = new List<float>(strokes.Count);
            float total = 0f;
            foreach (var stroke in strokes)
            {
                float length = PathLength(stroke);
                if (length <= 0.000001f) continue;
                lengths.Add(length);
                total += length;
            }
            lengths.Sort((a, b) => b.CompareTo(a));
            var profile = new float[lengths.Count];
            for (int i = 0; i < profile.Length; i++) profile[i] = lengths[i] / total;

            ShapeSignature(strokes, min, Mathf.Max(max.x - min.x, max.y - min.y, 0.000001f), out float straightness, out float loopRatio);

            return new Features
            {
                AspectRatio = Mathf.Max(0.001f, max.x - min.x) / Mathf.Max(0.001f, max.y - min.y),
                StrokeCount = strokes.Count,
                OrientationDeg = count >= 2 ? GeometryUtils.NormalizeAngleDeg(0.5f * Mathf.Atan2(2f * xy, xx - yy) * Mathf.Rad2Deg) : 0f,
                Profile = profile,
                LineSpread = lineSpread,
                Straightness = straightness,
                LoopRatio = loopRatio
            };
        }

        /// <summary>Fraccion recta y fraccion en lazos cerrados del arco total de tinta (shapeSignature).</summary>
        private static void ShapeSignature(IReadOnlyList<IReadOnlyList<Vector2>> strokes, Vector2 min, float scale,
            out float straightness, out float loopRatio)
        {
            float straight = 0f, curved = 0f, total = 0f, loops = 0f;
            var normalized = new List<Vector2>();
            var resampled = new List<Vector2>();
            foreach (var stroke in strokes)
            {
                if (stroke.Count < 2) continue;
                normalized.Clear();
                foreach (var p in stroke) normalized.Add((p - min) / scale);
                float length = PathLength(normalized);
                if (length <= 0.000001f) continue;
                total += length;
                if (Vector2.Distance(normalized[0], normalized[normalized.Count - 1]) < LoopCloseFraction * length) loops += length;

                ResampleByStep(normalized, resampled);
                for (int i = 1; i + 1 < resampled.Count; i++)
                {
                    Vector2 a = resampled[i] - resampled[i - 1], b = resampled[i + 1] - resampled[i];
                    float span = (a.magnitude + b.magnitude) * 0.5f;
                    if (span <= 0.000001f) continue;
                    float turn = Mathf.Abs(Mathf.Atan2(a.x * b.y - a.y * b.x, Vector2.Dot(a, b)));
                    if (turn / span <= StraightCurvatureLimit) straight += span;
                    else curved += span;
                }
            }
            float measured = straight + curved;
            straightness = measured > 0f ? Mathf.Clamp01(straight / measured) : 1f;
            loopRatio = total > 0f ? Mathf.Clamp01(loops / total) : 0f;
        }

        private static void ResampleByStep(List<Vector2> points, List<Vector2> result)
        {
            result.Clear();
            result.Add(points[0]);
            float carry = 0f;
            for (int i = 1; i < points.Count; i++)
            {
                Vector2 previous = points[i - 1], current = points[i];
                float segment = Vector2.Distance(previous, current);
                if (segment <= 0.000001f) continue;
                float position = carry;
                while (position + ShapeResampleStep <= segment)
                {
                    position += ShapeResampleStep;
                    result.Add(Vector2.LerpUnclamped(previous, current, position / segment));
                }
                carry = position - segment;
            }
            if (Vector2.Distance(result[result.Count - 1], points[points.Count - 1]) > ShapeResampleStep * 0.5f)
                result.Add(points[points.Count - 1]);
        }
    }
}

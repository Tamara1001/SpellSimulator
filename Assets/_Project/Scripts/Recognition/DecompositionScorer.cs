using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Glyphs;
using SpellSimulator.Parsing;

namespace SpellSimulator.Recognition
{
    /// <summary>
    /// "Wholeness" de un grupo de trazos: cuanto se lee como un glifo completo (no cual). Mejor match de forma por la capa,
    /// descontando tinta de plantilla sin cubrir y tamanos lejanos al normal de la entrada.
    /// Port de parser/recognition/decompositionScorer.ts de la referencia. Logica pura.
    /// </summary>
    public static class DecompositionScorer
    {
        // parser/recognition/constants.ts y config.renderer.effectSize.defaultReferenceSizeNorm
        public const float DominantSigilScore = 0.85f;
        public const float CoverageFloor = 0.3f;
        public const float CoverageFull = 0.8f;
        public const float SizeRatioMin = 0.45f;
        public const float SigilSizeRatioMax = 2.2f;
        public const float SignSizeRatioMax = 1.5f;
        public const float SizeRatioFade = 1f;
        public const float DefaultReferenceSizeNorm = 0.3f;

        public static float Wholeness(SymbolCandidate candidate, GlyphDictionary dictionary)
        {
            TemplateRecognizer.Plan sigilPlan = null, signPlan = null;
            float best = 0f;
            // Las entradas vienen sigilos primero: con un sigilo claro no hace falta mirar los signos.
            foreach (var entry in TemplateRecognizer.For(dictionary).Entries)
            {
                bool sign = entry.Glyph.Kind == GlyphKind.Sign;
                if (sign && best >= DominantSigilScore) break;
                float layer = TemplateRecognizer.LayerScore(entry.Glyph, candidate);
                if (layer < 0.5f) continue;

                float reference = entry.Glyph.ReferenceSizeNorm > 0f ? entry.Glyph.ReferenceSizeNorm : DefaultReferenceSizeNorm;
                float prior = SizePrior(sign, candidate.SizeNorm / reference);
                if (layer * prior <= best) continue;   // el match no pasa de 1: esta entrada ya no puede ganar

                var plan = sign
                    ? signPlan ??= TemplateRecognizer.BuildPlan(GlyphKind.Sign, candidate)
                    : sigilPlan ??= TemplateRecognizer.BuildPlan(GlyphKind.Sigil, candidate);
                foreach (var example in entry.Examples)
                {
                    ShapeMatch match = ShapeMatcher.Score(plan.Shapes, plan.Rotations, example, chamferLeadsRotation: true);
                    float coverage = Mathf.Clamp01((match.Chamfer.TemplateCovered - CoverageFloor) / (CoverageFull - CoverageFloor));
                    best = Mathf.Max(best, match.Confidence * layer * coverage * prior);
                }
            }
            return best;
        }

        private static float SizePrior(bool sign, float ratio)
        {
            if (ratio < SizeRatioMin) return Mathf.Clamp01(ratio / SizeRatioMin);
            float ceiling = sign ? SignSizeRatioMax : SigilSizeRatioMax;
            return ratio > ceiling ? Mathf.Clamp01(1f - (ratio - ceiling) / SizeRatioFade) : 1f;
        }

        public static float Wholeness(DrawingSession strokes, RingInfo ring, GlyphDictionary dictionary) =>
            Wholeness(SymbolCandidate.Build(strokes, ring.Center, ring.Radius), dictionary);
    }
}

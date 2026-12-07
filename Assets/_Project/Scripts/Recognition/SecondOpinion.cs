using System;
using System.Collections.Generic;
using UnityEngine;
using SpellSimulator.Glyphs;
using SpellSimulator.Parsing;

namespace SpellSimulator.Recognition
{
    /// <summary>Como pesa el reconocedor de plantillas contra el modelo.</summary>
    public enum SecondOpinionMode
    {
        /// <summary>Solo el modelo.</summary>
        Off,
        /// <summary>Las plantillas solo opinan sobre los candidatos que el modelo rechaza.</summary>
        Rescue,
        /// <summary>Mezcla de la referencia (acceptMlResult): el modelo tiene que ganarle a la plantilla.</summary>
        Reference
    }

    /// <summary>Que lectura queda tras la mezcla.</summary>
    public enum OpinionSource { Model, Template, None }

    /// <summary>Reglas de mezcla modelo/plantillas. Port de parser/ml/acceptance.ts y config.recognition.ml. Logica pura.</summary>
    public static class SecondOpinion
    {
        public const float AcceptConfidence = 0.74f;
        public const float AcceptMargin = 0.16f;
        public const float OverrideConfidence = 0.84f;
        public const float OverrideMargin = 0.18f;
        public const float SuperConfidence = 0.94f;
        public const float SuperMargin = 0.28f;

        /// <summary>Capa aceptada para una prediccion del modelo: tambien vale el borde entre capas (ml/dictionary.ts).</summary>
        public static bool LayerAccepts(GlyphEntry entry, SymbolCandidate candidate)
        {
            if (entry.AllowedLayers.Length == 0) return candidate.Layer != RingLayer.Outside;
            return Array.IndexOf(entry.AllowedLayers, TemplateRecognizer.LayerName(candidate.Layer)) >= 0 || candidate.NearBoundary;
        }

        /// <summary>Margen del modelo: primera clase menos la segunda.</summary>
        public static float Margin(IReadOnlyList<float> probabilities, int best)
        {
            float second = 0f;
            for (int i = 0; i < probabilities.Count; i++)
                if (i != best) second = Mathf.Max(second, probabilities[i]);
            return probabilities[best] - second;
        }

        private static bool VerifierPassed(in TemplateResult template)
        {
            if (template.Status == TemplateStatus.Contaminated) return false;
            if (template.Recognized || template.Status == TemplateStatus.Ambiguous) return true;
            bool signal = template.Confidence >= 0.36f;
            bool ink = template.CandidateExplained >= 0.42f && template.TemplateCovered >= 0.34f && 1f - template.CandidateExplained <= 0.72f;
            return signal && (ink || template.StructureScore >= 0.5f);
        }

        /// <summary>Si el modelo manda sobre la plantilla (acceptMlResult). Si no, queda lo que diga la plantilla.</summary>
        public static bool AcceptModel(GlyphEntry model, float confidence, float margin, SymbolCandidate candidate,
            in TemplateResult template)
        {
            if (model.Kind == GlyphKind.Unknown || !LayerAccepts(model, candidate)) return false;
            if (model.Id == "region" && LineSpread(candidate) < TemplateRecognizer.RegionMinLineSpread) return false;

            bool super = confidence >= SuperConfidence && margin >= SuperMargin;
            if (template.Recognized && template.Best.Id == model.Id)
                return confidence > template.Confidence && (super || confidence >= AcceptConfidence && margin >= AcceptMargin);
            if (super) return true;
            if (!template.Recognized)
                return VerifierPassed(template) && confidence >= AcceptConfidence && margin >= AcceptMargin;
            return confidence >= OverrideConfidence && confidence >= template.Confidence + OverrideMargin && margin >= AcceptMargin;
        }

        /// <summary>
        /// Resuelve un candidato. <paramref name="modelOk"/> es lo que decidiria el pipeline sin plantillas.
        /// </summary>
        public static OpinionSource Resolve(SecondOpinionMode mode, bool modelOk, GlyphEntry model, float confidence, float margin,
            SymbolCandidate candidate, in TemplateResult template)
        {
            if (mode == SecondOpinionMode.Rescue)
                return modelOk ? OpinionSource.Model : template.Recognized ? OpinionSource.Template : OpinionSource.None;
            if (AcceptModel(model, confidence, margin, candidate, template)) return OpinionSource.Model;
            // En la referencia, si el modelo no manda queda la lectura de plantilla, aunque coincida con el.
            return template.Recognized ? OpinionSource.Template : OpinionSource.None;
        }

        private static float LineSpread(SymbolCandidate candidate)
        {
            var strokes = new List<List<Vector2>>(candidate.Strokes.Strokes.Count);
            foreach (var s in candidate.Strokes.Strokes) strokes.Add(s.Points);
            return TemplateRecognizer.FeaturesOf(strokes).LineSpread;
        }
    }
}

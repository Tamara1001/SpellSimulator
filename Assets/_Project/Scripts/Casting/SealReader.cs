using System.Collections.Generic;
using SpellSimulator.Compiler;
using SpellSimulator.Core;
using SpellSimulator.Glyphs;
using SpellSimulator.Parsing;
using SpellSimulator.Player;
using SpellSimulator.Recognition;

namespace SpellSimulator.Casting
{
    /// <summary>Cuando se usa la busqueda de particiones de la referencia (PartitionGrouper).</summary>
    public enum PartitionMode
    {
        Off,
        /// <summary>Solo si ninguna de las agrupaciones simples dio un hechizo valido.</summary>
        Fallback,
        /// <summary>Reemplaza a las agrupaciones simples en anillos completos, como la referencia.</summary>
        Replace
    }

    /// <summary>Mejoras de reconocimiento activables. Los valores por defecto salen de medir con HarnessRecognitionBench.</summary>
    public struct RecognitionOptions
    {
        public SecondOpinionMode SecondOpinion;
        public PartitionMode Partition;

        /// <summary>
        /// Segunda opinion encendida en PC (banco 2026-12-07: 244 → 312 de 399 sellos, sin perder ninguno). En VR queda
        /// apagada hasta medir su costo en Quest (+75 ms por lectura en PC). La particion no mejora: apagada.
        /// </summary>
        public static RecognitionOptions Default => new RecognitionOptions
        {
            SecondOpinion = PlatformDetector.IsVR ? SecondOpinionMode.Off : SecondOpinionMode.Reference,
            Partition = PartitionMode.Off
        };
    }

    /// <summary>Una lectura completa de un sello: AST, hechizo compilado y predicciones de sus candidatos.</summary>
    public struct SealReading
    {
        public GlyphAST Ast;
        public SpellIR Spell;
        public GlyphPrediction[] Predictions;

        /// <summary>Valido gana; si empatan, gana el sigilo mas confiable.</summary>
        public bool IsBetterThan(SealReading other)
        {
            if (Spell.valid != other.Spell.valid) return Spell.valid;
            return (Ast.PrimarySigil?.Confidence ?? 0f) > (other.Ast.PrimarySigil?.Confidence ?? 0f);
        }
    }

    /// <summary>
    /// Lectura guiada por reconocimiento (agrupaciones simples; la busqueda de particiones completa es opcional):
    /// prueba varias agrupaciones del mismo dibujo y se queda con la que el modelo entiende mejor.
    /// 1) afinidad, 2) afinidad con la capa media fusionada al sigilo (en el mismo batch), 3) si nada fue valido, el sigilo
    /// sin sus partes sueltas (que pasan a ser signos), 4) radial.
    /// </summary>
    public static class SealReader
    {
        public static SealReading Read(DrawingSession cleaned, IGlyphClassifier classifier, GlyphDictionary dictionary, float time,
            RecognitionOptions? options = null)
        {
            RecognitionOptions settings = options ?? RecognitionOptions.Default;
            ParsedSeal affinity = SealParser.Parse(cleaned, GroupingMode.Affinity);
            bool partition = settings.Partition != PartitionMode.Off && affinity.Ring.Found && affinity.Ring.Complete;
            if (partition && settings.Partition == PartitionMode.Replace)
                return ReadPartition(cleaned, affinity.Ring, classifier, dictionary, time, settings);

            SealReading best = ReadSimple(cleaned, affinity, classifier, dictionary, time, settings);
            if (best.Spell.valid || !partition) return best;

            SealReading searched = ReadPartition(cleaned, affinity.Ring, classifier, dictionary, time, settings);
            return searched.IsBetterThan(best) ? searched : best;
        }

        private static SealReading ReadPartition(DrawingSession cleaned, RingInfo ring, IGlyphClassifier classifier, GlyphDictionary dictionary,
            float time, RecognitionOptions settings)
        {
            ParsedSeal seal = SealParser.ParsePartition(cleaned, ring,
                strokes => DecompositionScorer.Wholeness(strokes, ring, dictionary));
            return ReadPlain(seal, classifier, dictionary, time, settings);
        }

        private static SealReading ReadSimple(DrawingSession cleaned, ParsedSeal affinity, IGlyphClassifier classifier,
            GlyphDictionary dictionary, float time, RecognitionOptions settings)
        {
            SealReading best = ReadWithMergeHypothesis(affinity, classifier, dictionary, time, settings);
            if (best.Spell.valid || !best.Ast.Ring.Found) return best;

            ParsedSeal peeled = SealParser.PeelLooseFromSigil(affinity);
            if (peeled != null)
            {
                SealReading peel = ReadPlain(peeled, classifier, dictionary, time, settings);
                if (peel.IsBetterThan(best)) best = peel;
                if (best.Spell.valid) return best;
            }

            SealReading radial = ReadWithMergeHypothesis(SealParser.Parse(cleaned, GroupingMode.Radial), classifier, dictionary, time, settings);
            return radial.IsBetterThan(best) ? radial : best;
        }

        private static SealReading ReadWithMergeHypothesis(ParsedSeal seal, IGlyphClassifier classifier, GlyphDictionary dictionary, float time,
            RecognitionOptions settings)
        {
            ParsedSeal merged = SealParser.MergeMiddleIntoSigil(seal);

            var candidates = new List<SymbolCandidate>(seal.AllCandidates());
            var sessions = new List<DrawingSession>();
            foreach (var c in candidates) sessions.Add(c.Strokes);
            if (merged != null) sessions.Add(merged.SigilCandidate.Strokes);

            GlyphPrediction[] all = classifier.Classify(sessions);
            var byCandidate = new Dictionary<SymbolCandidate, GlyphPrediction>();
            for (int i = 0; i < candidates.Count; i++) byCandidate[candidates[i]] = all[i];

            SealReading split = Build(seal, byCandidate, dictionary, time, settings);
            if (merged == null) return split;

            byCandidate[merged.SigilCandidate] = all[all.Length - 1];
            SealReading fused = Build(merged, byCandidate, dictionary, time, settings);
            return fused.IsBetterThan(split) ? fused : split;
        }

        private static SealReading ReadPlain(ParsedSeal seal, IGlyphClassifier classifier, GlyphDictionary dictionary, float time,
            RecognitionOptions settings)
        {
            var candidates = new List<SymbolCandidate>(seal.AllCandidates());
            var sessions = new List<DrawingSession>();
            foreach (var c in candidates) sessions.Add(c.Strokes);
            GlyphPrediction[] all = classifier.Classify(sessions);
            var byCandidate = new Dictionary<SymbolCandidate, GlyphPrediction>();
            for (int i = 0; i < candidates.Count; i++) byCandidate[candidates[i]] = all[i];
            return Build(seal, byCandidate, dictionary, time, settings);
        }

        private static SealReading Build(ParsedSeal seal, Dictionary<SymbolCandidate, GlyphPrediction> byCandidate, GlyphDictionary dictionary, float time,
            RecognitionOptions settings)
        {
            var predictions = new List<GlyphPrediction>();
            foreach (var c in seal.AllCandidates()) predictions.Add(byCandidate[c]);

            var reading = new SealReading { Predictions = predictions.ToArray() };
            reading.Ast = GlyphAstBuilder.Build(seal, reading.Predictions, dictionary, settings.SecondOpinion);
            reading.Spell = SpellCompiler.Compile(reading.Ast, time);
            return reading;
        }
    }
}

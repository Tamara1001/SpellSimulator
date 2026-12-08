using System;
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
        Replace,
        /// <summary>
        /// KI-020. Solo si el sigilo de la lectura simple parece llevar un signo pegado (<see cref="SealParser.HasStrayInk"/>),
        /// re-particiona los trazos de ese sigilo y la particion gana si es valida y la simple no, o si las dos son validas con
        /// el mismo sigilo: suma los signos pegados sin perder los sigilos grandes.
        /// </summary>
        Arbitrate
    }

    /// <summary>Mejoras de reconocimiento activables. Los valores por defecto salen de medir con HarnessRecognitionBench.</summary>
    public struct RecognitionOptions
    {
        public SecondOpinionMode SecondOpinion;
        public PartitionMode Partition;

        /// <summary>Argumento de arranque que fuerza la segunda opinion (para medirla en Quest): <c>-recon-segunda on|off</c>.</summary>
        public const string SecondOpinionArg = "-recon-segunda";
        /// <summary>Argumento de arranque que escribe en el log cuanto tarda cada lectura: <c>-recon-medir</c>.</summary>
        public const string MeasureArg = "-recon-medir";
        /// <summary>
        /// Lo mismo en un archivo de <c>Application.persistentDataPath</c> (en Quest se sube con adb): una linea con los
        /// argumentos, p. ej. <c>-recon-segunda on -recon-medir</c>. Ver Docs/QUEST_RECONOCIMIENTO.md.
        /// </summary>
        public const string ArgsFile = "recon-args.txt";

        private static bool argsRead;
        private static SecondOpinionMode? secondOpinionOverride;
        private static bool measure;

        /// <summary>Segunda opinion pedida por argumento de arranque; null si no se paso.</summary>
        public static SecondOpinionMode? SecondOpinionOverride { get { ReadArgs(); return secondOpinionOverride; } }

        /// <summary>True si se pidio medir las lecturas (o es un build de desarrollo fuera del Editor).</summary>
        public static bool Measure { get { ReadArgs(); return measure || (UnityEngine.Debug.isDebugBuild && !UnityEngine.Application.isEditor); } }

        private static void ReadArgs()
        {
            if (argsRead) return;
            argsRead = true;
            var args = new List<string>(Environment.GetCommandLineArgs());
            try
            {
                string file = System.IO.Path.Combine(UnityEngine.Application.persistentDataPath, ArgsFile);
                if (System.IO.File.Exists(file))
                    args.AddRange(System.IO.File.ReadAllText(file).Split((char[])null, StringSplitOptions.RemoveEmptyEntries));
            }
            catch (Exception e) { UnityEngine.Debug.LogWarning($"[Reconocimiento] no se pudo leer {ArgsFile}: {e.Message}"); }
            for (int i = 0; i < args.Count; i++)
            {
                if (args[i] == MeasureArg) measure = true;
                else if (args[i] == SecondOpinionArg && i + 1 < args.Count)
                    secondOpinionOverride = args[i + 1] == "on" ? SecondOpinionMode.Reference : SecondOpinionMode.Off;
            }
            if (secondOpinionOverride.HasValue || measure)
                UnityEngine.Debug.Log($"[Reconocimiento] argumentos: segunda opinion {(secondOpinionOverride?.ToString() ?? "por defecto")}, medir {measure}");
        }

        /// <summary>
        /// Segunda opinion encendida en PC (banco 2026-12-07: 244 → 312 de 399 sellos, sin perder ninguno). En VR queda
        /// apagada hasta medir su costo en Quest (+75 ms por lectura en PC). Particion arbitrada encendida en PC (banco
        /// 2026-12-07: 334 → 344 de 432, sin perder ninguno, 154 → 167 ms por lectura); en VR apagada hasta medirla en Quest.
        /// </summary>
        public static RecognitionOptions Default => new RecognitionOptions
        {
            SecondOpinion = SecondOpinionOverride ?? (PlatformDetector.IsVR ? SecondOpinionMode.Off : SecondOpinionMode.Reference),
            Partition = PlatformDetector.IsVR ? PartitionMode.Off : PartitionMode.Arbitrate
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
        /// <summary>Un trazo del sigilo con el centro mas alla de esto (radios de anillo) dispara la particion arbitrada.</summary>
        public const float ArbitrateStrayRadiusNorm = StrokeGrouper.SigilRadiusMax;

        public static SealReading Read(DrawingSession cleaned, IGlyphClassifier classifier, GlyphDictionary dictionary, float time,
            RecognitionOptions? options = null)
        {
            RecognitionOptions settings = options ?? RecognitionOptions.Default;
            if (options.HasValue || !RecognitionOptions.Measure) return ReadCore(cleaned, classifier, dictionary, time, settings);

            // Medicion para Quest (Docs/QUEST_RECONOCIMIENTO.md): una linea por lectura, fuera del loop de frames.
            double start = UnityEngine.Time.realtimeSinceStartupAsDouble;
            SealReading reading = ReadCore(cleaned, classifier, dictionary, time, settings);
            double ms = (UnityEngine.Time.realtimeSinceStartupAsDouble - start) * 1000.0;
            UnityEngine.Debug.Log($"[Reconocimiento] lectura {ms:F1} ms, segunda opinion {settings.SecondOpinion}, " +
                $"{reading.Predictions?.Length ?? 0} candidatos, valido {reading.Spell.valid}, sigilo {reading.Ast.PrimarySigil?.Id ?? "-"}");
            return reading;
        }

        private static SealReading ReadCore(DrawingSession cleaned, IGlyphClassifier classifier, GlyphDictionary dictionary, float time,
            RecognitionOptions settings)
        {
            ParsedSeal affinity = SealParser.Parse(cleaned, GroupingMode.Affinity);
            bool partition = settings.Partition != PartitionMode.Off && affinity.Ring.Found && affinity.Ring.Complete;
            if (partition && settings.Partition == PartitionMode.Replace)
                return ReadPartition(cleaned, affinity.Ring, classifier, dictionary, time, settings);

            SealReading best = ReadSimple(cleaned, affinity, classifier, dictionary, time, settings);
            if (partition && settings.Partition == PartitionMode.Arbitrate)
            {
                if (!SealParser.HasStrayInk(affinity, ArbitrateStrayRadiusNorm)) return best;
                ParsedSeal split = SealParser.RepartitionSigil(affinity,
                    strokes => DecompositionScorer.Wholeness(strokes, affinity.Ring, dictionary));
                return split == null ? best : Arbitrate(best, ReadPlain(split, classifier, dictionary, time, settings));
            }
            if (best.Spell.valid || !partition) return best;

            SealReading searched = ReadPartition(cleaned, affinity.Ring, classifier, dictionary, time, settings);
            return searched.IsBetterThan(best) ? searched : best;
        }

        private static SealReading Arbitrate(SealReading simple, SealReading partitioned)
        {
            if (!partitioned.Spell.valid) return simple;
            if (!simple.Spell.valid) return partitioned;
            return partitioned.Ast.PrimarySigil?.Id == simple.Ast.PrimarySigil?.Id ? partitioned : simple;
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

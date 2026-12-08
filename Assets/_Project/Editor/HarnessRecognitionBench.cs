using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Unity.InferenceEngine;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Casting;
using SpellSimulator.Core;
using SpellSimulator.Glyphs;
using SpellSimulator.Input.Tools;
using SpellSimulator.Lab;
using SpellSimulator.Learning;
using SpellSimulator.Recognition;
using SpellSimulator.World.Map;
using Debug = UnityEngine.Debug;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Banco de reconocimiento: sellos sinteticos deterministas (los de los carteles con las variantes de HarnessTutorials,
    /// temblor, giro, todos los signos, agrupado dificil) y los fixtures reales, leidos con el modelo en CPU como los lee
    /// SpellCaster. Mide aciertos por familia, ms y bytes por lectura. Sin Play. Informe en Logs/harness-recognition.txt.
    /// </summary>
    public static class HarnessRecognitionBench
    {
        public const string ResultPath = "Logs/harness-recognition.txt";
        private const string ModelPath = "Assets/_Project/Data/glyph-recognizer.onnx";
        private const string DictionaryPath = "Assets/_Project/Data/GlyphDictionary.asset";
        private const string FixturesFolder = "Assets/_Project/Tests/Fixtures";
        private const int AllocationSample = 12;

        /// <summary>La primera es la linea base contra la que se comparan las demas.</summary>
        private static readonly (string Name, RecognitionOptions Options)[] Configs =
        {
            ("base", new RecognitionOptions { SecondOpinion = SecondOpinionMode.Off }),
            ("rescate", new RecognitionOptions { SecondOpinion = SecondOpinionMode.Rescue }),
            ("referencia", new RecognitionOptions { SecondOpinion = SecondOpinionMode.Reference }),
            ("particion-respaldo", new RecognitionOptions { Partition = PartitionMode.Fallback }),
            ("particion-total", new RecognitionOptions { Partition = PartitionMode.Replace }),
            ("rescate+respaldo", new RecognitionOptions { SecondOpinion = SecondOpinionMode.Rescue, Partition = PartitionMode.Fallback }),
            ("particion-arbitrada", new RecognitionOptions { Partition = PartitionMode.Arbitrate }),
            ("referencia+arbitrada", new RecognitionOptions { SecondOpinion = SecondOpinionMode.Reference, Partition = PartitionMode.Arbitrate }),
        };

        /// <summary>
        /// Suavizado del mouse (MouseStrokeSmoother): cada trazo se recorre a <see cref="HandSpeed"/> con una muestra por frame
        /// de 60 Hz, como lo mueve una mano (antes cada vertice de la plantilla era un frame y los signos de pocos vertices se
        /// redondeaban de mas). Sin segunda opinion para que la corrida entre en ~2 min.
        /// </summary>
        private static readonly (string Name, RecognitionOptions Options, MouseSmoothing? Smooth)[] SmoothingConfigs =
        {
            ("base", new RecognitionOptions { SecondOpinion = SecondOpinionMode.Off }, null),
            ("base+suave", new RecognitionOptions { SecondOpinion = SecondOpinionMode.Off }, MouseSmoothing.Soft),
            ("base+medio", new RecognitionOptions { SecondOpinion = SecondOpinionMode.Off }, MouseSmoothing.Medium),
        };

        /// <summary>Velocidad del cursor al dibujar (UV del lienzo por segundo): un anillo en ~3 s, un signo en ~0,15 s.</summary>
        private const float HandSpeed = 0.8f;

        /// <summary>Particion arbitrada contra lo que corre hoy en PC (~2,5 min).</summary>
        private static readonly (string Name, RecognitionOptions Options, MouseSmoothing? Smooth)[] ArbitrateConfigs =
        {
            ("referencia", new RecognitionOptions { SecondOpinion = SecondOpinionMode.Reference }, null),
            ("referencia+arbitrada", new RecognitionOptions { SecondOpinion = SecondOpinionMode.Reference, Partition = PartitionMode.Arbitrate }, null),
        };

        public const string ArbitrateResultPath = "Logs/harness-recognition-arbitrada.txt";

        private const float SmoothingFrame = 1f / 60f;
        public const string SmoothingResultPath = "Logs/harness-recognition-suavizado.txt";

        private sealed class Case
        {
            public string Family, Name, Sigil;
            public string[] Signs;
            public DrawingSession Session;
        }

        private struct Outcome
        {
            public bool SigilOk, Ok;
            public string Got;
            public double Milliseconds;
        }

        /// <summary>Cronometra la inferencia aparte del resto de la lectura.</summary>
        private sealed class TimedClassifier : IGlyphClassifier
        {
            private readonly IGlyphClassifier inner;
            public readonly Stopwatch Watch = new Stopwatch();
            public int Candidates;
            public TimedClassifier(IGlyphClassifier inner) { this.inner = inner; }

            public GlyphPrediction[] Classify(IReadOnlyList<DrawingSession> candidates)
            {
                Candidates += candidates.Count;
                Watch.Start();
                var result = inner.Classify(candidates);
                Watch.Stop();
                return result;
            }
        }

        [MenuItem("SpellSimulator/Harness/Run Recognition Bench")]
        public static void Run() =>
            RunWith(ResultPath, Configs.Select(c => (c.Name, c.Options, (MouseSmoothing?)null)).ToArray());

        /// <summary>Solo el suavizado del mouse contra la base (~2 min). Informe en Logs/harness-recognition-suavizado.txt.</summary>
        [MenuItem("SpellSimulator/Harness/Run Recognition Bench (suavizado mouse)")]
        public static void RunSmoothing() => RunWith(SmoothingResultPath, SmoothingConfigs);

        /// <summary>Solo la particion arbitrada contra la referencia. Informe en Logs/harness-recognition-arbitrada.txt.</summary>
        [MenuItem("SpellSimulator/Harness/Run Recognition Bench (arbitrada)")]
        public static void RunArbitrate() => RunWith(ArbitrateResultPath, ArbitrateConfigs);

        /// <summary>
        /// Corre en el acto y bloquea el Editor hasta terminar (~2-3 min). Antes iba por delayCall, que con el Editor en segundo
        /// plano (llamado por MCP) no se disparaba, y una recarga de scripts lo cortaba: por eso se bloquea la recarga.
        /// </summary>
        private static void RunWith(string path, (string Name, RecognitionOptions Options, MouseSmoothing? Smooth)[] configs)
        {
            File.WriteAllText(path, "RUNNING\n");
            EditorApplication.LockReloadAssemblies();
            try { File.WriteAllText(path, Measure(configs)); }
            catch (Exception e) { File.WriteAllText(path, "FAIL\n" + e); Debug.LogException(e); }
            finally { EditorApplication.UnlockReloadAssemblies(); }
        }

        /// <summary>El trazo como lo recorre el cursor: un punto por frame a <see cref="HandSpeed"/>.</summary>
        private static List<Vector2> AtHandSpeed(IReadOnlyList<Vector2> points)
        {
            var result = new List<Vector2>();
            if (points.Count == 0) return result;
            result.Add(points[0]);
            float step = HandSpeed * SmoothingFrame;
            for (int i = 1; i < points.Count; i++)
            {
                Vector2 a = points[i - 1], b = points[i];
                int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / step));
                for (int k = 1; k <= n; k++) result.Add(Vector2.Lerp(a, b, (float)k / n));
            }
            return result;
        }

        private static List<Case> Smoothed(List<Case> cases, MouseSmoothing? smooth)
        {
            if (!smooth.HasValue) return cases;
            return cases.Select(c => new Case
            {
                Family = c.Family, Name = c.Name, Sigil = c.Sigil, Signs = c.Signs,
                Session = SmoothSession(c.Session, smooth.Value)
            }).ToList();
        }

        private static DrawingSession SmoothSession(DrawingSession session, MouseSmoothing smooth)
        {
            var copy = new DrawingSession();
            foreach (var stroke in session.Strokes)
                copy.Strokes.Add(new Stroke(MouseStrokeSmoother.Apply(AtHandSpeed(stroke.Points), SmoothingFrame, smooth))
                    { Width = stroke.Width, Ink = stroke.Ink, OwnerId = stroke.OwnerId, StrokeId = stroke.StrokeId });
            return copy;
        }

        private static string Measure((string Name, RecognitionOptions Options, MouseSmoothing? Smooth)[] Configs)
        {
            var dictionary = AssetDatabase.LoadAssetAtPath<GlyphDictionaryAsset>(DictionaryPath).Dictionary;
            var model = AssetDatabase.LoadAssetAtPath<ModelAsset>(ModelPath);
            using var classifier = new GlyphClassifier(model, BackendType.CPU, useRotationTta: true);
            classifier.CalibratePose(dictionary.TemplateSessions());

            var cases = BuildCases(dictionary);
            var report = new StringBuilder();
            report.AppendLine($"DONE {cases.Count} casos ({DateTime.Now:yyyy-MM-dd HH:mm})");

            var timed = new TimedClassifier(classifier);
            Read(cases[0], timed, dictionary, Configs[0].Options);   // calienta el modelo

            var results = new List<Outcome[]>();
            var costs = new StringBuilder();
            foreach (var (name, options, smooth) in Configs)
            {
                var runCases = Smoothed(cases, smooth);
                timed.Watch.Reset();
                timed.Candidates = 0;
                var outcomes = new Outcome[cases.Count];
                var total = Stopwatch.StartNew();
                for (int i = 0; i < runCases.Count; i++) outcomes[i] = Read(runCases[i], timed, dictionary, options);
                total.Stop();
                results.Add(outcomes);
                costs.AppendLine($"{name} | {total.Elapsed.TotalMilliseconds / cases.Count:F1} | " +
                                 $"{(total.Elapsed - timed.Watch.Elapsed).TotalMilliseconds / cases.Count:F2} | " +
                                 $"{outcomes.Max(o => o.Milliseconds):F0} | {(float)timed.Candidates / cases.Count:F2} | " +
                                 $"{Allocations(runCases, classifier, dictionary, options) / 1024}");
            }

            report.AppendLine();
            report.AppendLine("Sello completo (solo sigilo) por familia");
            report.AppendLine("familia | casos | " + string.Join(" | ", Configs.Select(c => c.Name)));
            foreach (var family in cases.Select(c => c.Family).Distinct())
                AppendRow(report, family, cases, results, c => c.Family == family);
            AppendRow(report, "TOTAL", cases, results, _ => true);
            report.AppendLine();
            report.AppendLine("config | ms/lectura | ms sin inferencia | peor ms | candidatos al modelo | KB/lectura");
            report.Append(costs);

            for (int k = 1; k < Configs.Length; k++)
            {
                report.AppendLine();
                report.AppendLine($"--- {Configs[k].Name} contra {Configs[0].Name}");
                for (int i = 0; i < cases.Count; i++)
                {
                    if (results[0][i].Ok == results[k][i].Ok) continue;
                    report.AppendLine($"{(results[k][i].Ok ? "GANA " : "PIERDE")} [{cases[i].Family}] {cases[i].Name} | {results[0][i].Got} -> {results[k][i].Got}");
                }
            }

            report.AppendLine();
            report.AppendLine($"--- casos ({Configs[0].Name})");
            for (int i = 0; i < cases.Count; i++)
                report.AppendLine($"{(results[0][i].Ok ? "ok " : "MAL")} [{cases[i].Family}] {cases[i].Name} | {results[0][i].Got}");
            return report.ToString();
        }

        private static void AppendRow(StringBuilder report, string name, List<Case> cases, List<Outcome[]> results, Func<Case, bool> filter)
        {
            report.Append(name).Append(" | ").Append(cases.Count(filter));
            foreach (var outcomes in results)
            {
                int ok = 0, sigil = 0;
                for (int i = 0; i < cases.Count; i++)
                {
                    if (!filter(cases[i])) continue;
                    if (outcomes[i].Ok) ok++;
                    if (outcomes[i].SigilOk) sigil++;
                }
                report.Append(" | ").Append(ok).Append(" (").Append(sigil).Append(')');
            }
            report.AppendLine();
        }

        private static long Allocations(List<Case> cases, IGlyphClassifier classifier, GlyphDictionary dictionary, RecognitionOptions options)
        {
            var samples = new List<long>();
            int step = Mathf.Max(1, cases.Count / AllocationSample);
            for (int i = 0; i < cases.Count && samples.Count < AllocationSample; i += step)
            {
                var cleaned = Clean(cases[i].Session);
                GC.Collect();
                long before = GC.GetTotalMemory(false);
                SealReader.Read(cleaned, classifier, dictionary, 0f, options);
                long delta = GC.GetTotalMemory(false) - before;
                if (delta > 0) samples.Add(delta);
            }
            samples.Sort();
            return samples.Count > 0 ? samples[samples.Count / 2] : 0;
        }

        private static DrawingSession Clean(DrawingSession session) =>
            StrokeCleaner.CleanSession(session, StrokeCleaner.DefaultTolerance, StrokeCleaner.DefaultSplineResolution);

        private static Outcome Read(Case c, IGlyphClassifier classifier, GlyphDictionary dictionary, RecognitionOptions options)
        {
            var cleaned = Clean(c.Session);
            var watch = Stopwatch.StartNew();
            SealReading reading = SealReader.Read(cleaned, classifier, dictionary, 0f, options);
            watch.Stop();
            string sigil = reading.Ast.PrimarySigil?.Id;
            var signs = reading.Ast.Signs.Select(s => s.Id).OrderBy(s => s, StringComparer.Ordinal).ToArray();
            var expected = c.Signs.OrderBy(s => s, StringComparer.Ordinal).ToArray();
            var unknown = reading.Ast.Unknowns.Select(u => $"{u.Entry.Id}?{u.Confidence:F2}");
            return new Outcome
            {
                Milliseconds = watch.Elapsed.TotalMilliseconds,
                SigilOk = sigil == c.Sigil,
                Ok = reading.Spell.valid && sigil == c.Sigil && signs.SequenceEqual(expected),
                Got = $"{(reading.Spell.valid ? "" : "INVALIDO ")}{sigil ?? "-"} [{string.Join(",", signs)}] {string.Join(",", unknown)}"
            };
        }

        // ---------------------------------------------------------------- casos

        private static List<Case> BuildCases(GlyphDictionary dictionary)
        {
            Func<string, List<List<Vector2>>> templateOf = id => dictionary.Get(id).TemplateStrokes;
            var sigils = dictionary.Entries.Where(e => e.Kind == GlyphKind.Sigil && e.TemplateStrokes.Count > 0)
                .Select(e => e.Id).OrderBy(s => s, StringComparer.Ordinal).ToList();
            var signs = dictionary.Entries.Where(e => e.Kind == GlyphKind.Sign && e.TemplateStrokes.Count > 0)
                .Select(e => e.Id).OrderBy(s => s, StringComparer.Ordinal).ToList();
            var cases = new List<Case>();

            Case Synth(string family, string name, string sigil, string sign, int count, Func<LabSealSpec, LabSealSpec> edit = null)
            {
                LabSealSpec spec = LabSealSpec.Default();
                spec.recipeId = null;
                spec.sigilId = sigil;
                spec.signId = sign;
                spec.signCount = sign != null ? count : 0;
                spec.baseAngleDeg = 0f;
                spec.ringGapDeg = 0f;
                if (edit != null) spec = edit(spec);
                var c = new Case
                {
                    Family = family, Name = name, Sigil = sigil,
                    Signs = Enumerable.Repeat(sign, spec.signCount).ToArray(),
                    Session = Session(LabSealSynth.Build(spec, templateOf))
                };
                cases.Add(c);
                return c;
            }

            // Carteles: mismos sellos y variantes de reconocimiento que HarnessTutorials (la pose del papel no cambia los trazos).
            var seen = new HashSet<string>();
            foreach (var challenge in TutorialChallenges.All)
            {
                if (!seen.Add($"{challenge.Sigil}|{challenge.SignId}|{challenge.SignCount}|{challenge.SignAngle}")) continue;
                foreach (var v in TutorialChallenges.Variants())
                {
                    if (v.Informative || v.YawDeg != 0f && v.Tremor == 0f || v.PitchDeg != 0f && v.Tremor == 0f || v.Offset != Vector3.zero && v.Tremor == 0f) continue;
                    int seeds = v.Tremor > 0f ? 3 : 1;
                    for (int s = 0; s < seeds; s++)
                        Synth("carteles", $"{challenge.Id} {v.Label} s{v.Seed + 10 * s}", challenge.Sigil, challenge.SignId, challenge.SignCount, spec =>
                        {
                            spec.baseAngleDeg = challenge.SignAngle;
                            spec.tremor = v.Tremor;
                            spec.sigilScale = v.SigilScale;
                            spec.signLength = v.SignLength;
                            spec.seed = v.Seed + 10 * s;
                            return spec;
                        });
                }
            }

            foreach (var sigil in sigils)
                foreach (float tremor in new[] { 0f, 0.01f, 0.02f, 0.03f })
                    for (int s = 1; s <= (tremor > 0f ? 3 : 1); s++)
                        Synth("temblor", $"{sigil} t{tremor} s{s}", sigil, null, 0, spec => { spec.tremor = tremor; spec.seed = s; return spec; });

            foreach (var sigil in sigils)
                foreach (float degrees in new[] { 15f, 45f, 90f, 180f })
                {
                    var c = Synth("giro", $"{sigil} {degrees}", sigil, null, 0);
                    Rotate(c.Session, degrees);
                }

            foreach (var sign in signs)
                foreach (float tremor in new[] { 0f, 0.015f })
                    Synth("signos", $"fire+2 {sign} t{tremor}", "fire", sign, 2, spec => { spec.tremor = tremor; return spec; });

            // Agrupado (KI-020): signos pegados al sigilo, sigilo grande, muchos signos, signos vecinos.
            foreach (var sigil in new[] { "fire", "water", "earth", "light", "wind-directs-air" })
                foreach (var sign in new[] { "column", "dispersion", "levitation" })
                {
                    Synth("agrupado", $"{sigil}+2 {sign} grande y cerca", sigil, sign, 2, spec => { spec.sigilScale = 1.3f; spec.signDistance = 0.6f; return spec; });
                    Synth("agrupado", $"{sigil}+4 {sign} cerca", sigil, sign, 4, spec => { spec.signDistance = 0.62f; return spec; });
                    Synth("agrupado", $"{sigil}+2 {sign} largos y cerca", sigil, sign, 2, spec => { spec.signLength = 1.5f; spec.signDistance = 0.6f; return spec; });
                    cases.Add(Composed($"{sigil}+2 {sign} vecinos", templateOf, sigil, sign, 1f, (250f, 0.71f), (290f, 0.71f)));
                    cases.Add(Composed($"{sigil}+1 {sign} pegado", templateOf, sigil, sign, 1f, (270f, 0.46f)));
                }

            foreach (var sigil in new[] { "fire", "water", "earth", "light", "wind-directs-air" })
            {
                var session = TestSigil(templateOf(sigil), 0.36f);
                session.AddStroke(Circle(new Vector2(0.5f, 0.5f), 0.28f));
                cases.Add(new Case { Family = "sigilo grande", Name = sigil, Sigil = sigil, Signs = new string[0], Session = session });
            }

            // Fixtures reales (etiquetados a mano: lo que Tamara quiso dibujar).
            AddFixture(cases, "fire_columnas_bien", "fire", "column", "column");
            AddFixture(cases, "fire_columnas_mal", "fire", "column", "column");
            AddFixture(cases, "earth_solo", "earth");
            return cases;
        }

        private static void AddFixture(List<Case> cases, string name, string sigil, params string[] signs)
        {
            string path = $"{FixturesFolder}/{name}.json";
            if (!File.Exists(path)) return;
            var record = SealRecord.FromJson(File.ReadAllText(path));
            cases.Add(new Case { Family = "fixtures", Name = name, Sigil = sigil, Signs = signs, Session = record.IsotropicSession() });
        }

        /// <summary>Sigilo + signos en angulos y distancias arbitrarias (unidades de anillo), como LabSealSynth.</summary>
        private static Case Composed(string name, Func<string, List<List<Vector2>>> templateOf, string sigil, string sign, float sigilScale,
            params (float angle, float distance)[] placements)
        {
            var unit = new List<List<Vector2>>();
            Add(unit, templateOf(sigil), Vector2.zero, StampPattern.SigilOfRadius * sigilScale, 0f);
            foreach (var (angle, distance) in placements)
                Add(unit, templateOf(sign), GeometryUtils.VectorFromAngleDeg(angle) * distance, StampPattern.SignOfRadius, angle - 270f);
            unit.Add(SpellStrokeBuilder.Ring(0f));
            foreach (var stroke in unit)
                for (int i = 0; i < stroke.Count; i++) stroke[i] = new Vector2(0.5f, 0.5f) + stroke[i] * (LabSealSpec.DefaultRingFill * 0.5f);
            return new Case
            {
                Family = "agrupado", Name = name, Sigil = sigil,
                Signs = Enumerable.Repeat(sign, placements.Length).ToArray(), Session = Session(unit)
            };
        }

        private static void Add(List<List<Vector2>> into, List<List<Vector2>> template, Vector2 center, float extent, float rotationDeg)
        {
            foreach (var source in template)
            {
                var stroke = new List<Vector2>(source.Count);
                foreach (var p in source)
                    stroke.Add(center + GeometryUtils.RotatePointAroundPivot((p - new Vector2(0.5f, 0.5f)) * extent, Vector2.zero, rotationDeg));
                into.Add(stroke);
            }
        }

        private static DrawingSession TestSigil(List<List<Vector2>> template, float size)
        {
            var strokes = new List<List<Vector2>>();
            Add(strokes, template, new Vector2(0.5f, 0.5f), size, 0f);
            return Session(strokes);
        }

        private static Stroke Circle(Vector2 center, float radius)
        {
            var stroke = new Stroke();
            for (int i = 0; i <= 64; i++) stroke.AddPoint(center + GeometryUtils.VectorFromAngleDeg(i * 360f / 64f) * radius);
            return stroke;
        }

        private static DrawingSession Session(List<List<Vector2>> strokes)
        {
            var session = new DrawingSession();
            foreach (var points in strokes) session.AddStroke(new Stroke(new List<Vector2>(points)));
            return session;
        }

        private static void Rotate(DrawingSession session, float degrees)
        {
            var center = new Vector2(0.5f, 0.5f);
            foreach (var stroke in session.Strokes)
                for (int i = 0; i < stroke.Points.Count; i++)
                    stroke.Points[i] = GeometryUtils.RotatePointAroundPivot(stroke.Points[i], center, degrees);
        }
    }
}

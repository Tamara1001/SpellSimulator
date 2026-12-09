using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEditor;
using Unity.InferenceEngine;
using SpellSimulator.Casting;
using SpellSimulator.Core;
using SpellSimulator.Recognition;

namespace SpellSimulator.Tests
{
    /// <summary>
    /// Lectura del sello en segundo plano (opt-faseB-cpu, fase C): la lectura en un hilo de fondo, con la red agendada desde el
    /// hilo "principal" (el del test) por <see cref="AsyncGlyphRelay"/>, tiene que dar exactamente lo mismo que la lectura de
    /// siempre en el hilo principal. Con los sellos reales de Tests/Fixtures y el modelo en CPU.
    /// </summary>
    public class BackgroundSealReadTests
    {
        private const int TimeoutMs = 120000;
        private GlyphClassifier classifier;

        // Opciones de PC fijas: la lectura de fondo recibe las opciones ya resueltas (no las lee del hilo de fondo).
        private static readonly RecognitionOptions Options = new RecognitionOptions
        {
            SecondOpinion = SecondOpinionMode.Reference,
            Partition = PartitionMode.Arbitrate
        };

        [OneTimeSetUp]
        public void LoadModel()
        {
            var model = AssetDatabase.LoadAssetAtPath<ModelAsset>(TestAssets.ModelPath);
            classifier = new GlyphClassifier(model, BackendType.CPU, useRotationTta: true);
            classifier.CalibratePose(TestAssets.Dictionary.TemplateSessions());
        }

        [OneTimeTearDown]
        public void DisposeModel() => classifier.Dispose();

        public static IEnumerable<string> Fixtures() => SealFixtureTests.Fixtures();

        [TestCaseSource(nameof(Fixtures))]
        public void Fondo_DaLoMismoQueElHiloPrincipal(string file)
        {
            if (file == "(sin fixtures)") Assert.Ignore("Todavia no hay sellos grabados.");
            var record = SealRecord.FromJson(File.ReadAllText(Path.Combine(SealFixtureTests.FixturesFolder, file)));
            var dictionary = TestAssets.Dictionary;

            SealReadResult sync = SealReadJob.Run(record.IsotropicSession(), StrokeCleaner.DefaultTolerance,
                StrokeCleaner.DefaultSplineResolution, classifier, dictionary, 0f, Options);

            using (var cancel = new CancellationTokenSource())
            {
                var relay = new AsyncGlyphRelay(classifier.UsesRotationTta, cancel.Token);
                DrawingSession copy = record.IsotropicSession();
                Task<SealReadResult> task = Task.Run(() => SealReadJob.Run(copy, StrokeCleaner.DefaultTolerance,
                    StrokeCleaner.DefaultSplineResolution, relay, dictionary, 0f, Options));
                Pump(relay, task);
                SealReadResult background = task.Result;

                Assert.Greater(relay.Requests, 0, "la lectura de fondo uso la red");
                Assert.AreEqual(sync.Nested != null, background.Nested != null, file + ": compuesto");
                Assert.AreEqual(sync.Boost, background.Boost, 1e-6f, file + ": amplificacion");
                Assert.AreEqual(sync.Pivot, background.Pivot, file + ": pivote");
                AssertSameReading(sync.Reading, background.Reading, file);
            }
        }

        [Test]
        public void ClasificarSincronicoEnMedio_NoLeRobaElResultadoALaPendiente()
        {
            var a = Session(new UnityEngine.Vector2(0.2f, 0.2f), new UnityEngine.Vector2(0.8f, 0.8f));
            var b = Session(new UnityEngine.Vector2(0.5f, 0.1f), new UnityEngine.Vector2(0.5f, 0.9f));
            GlyphPrediction[] expectedA = classifier.Classify(new[] { a });

            var buffer = new float[GlyphClassifier.BatchFloats(1, classifier.UsesRotationTta)];
            GlyphClassifier.RasterizeBatch(new[] { a }, classifier.UsesRotationTta, buffer);
            int ticket = classifier.BeginInfer(buffer, 1);
            Assert.AreNotEqual(0, ticket);
            Assert.IsTrue(classifier.IsInferring);

            // Alguien clasifica de forma sincronica mientras la otra esta en vuelo: la pendiente se termina y queda guardada.
            GlyphPrediction[] gotB = classifier.Classify(new[] { b });
            Assert.IsFalse(classifier.IsInferring);
            Assert.IsTrue(classifier.TryEndInfer(ticket, out GlyphPrediction[] gotA));
            Assert.IsNotNull(gotA);
            Assert.AreEqual(expectedA[0].BestIndex, gotA[0].BestIndex);
            Assert.AreEqual(expectedA[0].Confidence, gotA[0].Confidence, 1e-5f);
            Assert.AreEqual(expectedA[0].RotationDeg, gotA[0].RotationDeg, 1e-3f);
            Assert.IsNotNull(gotB);
        }

        [Test]
        public void Cancelar_DespiertaAlHiloDeFondo()
        {
            var cancel = new CancellationTokenSource();
            var relay = new AsyncGlyphRelay(classifier.UsesRotationTta, cancel.Token);
            var a = Session(new UnityEngine.Vector2(0.2f, 0.2f), new UnityEngine.Vector2(0.8f, 0.8f));
            Task task = Task.Run(() => relay.Classify(new[] { a }));
            var watch = Stopwatch.StartNew();
            while (!relay.IsWaiting && watch.ElapsedMilliseconds < TimeoutMs) Thread.Sleep(1);
            cancel.Cancel();
            Assert.IsTrue(SpinUntil(() => task.IsCompleted, 5000), "el hilo de fondo dejo de esperar");
            Assert.IsTrue(task.IsCanceled || task.IsFaulted);
            // Nadie agendo la red: el clasificador queda libre.
            relay.Pump(classifier);
            Assert.IsFalse(classifier.IsInferring);
        }

        [Test]
        public void Politica_SoloConCargaYUnaALaVez()
        {
            Assert.IsTrue(SealReadPolicy.ShouldReadInBackground(true, true, false, true, true, 0, 8, false));
            Assert.IsFalse(SealReadPolicy.ShouldReadInBackground(false, true, false, true, true, 0, 8, false), "apagado");
            Assert.IsFalse(SealReadPolicy.ShouldReadInBackground(true, false, false, true, true, 0, 8, false), "sin hilos (WebGL)");
            Assert.IsFalse(SealReadPolicy.ShouldReadInBackground(true, true, true, true, true, 0, 8, false), "forzado por argumento");
            Assert.IsFalse(SealReadPolicy.ShouldReadInBackground(true, true, false, false, true, 0, 8, false), "fuera de Play");
            Assert.IsFalse(SealReadPolicy.ShouldReadInBackground(true, true, false, true, false, 0, 8, false), "sin retardo: sale en el cuadro");
            Assert.IsFalse(SealReadPolicy.ShouldReadInBackground(true, true, false, true, true, 8, 8, false), "sin lugar para otra carga");
            Assert.IsFalse(SealReadPolicy.ShouldReadInBackground(true, true, false, true, true, 0, 8, true), "ya hay una lectura de fondo");
        }

        // ---------------------------------------------------------------- ayudas

        private void Pump(AsyncGlyphRelay relay, Task task)
        {
            var watch = Stopwatch.StartNew();
            while (!task.IsCompleted)
            {
                relay.Pump(classifier);
                if (watch.ElapsedMilliseconds > TimeoutMs) Assert.Fail("la lectura de fondo no termino");
                Thread.Yield();
            }
            if (task.IsFaulted) throw task.Exception.GetBaseException();
        }

        private static bool SpinUntil(System.Func<bool> condition, int ms)
        {
            var watch = Stopwatch.StartNew();
            while (!condition()) { if (watch.ElapsedMilliseconds > ms) return false; Thread.Sleep(1); }
            return true;
        }

        private static DrawingSession Session(UnityEngine.Vector2 from, UnityEngine.Vector2 to)
        {
            var session = new DrawingSession();
            var points = new List<UnityEngine.Vector2>();
            for (int i = 0; i <= 16; i++) points.Add(UnityEngine.Vector2.Lerp(from, to, i / 16f));
            session.AddStroke(new Stroke(points));
            return session;
        }

        private static void AssertSameReading(SealReading expected, SealReading actual, string what)
        {
            Assert.AreEqual(expected.Spell.valid, actual.Spell.valid, what + ": valido");
            Assert.AreEqual(expected.Spell.active, actual.Spell.active, what + ": activo");
            Assert.AreEqual(expected.Spell.status, actual.Spell.status, what + ": estado");
            Assert.AreEqual(expected.Spell.element, actual.Spell.element, what + ": elemento");
            Assert.AreEqual(expected.Ast.PrimarySigil?.Id, actual.Ast.PrimarySigil?.Id, what + ": sigilo");
            Assert.AreEqual(expected.Spell.plan?.Primitives.ToString(), actual.Spell.plan?.Primitives.ToString(), what + ": plan");
            int n = expected.Predictions?.Length ?? 0;
            Assert.AreEqual(n, actual.Predictions?.Length ?? 0, what + ": candidatos");
            for (int i = 0; i < n; i++)
            {
                Assert.AreEqual(expected.Predictions[i].BestIndex, actual.Predictions[i].BestIndex, $"{what}: candidato {i}");
                Assert.AreEqual(expected.Predictions[i].Confidence, actual.Predictions[i].Confidence, 1e-5f, $"{what}: confianza {i}");
            }
        }
    }
}

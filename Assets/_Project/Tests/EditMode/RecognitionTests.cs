using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Unity.InferenceEngine;
using SpellSimulator.Core;
using SpellSimulator.Glyphs;
using SpellSimulator.Recognition;

namespace SpellSimulator.Tests
{
    public static class TestAssets
    {
        public const string DictionaryPath = "Assets/_Project/Data/GlyphDictionary.asset";
        public const string ModelPath = "Assets/_Project/Data/glyph-recognizer.onnx";

        public static GlyphDictionary Dictionary
        {
            get
            {
                var asset = AssetDatabase.LoadAssetAtPath<GlyphDictionaryAsset>(DictionaryPath);
                Assert.IsNotNull(asset, "Falta GlyphDictionary.asset: correr SpellSimulator/Dictionary/Sync From Reference.");
                return asset.Dictionary;
            }
        }
    }

    public class ClassificationMathTests
    {
        [Test]
        public void Softmax_SumsToOne_AndIsShiftInvariant()
        {
            var logits = new[] { 1f, 2f, 3f, 1001f, 1002f, 1003f };
            var a = new float[3];
            var b = new float[3];
            ClassificationMath.Softmax(logits, 0, 3, a);
            ClassificationMath.Softmax(logits, 3, 3, b);

            Assert.That(a[0] + a[1] + a[2], Is.EqualTo(1f).Within(1e-5f));
            for (int i = 0; i < 3; i++) Assert.That(b[i], Is.EqualTo(a[i]).Within(1e-5f));
            Assert.Greater(a[2], a[1]);
        }

        [Test]
        public void Logits_AreNotProbabilities()
        {
            // Regresion KI-001: un logit de 5 no es confianza 5; tras softmax queda en [0,1].
            var logits = new[] { 5f, 4.9f, -3f };
            var p = new float[3];
            ClassificationMath.Softmax(logits, 0, 3, p);
            Assert.Less(p[0], 0.6f);
        }

        [Test]
        public void AggregateTta_AveragesRotationsPerCandidate()
        {
            // 2 candidatos x 2 rotaciones x 2 clases.
            var logits = new[]
            {
                10f, 0f,   0f, 10f,   // candidato 0: una rotacion vota clase 0, otra clase 1
                0f, 10f,   0f, 10f    // candidato 1: siempre clase 1
            };
            var predictions = ClassificationMath.AggregateTta(logits, 2, 2, 2);

            Assert.That(predictions[0].Probabilities[0], Is.EqualTo(0.5f).Within(1e-3f));
            Assert.AreEqual(1, predictions[1].BestIndex);
            Assert.Greater(predictions[1].Confidence, 0.99f);
        }
    }

    public class TensorRasterizerTests
    {
        [Test]
        public void EmptySession_IsAllBackground()
        {
            float[] t = TensorRasterizer.Rasterize(new DrawingSession());
            Assert.AreEqual(TensorRasterizer.PixelCount, t.Length);
            foreach (float v in t) Assert.AreEqual(-1f, v);
        }

        [Test]
        public void Values_StayInRange_WithAntialiasLevels()
        {
            var s = TestStrokes.Session(TestStrokes.Circle(new Vector2(0.5f, 0.5f), 0.2f));
            bool hasFull = false;
            foreach (float v in TensorRasterizer.Rasterize(s))
            {
                Assert.That(v, Is.InRange(-1f, 1f));
                if (v == 1f) hasFull = true;
            }
            Assert.IsTrue(hasFull);
        }

        [Test]
        public void Output_IsScaleAndPositionInvariant()
        {
            var small = TestStrokes.Session(TestStrokes.Circle(new Vector2(0.5f, 0.5f), 0.05f));
            var big = TestStrokes.Session(TestStrokes.Circle(new Vector2(0.3f, 0.6f), 0.4f));
            float[] a = TensorRasterizer.Rasterize(small);
            float[] b = TensorRasterizer.Rasterize(big);

            int different = 0;
            for (int i = 0; i < a.Length; i++) if (Mathf.Abs(a[i] - b[i]) > 0.6f) different++;
            Assert.Less(different, 40);
        }

        [Test]
        public void TopOfDrawing_IsTopRowOfTensor()
        {
            // Linea horizontal arriba de un punto: la tinta de la linea debe caer en filas bajas (arriba).
            var line = TestStrokes.Line(new Vector2(0.2f, 0.9f), new Vector2(0.8f, 0.9f));
            var dot = TestStrokes.Line(new Vector2(0.5f, 0.1f), new Vector2(0.5f, 0.12f));
            float[] t = TensorRasterizer.Rasterize(TestStrokes.Session(line, dot));

            int margin = Mathf.RoundToInt(TensorRasterizer.Size * TensorRasterizer.Margin / 2f);
            Assert.Greater(t[margin * TensorRasterizer.Size + TensorRasterizer.Size / 2], -1f);
            Assert.AreEqual(-1f, t[(TensorRasterizer.Size - margin) * TensorRasterizer.Size + 2]);
        }

        [Test]
        public void Rotation_180_FlipsTensor()
        {
            var s = TestStrokes.Session(TestStrokes.Line(new Vector2(0.2f, 0.9f), new Vector2(0.8f, 0.9f)),
                                        TestStrokes.Line(new Vector2(0.5f, 0.1f), new Vector2(0.5f, 0.5f)));
            float[] up = TensorRasterizer.Rasterize(s, 0f);
            float[] down = TensorRasterizer.Rasterize(s, 180f);
            Assert.AreNotEqual(up, down);
        }
    }

    public class GlyphDictionaryTests
    {
        [Test]
        public void HasAllModelClasses_AndReferenceRoles()
        {
            var d = TestAssets.Dictionary;
            Assert.AreEqual(26, d.ClassCount);
            Assert.AreEqual(GlyphKind.Sigil, d.Get("fire").Kind);
            Assert.AreEqual("fire", d.Get("fire").Element);
            Assert.AreEqual(GlyphKind.Sign, d.Get("column").Kind);
            Assert.AreEqual("column", d.Get("column").Semantic.manifestation);
            Assert.AreEqual("inward", d.Get("column").Semantic.directionMode);
            Assert.AreEqual(GlyphKind.Sign, d.Get("orb").Kind, "orb tiene entrada desde 2026-11-16.");
            Assert.AreEqual(GlyphKind.Unknown, d.Get("zzz_inexistente").Kind);
            Assert.AreEqual("fire", d.Get(d.IndexOf("fire")).Id);
        }

        [Test]
        public void Templates_AreParsedWithYUp()
        {
            var fire = TestAssets.Dictionary.Get("fire");
            Assert.Greater(fire.TemplateStrokes.Count, 0);
            foreach (var stroke in fire.TemplateStrokes)
                foreach (var p in stroke)
                    Assert.That(p.y, Is.InRange(-0.01f, 1.01f));
        }
    }

    /// <summary>
    /// End-to-end: las plantillas del diccionario, rasterizadas como lo hace el juego, deben reconocerse con el
    /// modelo real. Valida rasterizador + modelo + softmax + TTA + mapa de clases de una sola vez.
    /// </summary>
    public class ModelTemplateTests
    {
        [Test]
        public void DictionaryTemplates_AreRecognizedByModel()
        {
            var dictionary = TestAssets.Dictionary;
            var modelAsset = AssetDatabase.LoadAssetAtPath<ModelAsset>(TestAssets.ModelPath);
            Assert.IsNotNull(modelAsset);

            var entries = new List<GlyphEntry>();
            var sessions = new List<DrawingSession>();
            foreach (var entry in dictionary.Entries)
            {
                if (entry.TemplateStrokes.Count == 0) continue;
                entries.Add(entry);
                sessions.Add(TestStrokes.FromTemplate(entry.TemplateStrokes, new Vector2(0.5f, 0.5f), 0.2f));
            }

            float[] rotations = ClassificationMath.TtaRotationsDeg;
            int batch = sessions.Count * rotations.Length;
            var input = new float[batch * TensorRasterizer.PixelCount];
            for (int c = 0; c < sessions.Count; c++)
                for (int r = 0; r < rotations.Length; r++)
                    TensorRasterizer.Rasterize(sessions[c], rotations[r], input, (c * rotations.Length + r) * TensorRasterizer.PixelCount);

            GlyphPrediction[] predictions;
            using (var worker = new Worker(ModelLoader.Load(modelAsset), BackendType.CPU))
            using (var tensor = new Tensor<float>(new TensorShape(batch, 1, TensorRasterizer.Size, TensorRasterizer.Size), input))
            {
                worker.Schedule(tensor);
                float[] logits = (worker.PeekOutput("class_logits") as Tensor<float>).DownloadToArray();
                predictions = ClassificationMath.AggregateTta(logits, sessions.Count, rotations.Length, logits.Length / batch);
            }

            int hits = 0;
            var misses = new StringBuilder();
            for (int i = 0; i < entries.Count; i++)
            {
                string predicted = dictionary.Get(predictions[i].BestIndex).Id;
                if (predicted == entries[i].Id) hits++;
                else misses.Append($" {entries[i].Id}->{predicted}({predictions[i].Confidence:F2})");
            }

            Debug.Log($"[Test] Plantillas reconocidas: {hits}/{entries.Count}.{misses}");
            Assert.GreaterOrEqual(hits, Mathf.CeilToInt(entries.Count * 0.85f), $"Fallos:{misses}");
        }
    }
    /// <summary>
    /// A3 (auditoria de CPU 2026-12-08): el clasificador reutiliza su entrada (buffer, copia nativa y tensor) entre llamadas de
    /// distinto tamano. Lo que reconoce tiene que ser lo mismo que una inferencia hecha desde cero con su propio tensor.
    /// </summary>
    public class ClassifierReuseTests
    {
        private GlyphClassifier classifier;
        private Worker reference;
        private List<DrawingSession> templates;

        [OneTimeSetUp]
        public void LoadModel()
        {
            var model = AssetDatabase.LoadAssetAtPath<ModelAsset>(TestAssets.ModelPath);
            Assert.IsNotNull(model);
            classifier = new GlyphClassifier(model, BackendType.CPU, useRotationTta: true);
            reference = new Worker(ModelLoader.Load(model), BackendType.CPU);
            templates = new List<DrawingSession>();
            foreach (var entry in TestAssets.Dictionary.Entries)
                if (entry.TemplateStrokes.Count > 0)
                    templates.Add(TestStrokes.FromTemplate(entry.TemplateStrokes, new Vector2(0.5f, 0.5f), 0.2f));
            Assert.GreaterOrEqual(templates.Count, 12, "hacen falta al menos 12 plantillas para pasar la reserva inicial");
        }

        [OneTimeTearDown]
        public void DisposeModel()
        {
            classifier.Dispose();
            reference.Dispose();
        }

        /// <summary>La inferencia de siempre: un array del tamano exacto y un tensor nuevo.</summary>
        private GlyphPrediction[] FromScratch(List<DrawingSession> sessions)
        {
            float[] rotations = ClassificationMath.TtaRotationsDeg;
            int batch = sessions.Count * rotations.Length;
            var input = new float[batch * TensorRasterizer.PixelCount];
            for (int c = 0; c < sessions.Count; c++)
                for (int r = 0; r < rotations.Length; r++)
                    TensorRasterizer.Rasterize(sessions[c], rotations[r], input, (c * rotations.Length + r) * TensorRasterizer.PixelCount);
            using (var tensor = new Tensor<float>(new TensorShape(batch, 1, TensorRasterizer.Size, TensorRasterizer.Size), input))
            {
                reference.Schedule(tensor);
                float[] logits = (reference.PeekOutput("class_logits") as Tensor<float>).DownloadToArray();
                return ClassificationMath.AggregateTta(logits, sessions.Count, rotations.Length, logits.Length / batch);
            }
        }

        [Test]
        public void ReusedInput_ReadsLikeAFreshTensor_AcrossBatchSizes()
        {
            // Tamanos que suben, bajan y pasan la reserva inicial (8 candidatos): lo que quedo de un batch grande no se cuela en uno chico.
            int[] sizes = { 3, 1, 5, 12, 2, 12, 1 };
            int offset = 0;
            foreach (int size in sizes)
            {
                var batch = new List<DrawingSession>();
                for (int i = 0; i < size; i++) batch.Add(templates[(offset + i) % templates.Count]);
                offset += 3;

                GlyphPrediction[] reused = classifier.Classify(batch);
                GlyphPrediction[] fresh = FromScratch(batch);
                Assert.AreEqual(fresh.Length, reused.Length);
                for (int c = 0; c < fresh.Length; c++)
                {
                    Assert.AreEqual(fresh[c].BestIndex, reused[c].BestIndex, $"batch de {size}, candidato {c}");
                    for (int k = 0; k < fresh[c].Probabilities.Length; k++)
                        Assert.AreEqual(fresh[c].Probabilities[k], reused[c].Probabilities[k], 1e-5f, $"batch de {size}, candidato {c}, clase {k}");
                }
            }
        }

        [Test]
        public void Capacity_GrowsInCandidateSteps_AndNeverShrinks()
        {
            int rotations = ClassificationMath.TtaRotationsDeg.Length;
            Assert.GreaterOrEqual(classifier.CapacityImages, GlyphClassifier.InitialCandidateCapacity * rotations);
            classifier.Classify(templates.GetRange(0, 11));
            int grown = classifier.CapacityImages;
            Assert.AreEqual(GlyphClassifier.CapacityFor(11 * rotations, rotations), grown);
            classifier.Classify(templates.GetRange(0, 1));
            Assert.AreEqual(grown, classifier.CapacityImages, "un batch chico no achica la reserva");
        }

        [TestCase(1, 8, 32)]
        [TestCase(32, 8, 32)]
        [TestCase(33, 8, 64)]
        [TestCase(88, 8, 96)]
        [TestCase(5, 1, 8)]
        public void CapacityFor_RoundsUpToCandidateSteps(int images, int rotations, int expected) =>
            Assert.AreEqual(expected, GlyphClassifier.CapacityFor(images, rotations));
    }

    /// <summary>A1: la firma del lienzo decide si la lectura de la carga sigue valiendo al lanzar.</summary>
    public class SealReadStampTests
    {
        private static readonly Vector2 Iso = new Vector2(1f, 0.75f);

        private static DrawingSession Drawn()
        {
            var session = new DrawingSession();
            session.AddStroke(new Stroke(new List<Vector2> { new Vector2(0.2f, 0.2f), new Vector2(0.8f, 0.2f), new Vector2(0.5f, 0.8f) }));
            session.AddStroke(new Stroke(new List<Vector2> { new Vector2(0.4f, 0.4f), new Vector2(0.6f, 0.6f) }));
            return session;
        }

        [Test]
        public void SameDrawing_SameStamp()
        {
            var session = Drawn();
            Assert.AreEqual(SpellSimulator.Casting.SealReadStamp.Of(session, Iso), SpellSimulator.Casting.SealReadStamp.Of(session, Iso));
        }

        [Test]
        public void AnyEdit_ChangesTheStamp()
        {
            var session = Drawn();
            var before = SpellSimulator.Casting.SealReadStamp.Of(session, Iso);

            session.Strokes[1].AddPoint(new Vector2(0.7f, 0.7f)); // un trazo que crece sin pasar por la API
            Assert.AreNotEqual(before, SpellSimulator.Casting.SealReadStamp.Of(session, Iso), "punto agregado");

            before = SpellSimulator.Casting.SealReadStamp.Of(session, Iso);
            session.AddStroke(new Stroke(new List<Vector2> { new Vector2(0.1f, 0.9f), new Vector2(0.2f, 0.9f) }));
            Assert.AreNotEqual(before, SpellSimulator.Casting.SealReadStamp.Of(session, Iso), "trazo nuevo");

            before = SpellSimulator.Casting.SealReadStamp.Of(session, Iso);
            session.UndoLastStroke();
            Assert.AreNotEqual(before, SpellSimulator.Casting.SealReadStamp.Of(session, Iso), "deshacer");

            before = SpellSimulator.Casting.SealReadStamp.Of(session, Iso);
            session.MarkChanged(); // borrado hecho a mano sobre Strokes (red, goma)
            Assert.AreNotEqual(before, SpellSimulator.Casting.SealReadStamp.Of(session, Iso), "cambio marcado");

            before = SpellSimulator.Casting.SealReadStamp.Of(session, Iso);
            Assert.AreNotEqual(before, SpellSimulator.Casting.SealReadStamp.Of(session, new Vector2(1f, 0.5f)), "otro tamano de lienzo");

            session.Clear();
            Assert.AreNotEqual(before, SpellSimulator.Casting.SealReadStamp.Of(session, Iso), "limpiar");
        }
    }

    /// <summary>A2: grabar sellos y la imagen de debug solo en el Editor y en las builds de desarrollo.</summary>
    public class DevOutputsTests
    {
        [TestCase(true, false, true)]
        [TestCase(false, true, true)]
        [TestCase(true, true, true)]
        [TestCase(false, false, false)]
        public void OnlyEditorOrDevelopmentBuilds(bool isEditor, bool isDebugBuild, bool expected) =>
            Assert.AreEqual(expected, SpellSimulator.DebugTools.DevOutputs.Allowed(isEditor, isDebugBuild));

        [Test]
        public void EnabledInTheEditor() => Assert.IsTrue(SpellSimulator.DebugTools.DevOutputs.Enabled);
    }
}

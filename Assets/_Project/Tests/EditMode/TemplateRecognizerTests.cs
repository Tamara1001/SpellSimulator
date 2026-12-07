using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.Glyphs;
using SpellSimulator.Parsing;
using SpellSimulator.Recognition;

namespace SpellSimulator.Tests
{
    /// <summary>Comparador $P + chamfer, reconocedor por plantillas y reglas de mezcla con el modelo (sin red).</summary>
    public class TemplateRecognizerTests
    {
        private static readonly Vector2 C = new Vector2(0.5f, 0.5f);
        private const float RingRadius = 0.4f;

        private static List<List<Vector2>> Template(string id) => TestAssets.Dictionary.Get(id).TemplateStrokes;

        private static SymbolCandidate Candidate(string id, Vector2 at, float size, float rotationDeg = 0f)
        {
            var session = TestStrokes.FromTemplate(Template(id), at, size);
            foreach (var stroke in session.Strokes)
                for (int i = 0; i < stroke.Points.Count; i++)
                    stroke.Points[i] = GeometryUtils.RotatePointAroundPivot(stroke.Points[i], at, rotationDeg);
            return SymbolCandidate.Build(session, C, RingRadius);
        }

        private static ShapeMatch Match(List<List<Vector2>> candidate, List<List<Vector2>> example)
        {
            var rotations = ShapeMatcher.FullRotations;
            var shapes = new MatchShape[rotations.Length];
            for (int r = 0; r < rotations.Length; r++) shapes[r] = ShapeMatcher.Prepare(candidate, rotations[r]);
            return ShapeMatcher.Score(shapes, rotations, ShapeMatcher.Prepare(example, 0f));
        }

        [Test]
        public void Match_SameShape_IsAlmostPerfectAtZeroRotation()
        {
            ShapeMatch match = Match(Template("fire"), Template("fire"));

            Assert.Greater(match.PScore, 0.98f);
            Assert.Greater(match.Chamfer.Score, 0.98f);
            Assert.AreEqual(0f, match.RotationDeg);
        }

        [Test]
        public void Match_IsScaleAndPositionInvariant_AndRecoversRotation()
        {
            var moved = new List<List<Vector2>>();
            foreach (var stroke in Template("earth"))
            {
                var points = new List<Vector2>();
                foreach (var p in stroke) points.Add(GeometryUtils.RotatePointAroundPivot(p * 3f + new Vector2(7f, -2f), Vector2.zero, -90f));
                moved.Add(points);
            }

            ShapeMatch match = Match(moved, Template("earth"));

            Assert.Greater(match.Confidence, 0.9f);
            // La tierra tiene simetria de cuarto de vuelta: alcanza con que la rotacion elegida sea un multiplo de 90.
            Assert.AreEqual(0f, match.RotationDeg % 90f, 0.01f);
        }

        [Test]
        public void PointCloud_KeepsEveryStrokeAndTheFixedSize()
        {
            var shape = ShapeMatcher.Prepare(Template("fire"), 0f);

            Assert.AreEqual(ShapeMatcher.PointCloudSize, shape.PointCloud.Length);
        }

        [TestCase("fire")]
        [TestCase("water")]
        [TestCase("earth")]
        [TestCase("light")]
        public void CenteredSigilTemplate_IsRecognized(string id)
        {
            TemplateResult result = TemplateRecognizer.For(TestAssets.Dictionary).Recognize(Candidate(id, C, 0.24f));

            Assert.AreEqual(id, result.Best.Id);
            Assert.IsTrue(result.Recognized, $"{result.Status} {result.Confidence:F2}");
        }

        [TestCase(270f)]
        [TestCase(90f)]
        [TestCase(0f)]
        public void SignAnywhereOnTheRing_FacingTheCenter_IsRecognized(float angle)
        {
            Vector2 at = C + GeometryUtils.VectorFromAngleDeg(angle) * 0.29f;

            TemplateResult result = TemplateRecognizer.For(TestAssets.Dictionary).Recognize(Candidate("column", at, 0.12f, angle - 270f));

            Assert.AreEqual("column", result.Best.Id);
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(result.RotationDeg, angle - 270f)), 20f, "La rotacion es la del glifo dibujado.");
        }

        private static TemplateResult Reading(string id, float confidence, bool recognized, TemplateStatus status = TemplateStatus.Valid) =>
            new TemplateResult
            {
                Best = TestAssets.Dictionary.Get(id), Confidence = confidence, Recognized = recognized,
                Status = recognized ? TemplateStatus.Valid : status, CandidateExplained = 0.8f, TemplateCovered = 0.8f, StructureScore = 0.7f
            };

        [Test]
        public void Rescue_NeverTouchesWhatTheModelAlreadyAccepted()
        {
            var model = TestAssets.Dictionary.Get("water");
            var candidate = Candidate("water", C, 0.24f);

            Assert.AreEqual(OpinionSource.Model,
                SecondOpinion.Resolve(SecondOpinionMode.Rescue, true, model, 0.6f, 0.2f, candidate, Reading("fire", 0.9f, true)));
            Assert.AreEqual(OpinionSource.Template,
                SecondOpinion.Resolve(SecondOpinionMode.Rescue, false, model, 0.3f, 0.01f, candidate, Reading("fire", 0.6f, true)));
            Assert.AreEqual(OpinionSource.None,
                SecondOpinion.Resolve(SecondOpinionMode.Rescue, false, model, 0.3f, 0.01f, candidate, Reading("fire", 0.3f, false)));
        }

        [Test]
        public void Reference_ModelMustBeatTheTemplate()
        {
            var water = TestAssets.Dictionary.Get("water");
            var candidate = Candidate("water", C, 0.24f);

            Assert.IsTrue(SecondOpinion.AcceptModel(water, 0.99f, 0.9f, candidate, Reading("fire", 0.9f, true)), "super seguro");
            Assert.IsFalse(SecondOpinion.AcceptModel(water, 0.8f, 0.5f, candidate, Reading("fire", 0.7f, true)), "no alcanza para pisar");
            Assert.IsTrue(SecondOpinion.AcceptModel(water, 0.9f, 0.5f, candidate, Reading("fire", 0.6f, true)), "pisa la plantilla");
            Assert.IsTrue(SecondOpinion.AcceptModel(water, 0.8f, 0.5f, candidate, Reading("fire", 0.4f, false, TemplateStatus.Ambiguous)));
            Assert.IsFalse(SecondOpinion.AcceptModel(water, 0.8f, 0.5f, candidate, Reading("fire", 0.4f, false, TemplateStatus.Contaminated)));
        }

        [Test]
        public void Margin_IsFirstMinusSecond()
        {
            Assert.AreEqual(0.5f, SecondOpinion.Margin(new[] { 0.1f, 0.7f, 0.2f }, 1), 1e-5f);
        }
    }
}

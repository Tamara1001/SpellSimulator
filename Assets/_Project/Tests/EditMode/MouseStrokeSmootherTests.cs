using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Input.Tools;

namespace SpellSimulator.Tests
{
    /// <summary>Suavizado del trazo del mouse (PC): One Euro + curva Catmull-Rom.</summary>
    public class MouseStrokeSmootherTests
    {
        private const float Frame = 1f / 60f;

        /// <summary>Circulo de radio 0.3 dibujado en 1,5 s con temblor determinista de +-amp (UV).</summary>
        private static List<Vector2> JitteryCircle(float amp, int samples = 90)
        {
            var points = new List<Vector2>();
            var random = new System.Random(7);
            for (int i = 0; i <= samples; i++)
            {
                float a = 2f * Mathf.PI * i / samples;
                var jitter = new Vector2((float)random.NextDouble() * 2f - 1f, (float)random.NextDouble() * 2f - 1f) * amp;
                points.Add(new Vector2(0.5f, 0.5f) + 0.3f * new Vector2(Mathf.Cos(a), Mathf.Sin(a)) + jitter);
            }
            return points;
        }

        private static float PathLength(List<Vector2> points)
        {
            float length = 0f;
            for (int i = 1; i < points.Count; i++) length += (points[i] - points[i - 1]).magnitude;
            return length;
        }

        [Test]
        public void KeepsFirstAndLastPoint()
        {
            var raw = JitteryCircle(0.004f);
            foreach (var level in new[] { MouseSmoothing.Soft, MouseSmoothing.Medium, MouseSmoothing.Strong })
            {
                var smooth = MouseStrokeSmoother.Apply(raw, Frame, level);
                Assert.AreEqual(raw[0], smooth[0], level.Name);
                Assert.Less((smooth[smooth.Count - 1] - raw[raw.Count - 1]).magnitude, 1e-4f, level.Name + ": el trazo termina donde se solto");
            }
        }

        [Test]
        public void SamplesAreDenseAndEven()
        {
            var smooth = MouseStrokeSmoother.Apply(JitteryCircle(0.004f), Frame, MouseSmoothing.Medium);
            for (int i = 1; i < smooth.Count; i++)
                Assert.LessOrEqual((smooth[i] - smooth[i - 1]).magnitude, PenTool.MinPointSpacing * 1.6f, $"salto en {i}");
        }

        [Test]
        public void RemovesJitter_CloserToTheTrueCircle()
        {
            var raw = JitteryCircle(0.006f);
            var smooth = MouseStrokeSmoother.Apply(raw, Frame, MouseSmoothing.Medium);
            float RadiusError(List<Vector2> p)
            {
                float e = 0f;
                foreach (var q in p) e += Mathf.Abs((q - new Vector2(0.5f, 0.5f)).magnitude - 0.3f);
                return e / p.Count;
            }
            Assert.Less(RadiusError(smooth), RadiusError(raw));
            Assert.Less(PathLength(smooth), PathLength(raw), "el temblor alarga el camino; suavizado debe ser mas corto");
        }

        [Test]
        public void StrongerLevel_IsSmoother()
        {
            var raw = JitteryCircle(0.006f);
            float soft = PathLength(MouseStrokeSmoother.Apply(raw, Frame, MouseSmoothing.Soft));
            float strong = PathLength(MouseStrokeSmoother.Apply(raw, Frame, MouseSmoothing.Strong));
            Assert.LessOrEqual(strong, soft);
        }

        [Test]
        public void SingleClick_IsOnePoint()
        {
            var smooth = MouseStrokeSmoother.Apply(new List<Vector2> { new Vector2(0.2f, 0.2f) }, Frame, MouseSmoothing.Medium);
            Assert.AreEqual(1, smooth.Count);
        }

        [Test]
        public void Live_AddReusesTheCallersBuffer()
        {
            var smoother = new MouseStrokeSmoother(MouseSmoothing.Medium);
            var buffer = new List<Vector2>(64);
            var raw = JitteryCircle(0.002f);
            smoother.Begin(raw[0]);
            int total = 1;
            for (int i = 1; i < raw.Count; i++)
            {
                buffer.Clear();
                smoother.Add(raw[i], Frame, buffer);
                total += buffer.Count;
            }
            buffer.Clear();
            smoother.End(buffer);
            total += buffer.Count;
            Assert.AreEqual(MouseStrokeSmoother.Apply(raw, Frame, MouseSmoothing.Medium).Count, total);
        }
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>La manga de las manitos tapa toda la piel de una muñeca ovalada, girada y corrida del centro.</summary>
    public class SleeveFitMathTests
    {
        private static List<Vector2> Wrist(float a, float b, float turn, Vector2 at, float power = 1f)
        {
            var points = new List<Vector2>();
            for (int i = 0; i < 48; i++)
            {
                float t = i * Mathf.PI * 2f / 48f, cos = Mathf.Cos(t), sin = Mathf.Sin(t);
                float x = a * Mathf.Sign(cos) * Mathf.Pow(Mathf.Abs(cos), power), y = b * Mathf.Sign(sin) * Mathf.Pow(Mathf.Abs(sin), power);
                points.Add(new Vector2(at.x + x * Mathf.Cos(turn) - y * Mathf.Sin(turn), at.y + x * Mathf.Sin(turn) + y * Mathf.Cos(turn)));
            }
            return points;
        }

        private static float Farthest(List<Vector2> points, Vector2 center, float angle, Vector2 radii)
        {
            float max = 0f;
            foreach (Vector2 p in points)
            {
                float dx = p.x - center.x, dy = p.y - center.y;
                float x = (dx * Mathf.Cos(angle) + dy * Mathf.Sin(angle)) / radii.x, y = (dy * Mathf.Cos(angle) - dx * Mathf.Sin(angle)) / radii.y;
                max = Mathf.Max(max, Mathf.Sqrt(x * x + y * y));
            }
            return max;
        }

        [Test]
        public void MunecaOvalada_NadaAsoma_YLaMangaNoSobra()
        {
            foreach (float turn in new[] { 0f, 0.4f, 1.3f, -0.9f })
            {
                List<Vector2> skin = Wrist(0.032f, 0.019f, turn, new Vector2(0.004f, -0.003f));
                Assert.IsTrue(SleeveFitMath.Fit(skin, out Vector2 center, out float angle, out Vector2 radii));
                Assert.LessOrEqual(Farthest(skin, center, angle, radii), SleeveFitMath.InnerRadius, $"giro {turn}: la piel toca la tela");
                Assert.AreEqual(0.032f * SleeveFitMath.Slack / SleeveFitMath.InnerRadius, Mathf.Max(radii.x, radii.y), 1e-3f, $"giro {turn}: ancho");
                Assert.AreEqual(0.019f * SleeveFitMath.Slack / SleeveFitMath.InnerRadius, Mathf.Min(radii.x, radii.y), 1e-3f, $"giro {turn}: grueso");
                Assert.AreEqual(0.004f, center.x, 1e-3f);
                Assert.AreEqual(-0.003f, center.y, 1e-3f);
            }
        }

        [Test]
        public void MunecaCuadradita_LasEsquinasTambienEntran()
        {
            List<Vector2> skin = Wrist(0.03f, 0.02f, 0.3f, Vector2.zero, 0.5f);
            Assert.IsTrue(SleeveFitMath.Fit(skin, out Vector2 center, out float angle, out Vector2 radii));
            Assert.LessOrEqual(Farthest(skin, center, angle, radii), SleeveFitMath.InnerRadius);
        }

        [Test]
        public void SinPiel_NoHayManga()
        {
            Assert.IsFalse(SleeveFitMath.Fit(null, out _, out _, out _));
            Assert.IsFalse(SleeveFitMath.Fit(new List<Vector2> { Vector2.zero, Vector2.right }, out _, out _, out _));
            Assert.IsFalse(SleeveFitMath.Fit(new List<Vector2> { Vector2.zero, Vector2.right, Vector2.right * 2f }, out _, out _, out _), "alineados");
        }
    }
}

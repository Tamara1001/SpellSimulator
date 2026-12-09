using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World.Ambient;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>banderas25: el flameo de las telas no cruza nunca el plano de la pared (el aire ya descuenta 1 cm de margen) (ClothWallMath = la cuenta de StylizedLit).</summary>
    public class ClothWallMathTests
    {
        private static readonly float[] Gaps = { 0f, 0.01f, 0.03f, 0.045f, 0.1f, 0.2f, 0.49f };

        /// <summary>Onda de una fila como ClothRowOffset del shader (x), con la amplitud de un estandarte y rafaga fuerte de frente a la pared.</summary>
        private static float Row(float y, float t, float flutter, float length, float push)
        {
            float w = Mathf.Clamp01(-y / length);
            float wave = Mathf.Sin(t * 3.1f - y * 4f) * 0.65f + Mathf.Sin(t * 5.3f - y * 7f) * 0.35f;
            return (wave * 1f + push) * w * flutter;
        }

        [Test]
        public void Desplazamiento_NuncaCruzaLaPared()
        {
            foreach (float back in Gaps)
            foreach (float front in Gaps)
            for (float z = -3f; z <= 3f; z += 0.01f)
            {
                float c = ClothWallMath.Clamp(z, back, front);
                Assert.Greater(c, -back - 1e-6f, $"z {z} detras {back}");
                Assert.Less(c, front + 1e-6f, $"z {z} delante {front}");
            }
        }

        [Test]
        public void TelaEntera_ConInterpolacionEntreFilas_NoCruzaLaPared()
        {
            // Estandarte de la torre (Hanging 0.1 / 1.4 m, 2,1 m de largo) con el muro a 3,5 cm detras y una rafaga empujandolo contra el muro.
            const float back = 0.03f, front = ClothWallMath.FreeGap, flutter = 0.1f, length = 1.4f, rowStep = AmbientCloth.RowStep;
            for (float t = 0f; t < 20f; t += 0.07f)
            for (float y = 0f; y > -2.4f; y -= 0.037f)
            {
                float y0 = Mathf.Floor(y / rowStep) * rowStep, k = Mathf.Clamp01((y - y0) / rowStep);
                float r0 = ClothWallMath.Clamp(Row(y0, t, flutter, length, -1.2f), back, front);
                float r1 = ClothWallMath.Clamp(Row(y0 + rowStep, t, flutter, length, -1.2f), back, front);
                float z = Mathf.Lerp(r0, r1, k);
                Assert.GreaterOrEqual(z, -back, $"t {t} y {y}");
            }
        }

        [Test]
        public void HaciaAfuera_FlameaIgual_YHaciaElMuroSeRecorta()
        {
            // Sin pared: igual que antes de banderas25.
            Assert.AreEqual(0.13f, ClothWallMath.Clamp(0.13f, ClothWallMath.FreeGap, ClothWallMath.FreeGap), 1e-6f);
            Assert.AreEqual(-0.13f, ClothWallMath.Clamp(-0.13f, ClothWallMath.FreeGap, ClothWallMath.FreeGap), 1e-6f);
            // Muro detras a 3 cm: hacia afuera conserva mucho mas recorrido que hacia el muro.
            float outward = ClothWallMath.Clamp(0.15f, 0.03f, ClothWallMath.FreeGap);
            float inward = ClothWallMath.Clamp(-0.15f, 0.03f, ClothWallMath.FreeGap);
            Assert.Greater(outward, 0.05f);
            Assert.Greater(inward, -0.03f);
            Assert.Greater(outward, -inward * 2f);
        }

        [Test]
        public void Limite_Suave_PendienteUnoYMonotono()
        {
            const float gap = 0.05f;
            Assert.AreEqual(0.001f, ClothWallMath.Limit(0.001f, gap), 0.0001f, "al empezar casi no cambia");
            float last = -1f;
            for (float x = 0f; x < 2f; x += 0.005f)
            {
                float l = ClothWallMath.Limit(x, gap);
                Assert.GreaterOrEqual(l, last);
                Assert.LessOrEqual(l, gap);
                last = l;
            }
            Assert.AreEqual(0f, ClothWallMath.Limit(0.3f, 0f));
        }

        [Test]
        public void Amplitud_MenorCercaDelMuro()
        {
            Assert.AreEqual(ClothWallMath.NearScale, ClothWallMath.AmplitudeScale(0f, ClothWallMath.FreeGap), 1e-6f);
            Assert.Less(ClothWallMath.AmplitudeScale(0.03f, ClothWallMath.FreeGap), ClothWallMath.AmplitudeScale(0.15f, ClothWallMath.FreeGap));
            Assert.AreEqual(1f, ClothWallMath.AmplitudeScale(ClothWallMath.FreeGap, ClothWallMath.FreeGap), 1e-6f);
        }

        [Test]
        public void Aire_YSeparacionDelMuro()
        {
            Assert.AreEqual(ClothWallMath.FreeGap, ClothWallMath.Gap(0f, 0f, false));
            // Estandarte: pivote a 6 cm del muro, la tela sobresale 1,5 cm hacia atras: 3,5 cm de aire.
            Assert.AreEqual(0.035f, ClothWallMath.Gap(0.06f, 0.015f, true), 1e-5f);
            Assert.AreEqual(0f, ClothWallMath.Gap(0.01f, 0.015f, true), "metida en el muro: aire 0");
            Assert.AreEqual(0.03f, ClothWallMath.Quantize(0.0349f), 1e-6f);
            Assert.AreEqual(ClothWallMath.MinGap, ClothWallMath.Separation(0f), 1e-6f);
            Assert.AreEqual(0f, ClothWallMath.Separation(0.035f));
        }

        [Test]
        public void Shader_UsaElMismoLimite()
        {
            string shader = File.ReadAllText("Assets/_Project/Materials/StylizedLit.shader");
            var m = Regex.Match(shader, @"#define CLOTH_FREE_GAP ([0-9.]+)");
            Assert.IsTrue(m.Success, "StylizedLit.shader define CLOTH_FREE_GAP");
            Assert.AreEqual(ClothWallMath.FreeGap, float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), 1e-6f);
            StringAssert.Contains("r0.x = ClothWallClamp(r0.x);", shader, "el limite se aplica a cada fila antes de interpolar");
            StringAssert.Contains("r1.x = ClothWallClamp(r1.x);", shader);
            StringAssert.Contains(string.Format(System.Globalization.CultureInfo.InvariantCulture, "lerp({0:0.0###}, 1.0, saturate(min(_ClothGapBack, _ClothGapFront) / {1:0.0###}))", ClothWallMath.NearScale, ClothWallMath.FullScaleGap), shader);
        }
    }
}

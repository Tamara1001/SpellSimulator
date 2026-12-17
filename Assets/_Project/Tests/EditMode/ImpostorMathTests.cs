using NUnit.Framework;
using SpellSimulator.Rendering;
using UnityEngine;

namespace SpellSimulator.Tests
{
    /// <summary>impostores (KI-253): las cuentas que comparten el horneador, el campo de runtime y el shader.</summary>
    public class ImpostorMathTests
    {
        private static void Near(Vector3 a, Vector3 b, float tol = 1e-4f) =>
            Assert.Less((a - b).magnitude, tol, $"{a} != {b}");

        [Test]
        public void HemiOcta_IdaYVuelta()
        {
            var dirs = new[] { Vector3.up, Vector3.right, Vector3.forward, Vector3.left, Vector3.back, new Vector3(1, 1, 1).normalized, new Vector3(-0.3f, 0.2f, 0.9f).normalized };
            foreach (var d in dirs) Near(ImpostorMath.HemiOctDecode(ImpostorMath.HemiOctEncode(d)), d);
        }

        [Test]
        public void HemiOcta_DesdeAbajoCaeAlHorizonte()
        {
            Vector3 d = ImpostorMath.HemiOctDecode(ImpostorMath.HemiOctEncode(new Vector3(1f, -0.8f, 0f)));
            Near(d, Vector3.right);
        }

        [Test]
        public void Cuadros_ElBordeEsHorizontalYElCentroCenital()
        {
            const int n = ImpostorMath.DefaultFrames;
            int horizontales = 0;
            for (int r = 0; r < n; r++)
            for (int c = 0; c < n; c++)
            {
                Vector3 d = ImpostorMath.FrameDirection(c, r, n);
                Assert.AreEqual(1f, d.magnitude, 1e-4f);
                Assert.GreaterOrEqual(d.y, 0f);
                bool borde = r == 0 || c == 0 || r == n - 1 || c == n - 1;
                if (borde) { Assert.AreEqual(0f, d.y, 1e-4f, $"({c},{r})"); horizontales++; }
                Assert.AreEqual(new Vector2Int(c, r), ImpostorMath.FrameOf(d, n), "cada cuadro se elige a sí mismo");
            }
            Assert.AreEqual(4 * (n - 1), horizontales);
        }

        [Test]
        public void Ejes_IgualQueLaCamaraDelHorneado()
        {
            for (int r = 0; r < ImpostorMath.DefaultFrames; r++)
            for (int c = 0; c < ImpostorMath.DefaultFrames; c++)
            {
                Vector3 d = ImpostorMath.FrameDirection(c, r, ImpostorMath.DefaultFrames);
                ImpostorMath.FrameBasis(d, out Vector3 right, out Vector3 up);
                Vector3 hint = Mathf.Abs(d.y) > 0.999f ? Vector3.forward : Vector3.up;
                Quaternion cam = Quaternion.LookRotation(-d, hint);
                Near(right, cam * Vector3.right, 1e-3f);
                Near(up, cam * Vector3.up, 1e-3f);
            }
        }

        [Test]
        public void Giro_IgualQueEulerY()
        {
            var v = new Vector3(0.3f, 0.5f, -1.2f);
            foreach (float deg in new[] { 0f, 37f, 90f, 200f, -75f })
            {
                Near(ImpostorMath.RotateY(v, deg * Mathf.Deg2Rad), Quaternion.Euler(0f, deg, 0f) * v);
                Near(ImpostorMath.UnrotateY(ImpostorMath.RotateY(v, deg * Mathf.Deg2Rad), deg * Mathf.Deg2Rad), v);
                Assert.AreEqual(Mathf.DeltaAngle(0f, deg), ImpostorMath.YawOf(Quaternion.Euler(0f, deg, 0f)) * Mathf.Rad2Deg, 1e-3f);
            }
        }

        [Test]
        public void Atlas_LugaresYUv()
        {
            Assert.AreEqual(4, ImpostorMath.SlotsPerRow(16));
            Assert.AreEqual(3, ImpostorMath.SlotsPerRow(7));
            Assert.AreEqual(3840, ImpostorMath.AtlasSize(16, 6, 160));
            Assert.AreEqual(new Vector2Int((1 * 6 + 2) * 160, (1 * 6 + 3) * 160), ImpostorMath.FrameOrigin(5, 2, 3, 4, 6, 160));
            Vector2 uv = ImpostorMath.AtlasUv(5, 2, 3, -1f, -1f, 4, 6);
            Assert.AreEqual((1 * 6 + 2) / 24f, uv.x, 1e-6f);
            Assert.AreEqual((1 * 6 + 3) / 24f, uv.y, 1e-6f);
        }

        [Test]
        public void Memoria_Astc()
        {
            // 3840² en ASTC 6x6: 640² bloques de 16 B = 6,25 MiB; con mipmaps ×4/3.
            Assert.AreEqual(640L * 640 * 16, ImpostorMath.AstcBytes(3840, 6, false));
            Assert.AreEqual(640L * 640 * 16 * 4 / 3, ImpostorMath.AstcBytes(3840, 6, true));
        }

        [Test]
        public void Distancias_PorCalidad()
        {
            Assert.Less(ImpostorMath.StartDistance(GraphicsPlatform.Vr, 0), ImpostorMath.StartDistance(GraphicsPlatform.Vr, 1));
            Assert.Less(ImpostorMath.StartDistance(GraphicsPlatform.Vr, 1), ImpostorMath.StartDistance(GraphicsPlatform.Vr, 2));
            Assert.AreEqual(ImpostorMath.StartDistance(GraphicsPlatform.Vr, 2), ImpostorMath.StartDistance(GraphicsPlatform.Vr, 9), "fuera de rango = el último");
            Assert.AreEqual(30f, ImpostorMath.SlotStart(30f, 2f, 6f));
            Assert.AreEqual(90f, ImpostorMath.SlotStart(30f, 15f, 6f), "lo grande cambia más lejos");
            Assert.IsTrue(float.IsPositiveInfinity(ImpostorMath.SlotStart(0f, 2f, 6f)), "apagados: siempre real");
        }

        [Test]
        public void Cambio_ConHisteresisYTramado()
        {
            Assert.IsFalse(ImpostorMath.HideReal(29.9f, 30f, false));
            Assert.IsTrue(ImpostorMath.HideReal(30.1f, 30f, false));
            Assert.IsTrue(ImpostorMath.HideReal(29.5f, 30f, true), "ya apagado: sigue hasta 29");
            Assert.IsFalse(ImpostorMath.HideReal(28.9f, 30f, true));
            Assert.AreEqual(0f, ImpostorMath.ImpostorFade(25f, 30f));
            Assert.AreEqual(0.5f, ImpostorMath.ImpostorFade(28f, 30f), 1e-5f);
            Assert.AreEqual(1f, ImpostorMath.ImpostorFade(30f, 30f), "cuando se apaga el real, el impostor ya está entero");
            Assert.AreEqual(0f, ImpostorMath.ImpostorFade(500f, float.PositiveInfinity));
        }

        [Test]
        public void TintaReal_TerminaDondeArrancaElImpostor()
        {
            Assert.AreEqual(Vector2.zero, ImpostorMath.InkFade(0f), "apagados: la del material");
            Vector2 f = ImpostorMath.InkFade(30f);
            Assert.AreEqual(30f, f.y);
            Assert.Less(f.x, f.y);
        }

        [Test]
        public void TintaHorneada_EntreUnoYTresTexeles()
        {
            float pino = ImpostorMath.InkTexels(5.5f, 33f, 160), roca = ImpostorMath.InkTexels(1.2f, 30f, 160);
            Assert.That(pino, Is.InRange(1f, 3f));
            Assert.That(roca, Is.InRange(1f, 3f));
            Assert.Greater(roca, pino, "en lo chico la tinta ocupa más texeles");
            // 1,5 texeles en un horneado de 320 px con supermuestreo 2 = 3 px reales = 10,125 «px a 1080p».
            Assert.AreEqual(10.125f, ImpostorMath.OutlineWidthParam(1.5f, 320, 2), 1e-4f);
        }

        [Test]
        public void Firmas_SinNumeroDeTinte()
        {
            Assert.AreEqual("StylizedFoliage_TreePine", ImpostorMath.BaseMaterialName("StylizedFoliage_TreePine_2"));
            Assert.AreEqual("StylizedFoliage_TreeBush", ImpostorMath.BaseMaterialName("StylizedFoliage_TreeBush"));
            Assert.AreEqual("Stylized", ImpostorMath.BaseMaterialName("Stylized"));
            Assert.AreEqual("Rock2", ImpostorMath.BaseMaterialName("Rock2"), "sin guion bajo no es tinte");
            Color t = ImpostorMath.TintRatio(new Color(0.52f, 0.7f, 0.6f), new Color(0.6f, 0.78f, 0.66f));
            Assert.AreEqual(0.52f / 0.6f, t.r, 1e-5f);
            Assert.AreEqual(1f, ImpostorMath.TintRatio(Color.white, Color.white).g);
            Assert.AreEqual(2f, ImpostorMath.TintRatio(Color.white, new Color(0.1f, 0.1f, 0.1f)).b, "tope");
        }

        [Test]
        public void Celdas_DeCuarentaMetros()
        {
            Assert.AreEqual(new Vector2Int(0, 0), ImpostorMath.Sector(1f, 39f));
            Assert.AreEqual(new Vector2Int(-1, 1), ImpostorMath.Sector(-0.5f, 40f));
        }
    }
}

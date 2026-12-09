using NUnit.Framework;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>espejo21: con la luna de la torre un jugador de 1,75 m (con sombrero) se ve entero y con aire a los costados.</summary>
    public class MirrorSizeTests
    {
        private const float Hat = 2.0f;          // 1,75 m + sombrero
        private const float BodyHalf = 0.3f;     // hombros / brazos
        private const float Air = 0.2f;          // aire a cada lado de la imagen

        [TestCase(1.62f)]   // ojos en PC
        [TestCase(1.75f)]   // ojos en VR de pie (alto)
        [TestCase(1.5f)]    // VR más bajo
        public void CuerpoEnteroConAire(float eye)
        {
            float need = BodyHalf * 0.5f + Air;   // la imagen en la luna mide la mitad
            foreach (float y in new[] { 0f, Hat })
            {
                float h = FakeMirrorMath.ImageHeight(eye, y);
                float half = FakeMirrorMath.OvalHalfWidth(h, WhaMirror.PaneBottom, WhaMirror.PaneWidth, WhaMirror.PaneHeight);
                Assert.GreaterOrEqual(half, need, $"ojos {eye} m, punto a {y} m → luna a {h:0.00} m");
            }
        }

        [Test]
        public void AlturaDeMontaje()
        {
            // espejo22 (Tamara: «está muy bajo»): la luna de 0,2–0,3 m a 2,4–2,6 m sobre el piso de la planta baja.
            float top = WhaMirror.PaneBottom + WhaMirror.PaneHeight;
            Assert.That(WhaMirror.PaneBottom, Is.InRange(0.2f, 0.3f));
            Assert.That(top, Is.InRange(2.4f, 2.6f));
            Assert.That(WhaMirror.AxleHeight, Is.EqualTo((WhaMirror.PaneBottom + top) * 0.5f).Within(1e-4f));
            Assert.Greater(WhaMirror.ColliderSize.y, top + 0.2f, "la caja cubre el marco de arriba");
        }

        [Test]
        public void LaLunaAnteriorNoDabaAireArriba()
        {
            // 0,90 × 1,90 m desde 0,10 m (espejo18): a la altura del sombrero quedaban 27 cm de medio ancho.
            float h = FakeMirrorMath.ImageHeight(1.62f, Hat);
            Assert.Less(FakeMirrorMath.OvalHalfWidth(h, 0.1f, 0.9f, 1.9f), BodyHalf * 0.5f + Air);
        }

        [Test]
        public void OvalHalfWidth_CentroBordesYFuera()
        {
            Assert.AreEqual(0.65f, FakeMirrorMath.OvalHalfWidth(1.27f, 0.12f, 1.3f, 2.3f), 1e-4f);
            Assert.AreEqual(0f, FakeMirrorMath.OvalHalfWidth(0.05f, 0.12f, 1.3f, 2.3f));
            Assert.AreEqual(0f, FakeMirrorMath.OvalHalfWidth(2.5f, 0.12f, 1.3f, 2.3f));
        }
    }
}

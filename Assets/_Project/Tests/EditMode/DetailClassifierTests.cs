using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Rendering;

namespace SpellSimulator.Tests
{
    /// <summary>
    /// Pruebas unitarias de clasificacion y codificacion de ids de detalle en el canal alfa de vertice.
    /// </summary>
    public class DetailClassifierTests
    {
        [TestCase("#8F6138", DetailClassifier.Wood)]
        [TestCase("#F2E6C4", DetailClassifier.Plaster)]
        [TestCase("#8E8A80", DetailClassifier.Stone)]
        [TestCase("#FBF7EE", DetailClassifier.Paper)]
        [TestCase("#2E2E33", DetailClassifier.Metal)]
        [TestCase("#B83D47", DetailClassifier.Cloth)]
        [TestCase("#3F6B3A", DetailClassifier.None)]
        public void Classify_ExpectedMaterialForReferenceColors(string hex, int expectedId)
        {
            Assert.IsTrue(ColorUtility.TryParseHtmlString(hex, out Color color), $"Color invalido: {hex}");
            Assert.AreEqual(expectedId, DetailClassifier.Classify(color), $"Color {hex}");
        }

        [Test]
        public void EncodeDecode_RoundTripsAllSlots()
        {
            for (int id = 0; id < DetailClassifier.Slots; id++)
                Assert.AreEqual(id, DetailClassifier.Decode(DetailClassifier.Encode(id)), $"Ranura {id}");
        }

        [Test]
        public void Decode_AlphaOneMapsToUnclassifiedSlotSeven()
        {
            Assert.AreEqual(7, DetailClassifier.Decode(1f));
        }

        [Test]
        public void Tag_PreservesRgbAndEncodesClassifiedIdInAlpha()
        {
            Assert.IsTrue(ColorUtility.TryParseHtmlString("#8F6138", out Color wood));
            Color tagged = DetailClassifier.Tag(wood);

            Assert.AreEqual(wood.r, tagged.r, 1e-5f);
            Assert.AreEqual(wood.g, tagged.g, 1e-5f);
            Assert.AreEqual(wood.b, tagged.b, 1e-5f);
            Assert.AreEqual(DetailClassifier.Wood, DetailClassifier.Decode(tagged.a));
        }
    }
}

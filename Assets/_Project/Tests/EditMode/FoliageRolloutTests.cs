using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>
    /// follaje-lucio: los robles modelo que Lucio ajustó a mano quedaron como datos (el Build ya no depende de la escena) y la
    /// conversión solo toca los robles y abedules low-poly (no los CC0 Lite de arte-mapa5).
    /// </summary>
    public class FoliageRolloutTests
    {
        [Test]
        public void ModelOaks_SonLosTresDeLucio_ConSusAjustes()
        {
            var oaks = FoliageRollout.ModelOaks;
            Assert.AreEqual(3, oaks.Length);
            Assert.AreEqual("Oak 1", oaks[0].Name);
            Assert.AreEqual(0, oaks[0].Variant);
            Assert.AreEqual(-0.71f, oaks[0].LooseOffset.y, 1e-4f);   // Oak 1: hojas sueltas bajadas
            Assert.AreEqual(-0.34f, oaks[1].CardsOffset.y, 1e-4f);   // Oak 2: la bajada de todas las copas generadas
            Assert.AreEqual(-0.34f, oaks[1].LooseOffset.y, 1e-4f);
            Assert.AreEqual(0.764f, oaks[2].CardsScale, 1e-3f);      // Oak 3: copa subida y achicada
            Assert.AreEqual(0.751f, oaks[2].LooseScale, 1e-3f);
            for (int i = 0; i < oaks.Length; i++) Assert.AreEqual(i, oaks[i].Shape, "la forma de copa es la del índice del roble de prueba");
        }

        [Test]
        public void TryVariant_SoloRoblesYAbedulesLowPoly()
        {
            Assert.IsTrue(FoliageRollout.TryVariant("Oak_2", "Oak_", out int v));
            Assert.AreEqual(2, v);
            Assert.IsTrue(FoliageRollout.TryVariant("Birch_0", "Birch_", out v));
            Assert.AreEqual(0, v);
            Assert.IsFalse(FoliageRollout.TryVariant("Cc0Tree_1", "Oak_", out _));   // CC0 Lite (arte-mapa5): no se tocan
            Assert.IsFalse(FoliageRollout.TryVariant("Oak_Cc0", "Oak_", out _));
            Assert.IsFalse(FoliageRollout.TryVariant("Pine_1", "Oak_", out _));
            Assert.IsFalse(FoliageRollout.TryVariant(null, "Oak_", out _));
        }
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>follaje-todos: racimos del pino por pisos y racimos de la copa de un CC0 desde sus vértices.</summary>
    public class FoliageAllTreesTests
    {
        [Test]
        public void Pino_RacimosPorPisos_UnidosYMasChicosHaciaLaPunta()
        {
            for (int v = 0; v < 3; v++)
            {
                var blobs = FoliageAllTrees.PineBlobs(v, false);
                Assert.IsTrue(FoliageCards.IsConnected(blobs), $"variante {v}: racimos sueltos");
                Vector4 low = blobs[0], top = blobs[blobs.Length - 1];
                Assert.Greater(low.w, top.w);
                Assert.Greater(top.y, low.y);
                foreach (var b in blobs) Assert.Less(b.y + b.w, 8f);   // el pino mide ~7 m: la copa no lo pasa de largo
            }
        }

        [Test]
        public void PinoDeLaLadera_TieneMenosRacimos()
        {
            Assert.Less(FoliageAllTrees.PineBlobs(0, true).Length, FoliageAllTrees.PineBlobs(0, false).Length);
            Assert.IsTrue(FoliageCards.IsConnected(FoliageAllTrees.PineBlobs(3, true)));
        }

        [Test]
        public void Cc0_RacimosCubrenLaCopaSinSalirseDeLaCaja()
        {
            // Copa de prueba: puntos de una caja de 4 × 3 × 4 m a 5 m de altura.
            var points = new List<Vector3>();
            for (int x = 0; x <= 4; x++) for (int y = 0; y <= 3; y++) for (int z = 0; z <= 4; z++) points.Add(new Vector3(x - 2f, 5f + y, z - 2f));
            var blobs = FoliageAllTrees.CrownBlobs(points, 7);
            Assert.AreEqual(7, blobs.Length);
            Assert.IsTrue(FoliageCards.IsConnected(blobs));
            foreach (var b in blobs)
            {
                Assert.That(b.y, Is.InRange(5f, 8f));
                Assert.That(b.w, Is.InRange(0.45f, 2.4f));
            }
            Assert.AreEqual(0, FoliageAllTrees.CrownBlobs(new List<Vector3>(), 7).Length);
        }
    }
}

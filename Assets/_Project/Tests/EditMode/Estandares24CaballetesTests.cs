using NUnit.Framework;
using SpellSimulator.Canvas;
using UnityEngine;

namespace SpellSimulator.Tests
{
    /// <summary>estandares24-caballetes: el caballete gigante y el de la puerta se arman de la medida de su papel (preset L).</summary>
    public class Estandares24CaballetesTests
    {
        [Test]
        public void Caballetes_LasMedidasViejasSonElPresetL()
        {
            // El caballete gigante (3 × 2,2), los grandes del lago (1,4 × 1,6) y el de la puerta (0,9 × 1,2) llevaban un papel de 1 × 1,4:
            // ahora se piden 1 × 1,4, que es preset y no se recorta, asi el caballete se arma de la medida de su papel.
            foreach (var (w, h) in new[] { (3f, 2.2f), (1.4f, 1.6f), (0.9f, 1.2f) })
                Assert.AreEqual(new Vector2(1f, 1.4f), CanvasRules.Dimensions(CanvasRules.Nearest(CanvasKind.Sheet, w, h)), $"{w} × {h}");
            Assert.AreEqual(new Vector2(1f, 1.4f), CanvasRules.Dimensions(CanvasRules.Nearest(CanvasKind.Sheet, 1f, 1.4f)), "1 × 1,4 es preset");
        }

    }
}

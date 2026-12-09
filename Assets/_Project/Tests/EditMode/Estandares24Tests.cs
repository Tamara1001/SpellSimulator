using NUnit.Framework;
using SpellSimulator.Canvas;
using SpellSimulator.EditorTools.Map;
using UnityEngine;

namespace SpellSimulator.Tests
{
    /// <summary>estandares24 (mapa): papel que entra en su bandeja y caja y barril sueltos del puesto.</summary>
    public class Estandares24Tests
    {
        [Test]
        public void PapelDeBandeja_EntraEnLaBandeja()
        {
            // Bandeja de 50 × 38 cm (MapStructures.Tray): la hoja S (35 cm) entra; la de 45 cm la desbordaba.
            Assert.LessOrEqual(CanvasRules.SheetSquare[(int)CanvasSize.S], 0.38f);
        }

        [Test]
        public void PuestoDeSuministros_CajaYBarrilNoSeTocan()
        {
            // Caja chica de 40 cm (diagonal 0,57) y barril de 56 cm de diametro, apoyados sueltos: sin solaparse aunque giren.
            float gap = Vector2.Distance(MapStructures.SupplyCrateAt, MapStructures.SupplyBarrelAt);
            Assert.Greater(gap, 0.4f * Mathf.Sqrt(2f) * 0.5f + 0.28f + 0.1f);
            Assert.AreNotEqual(MapStructures.SupplyCrateName, MapStructures.SupplyBarrelName);
        }
    }
}

using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>Muro macizo de la torre (VR: el jugador se metia en la pared de la planta baja, 2026-12-07).</summary>
    public class TowerWallSolidTests
    {
        private const int Sides = TowerBuilder.Sides;

        [Test]
        public void Box_InnerFaceMatchesTheWall_AndIsAsThickAsIt()
        {
            float half = 180f / Sides * Mathf.Deg2Rad;
            for (int s = 0; s < Sides; s++)
            {
                TowerBuilder.WallSolidBox(s, 0f, 2f, out Vector3 c, out Vector3 size, out Quaternion rot);
                Vector3 outward = rot * Vector3.forward;
                Vector3 radial = TowerBuilder.Polar(1f, s * 360f / Sides, 0f);
                Assert.Greater(Vector3.Dot(outward, radial), 0.999f, "la caja mira hacia afuera");
                float inner = Vector3.Dot(c, radial) - size.z * 0.5f, outer = inner + size.z;
                Assert.AreEqual(TowerBuilder.InnerRadius * Mathf.Cos(half), inner, 1e-3f, "cara interior = cara interior del muro");
                Assert.AreEqual(TowerBuilder.OuterRadius * Mathf.Cos(half), outer, 1e-3f, "cara exterior = cara exterior del muro");
                Assert.AreEqual(1f, c.y, 1e-4f);
                Assert.AreEqual(2f, size.y, 1e-4f);
                // Ancho: cubre la cara interior del segmento (nada de rendijas por dentro) sin pasarse mas de 1 cm.
                float chord = 2f * TowerBuilder.InnerRadius * Mathf.Sin(half);
                Assert.That(size.x, Is.InRange(chord, chord + 0.011f));
            }
        }

        [Test]
        public void Openings_StayOpen_AndTheGroundFloorIsClosedElsewhere()
        {
            // Con la puerta (sur, abajo) abierta y alguna ventana: en la planta baja (filas 0-1) solo la puerta es hueco.
            int doors = 0;
            for (int s = 0; s < Sides; s++)
                if (TowerBuilder.WallOpening(s, 0)) doors++;
            Assert.AreEqual(1, doors, "en la fila 0 solo la puerta queda abierta");
            bool anyWindow = false;
            for (int s = 0; s < Sides; s++) anyWindow |= TowerBuilder.WallOpening(s, 3);
            Assert.IsTrue(anyWindow, "las ventanas siguen siendo huecos");
        }

        /// <summary>KI-228: las ventanas altas del norte quedan en los pisos de abajo; en el ultimo daban al voladizo de la terraza.</summary>
        [Test]
        public void Slits_NotOnTheLastFloor()
        {
            int rowsPerFloor = 8, slitRow = 5, last = TowerBuilder.Floors - 1;
            bool lower = false, top = false;
            for (int s = 0; s < Sides; s++)
            {
                lower |= TowerBuilder.WallOpening(s, slitRow);
                top |= TowerBuilder.WallOpening(s, last * rowsPerFloor + slitRow);
            }
            Assert.IsTrue(lower, "la planta baja conserva sus ventanas altas");
            Assert.IsFalse(top, "el ultimo piso no tiene ventanas altas");
        }
    }
}

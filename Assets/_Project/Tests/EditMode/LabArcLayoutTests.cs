using NUnit.Framework;
using SpellSimulator.Lab;
using UnityEngine;

namespace SpellSimulator.Tests
{
    /// <summary>Laboratorio 20 (L20a): el arco al frente no se pisa, no deja nada atrás y no tapa el campo.</summary>
    public class LabArcLayoutTests
    {
        private const float Gap = 0.05f;

        [Test]
        public void MueblesNoSePisan()
        {
            foreach (float s in new[] { -1f, 1f })
            {
                float desk = s * LabArcLayout.DeskDeg;
                Assert.IsFalse(LabArcLayout.Overlap(desk, LabArcLayout.DeskRadius, LabArcLayout.DeskSize,
                    LabArcLayout.PreviewDeg, LabArcLayout.PreviewRadius, LabArcLayout.PreviewSize, Gap), "escritorio y vista previa");
                Assert.IsFalse(LabArcLayout.Overlap(desk, LabArcLayout.DeskRadius, LabArcLayout.DeskSize,
                    desk, LabArcLayout.HutchRadius, LabArcLayout.HutchSize, 0f), "escritorio y su tablero");
            }
            Assert.IsFalse(LabArcLayout.Overlap(LabArcLayout.DeskDeg, LabArcLayout.DeskRadius, LabArcLayout.DeskSize,
                LabArcLayout.EaselDeg, LabArcLayout.EaselRadius, LabArcLayout.EaselSize, Gap), "escritorio del campo y atril alto");
            Assert.IsFalse(LabArcLayout.Overlap(-LabArcLayout.DeskDeg, LabArcLayout.DeskRadius, LabArcLayout.DeskSize,
                LabArcLayout.GrimoireDeg, LabArcLayout.GrimoireRadius, LabArcLayout.GrimoireSize, Gap), "escritorio del sello y grimorio");
        }

        [Test]
        public void NadaDetrasNiMasAllaDelArco()
        {
            float[] degs = { LabArcLayout.PreviewDeg, LabArcLayout.DeskDeg, -LabArcLayout.DeskDeg, LabArcLayout.EaselDeg, LabArcLayout.GrimoireDeg, LabArcLayout.LampDeg };
            foreach (float d in degs)
            {
                Assert.LessOrEqual(Mathf.Abs(d), LabArcLayout.MaxDeg, "rumbo " + d);
                Assert.Greater(LabArcLayout.Point(d, 1f).z, 0f, "adelante del jugador: " + d);
            }
        }

        [Test]
        public void LanzarSeAlcanzaYLosTablerosNoTapanElCampo()
        {
            Assert.LessOrEqual(LabArcLayout.FrontDistance(LabArcLayout.PreviewRadius, LabArcLayout.PreviewSize), 0.6f, "LANZAR sin dar un paso");
            Assert.LessOrEqual(LabArcLayout.FrontDistance(LabArcLayout.DeskRadius, LabArcLayout.DeskSize), 1.05f, "escritorio a un paso");
            Assert.GreaterOrEqual(LabArcLayout.InnerEdgeDeg(LabArcLayout.DeskDeg, LabArcLayout.HutchRadius, LabArcLayout.HutchSize),
                LabArcLayout.FieldViewDeg, "el tablero no entra en la vista del campo");
        }

        [Test]
        public void PuntoYRumboSonInversos()
        {
            Vector3 p = LabArcLayout.Point(-39f, 1.3f);
            Assert.AreEqual(-39f, LabArcLayout.Bearing(p), 1e-3f);
            Assert.AreEqual(1.3f, p.magnitude, 1e-4f);
            Vector3 forward = LabArcLayout.Facing(39f) * Vector3.forward;
            Assert.AreEqual(39f, LabArcLayout.Bearing(forward), 1e-3f, "el mueble mira hacia afuera (su frente al jugador)");
        }
    }
}

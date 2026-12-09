using NUnit.Framework;
using SpellSimulator.Canvas;
using SpellSimulator.Lab;
using UnityEngine;

namespace SpellSimulator.Tests
{
    /// <summary>Tanda lab25: el papel de prueba del laboratorio arranca con la hoja M, acostado en el piso y con la cara al cielo.</summary>
    public class Lab25PaperDefaultTests
    {
        [Test]
        public void PapelDeArranque_EsLaHojaMDeLaTiendaYUnTamanoMasQueAntes()
        {
            Assert.AreEqual(CanvasRules.SheetSquare[(int)CanvasSize.M], LabSealSpec.DefaultPaperSize, 1e-5f, "hoja M cuadrada de la tienda");
            Assert.AreEqual(2, LabSealBenchMath.PaperIndex(LabSealSpec.DefaultPaperSize), "el siguiente de 0,45 en la lista del banco");
            Assert.AreEqual(LabSealSpec.DefaultPaperSize, LabSealSpec.Default().paperSize, 1e-5f);
        }

        [Test]
        public void PapelDeArranque_EsElAtajoPisoYMiraAlCielo()
        {
            LabSealSpec s = LabSealSpec.Default();
            LabSealSpec floor = LabSealBenchMath.ApplyPaperPreset(LabSealSpec.Default(), LabSealSpec.DefaultPaperPose);
            Assert.AreEqual("Piso", LabSealBenchMath.PaperPoseName(s.paperPose));
            Assert.AreEqual(floor.paperX, s.paperX, 1e-5f);
            Assert.AreEqual(floor.paperDistance, s.paperDistance, 1e-5f);
            Assert.AreEqual(floor.paperYawDeg, s.paperYawDeg, 1e-5f);
            Assert.AreEqual(floor.paperHeight, s.paperHeight, 1e-5f);
            Assert.AreEqual(floor.paperTiltDeg, s.paperTiltDeg, 1e-5f);

            Vector3 dir = LabSealBenchMath.PaperDirection(s.paperYawDeg, s.paperTiltDeg, out _);
            Assert.Greater(dir.y, 0.999f, "la cara para dibujar mira al cielo (dispara arriba)");
            float center = LabSealBenchMath.PaperCenterHeight(s.paperHeight, s.paperTiltDeg, s.paperSize);
            Assert.AreEqual(LabSealBenchMath.FloorClearance, center, 1e-4f, "apoyado: el centro a 2 cm del piso, sin enterrarse");
        }

        [Test]
        public void DobleClicEnLasVariablesDelPapel_VuelveAlArranque()
        {
            Assert.AreEqual(LabSealSpec.DefaultPaperTiltDeg, LabSealCatalog.Get(LabSealVarId.PaperTilt).Default, 1e-5f);
            Assert.AreEqual(LabSealSpec.DefaultPaperYawDeg, LabSealCatalog.Get(LabSealVarId.PaperYaw).Default, 1e-5f);
            Assert.AreEqual(LabSealSpec.DefaultPaperHeight, LabSealCatalog.Get(LabSealVarId.PaperHeight).Default, 1e-5f);
            Assert.AreEqual(LabSealSpec.DefaultPaperDistance, LabSealCatalog.Get(LabSealVarId.PaperDistance).Default, 1e-5f);
        }
    }
}

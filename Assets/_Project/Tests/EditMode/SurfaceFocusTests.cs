using NUnit.Framework;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>Vista completa (Tab) de un lienzo: la cámara queda dentro del alcance de dibujo de PC y no atraviesa techos.</summary>
    public class SurfaceFocusTests
    {
        private const float PcMaxDrawDistance = 5f; // PhysicalTool.pcMaxDrawDistance

        [Test]
        public void LienzoGrandeDelPiso_LaCamaraQuedaAlAlcanceDelLapiz()
        {
            // Un lienzo de 4 x 4 m en el piso: encuadrarlo entero pedía ~5 m, fuera del alcance de dibujo.
            float fit = SurfaceFocus.FitDistance(4f, 4f, 60f, 1.78f);
            Assert.Greater(fit, PcMaxDrawDistance - 0.2f, "el caso del bug: encuadrar pedía quedar casi fuera de rango");
            float distance = SurfaceFocus.CanvasDistance(fit, 0.6f, float.PositiveInfinity);
            Assert.LessOrEqual(distance, SurfaceFocus.MaxCanvasDistance);
            // Las esquinas (a 2 m del centro en cada eje) también quedan al alcance, y el lienzo entra entero a lo alto (campo de 60°).
            float corner = UnityEngine.Mathf.Sqrt(distance * distance + 2f * 2f + 2f * 2f);
            Assert.Less(corner, PcMaxDrawDistance, "esquina a " + corner + " m");
            Assert.GreaterOrEqual(2f * distance * UnityEngine.Mathf.Tan(30f * UnityEngine.Mathf.Deg2Rad), 4f, "entra entero");
        }

        [Test]
        public void LienzoChico_NoCambia()
        {
            float fit = SurfaceFocus.FitDistance(0.6f, 0.45f, 60f, 1.78f);
            Assert.AreEqual(fit, SurfaceFocus.CanvasDistance(fit, 0.1f, float.PositiveInfinity), 1e-5f);
        }

        [Test]
        public void ConTecho_SeAcercaSinPasarDelMinimo()
        {
            Assert.AreEqual(2.5f * 0.85f, SurfaceFocus.CanvasDistance(4f, 0.6f, 2.5f), 1e-5f, "techo a 2,5 m del lienzo");
            Assert.AreEqual(0.6f, SurfaceFocus.CanvasDistance(4f, 0.6f, 0.3f), 1e-5f, "nunca más cerca que el mínimo");
            Assert.AreEqual(3f, SurfaceFocus.CanvasDistance(3f, 0.6f, 3.5f), 1e-5f, "lo que está más lejos que la cámara no cuenta");
        }
    }
}

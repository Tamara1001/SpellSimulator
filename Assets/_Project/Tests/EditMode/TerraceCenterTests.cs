using NUnit.Framework;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests
{
    /// <summary>Paso al disco central de cristal de la terraza: se libera al agacharse y saltar, y queda abierto (Tamara, 2026-12-07).</summary>
    public class TerraceCenterTests
    {
        [Test]
        public void Centro_CerradoHastaAgacharseYSaltar_YDespuesQuedaAbierto()
        {
            Assert.IsFalse(TerraceRules.CenterOpen(true, false, false), "tutorial recien empezado: cerrado");
            Assert.IsTrue(TerraceRules.CenterOpen(true, true, false), "ya se agacho y salto: abierto");
            Assert.IsTrue(TerraceRules.CenterOpen(true, false, true), "lo aprendio en otra vuelta: abierto aunque se rearme el tutorial");
            Assert.IsTrue(TerraceRules.CenterOpen(false, false, false), "fuera del tutorial no hay barrera");
        }

        [Test]
        public void Paso_DespuesDelMuroYAntesDeLaReja_YDeUnMetroYMedioOMenos()
        {
            // El camino baja de angulo: muro (325) → paso → reja (195).
            Assert.Less(TerraceRules.CenterGateAngle + TerraceRules.CenterGateHalfArc, TerraceRules.JumpWallAngle);
            Assert.Greater(TerraceRules.CenterGateAngle - TerraceRules.CenterGateHalfArc, TerraceRules.GateAngle);
            float width = 2f * TerraceRules.CenterGateHalfArc * UnityEngine.Mathf.Deg2Rad * 4.1f;
            Assert.That(width, Is.InRange(1.0f, 1.5f), "entra la capsula (0,6 m) con margen");
        }

        [Test]
        public void Apertura_SuaveDeCeroAUno()
        {
            Assert.AreEqual(0f, TerraceRules.CenterOpenEase(0f), 1e-5f);
            Assert.AreEqual(1f, TerraceRules.CenterOpenEase(1f), 1e-5f);
            Assert.AreEqual(1f, TerraceRules.CenterOpenEase(3f), 1e-5f);
            Assert.Greater(TerraceRules.CenterOpenEase(0.5f), 0.5f, "arranca rapido");
            float prev = 0f;
            for (int i = 1; i <= 10; i++) { float e = TerraceRules.CenterOpenEase(i / 10f); Assert.GreaterOrEqual(e, prev); prev = e; }
        }
    }
}

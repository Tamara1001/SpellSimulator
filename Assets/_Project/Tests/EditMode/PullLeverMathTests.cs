using NUnit.Framework;
using SpellSimulator.World;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>Palancas que se bajan con la mano (tanda palancas17): recorrido por la mano o el mouse, tope con clic y vuelta sola.</summary>
    public class PullLeverMathTests
    {
        [Test]
        public void Mano_SiguiendoElArco_BajaHastaElTopeYNoSePasa()
        {
            float arc = PullLeverMath.ArcLength(0.44f, -45f);
            Assert.AreEqual(0.3456f, arc, 1e-3f);
            float t = PullLeverMath.HandStep(0f, arc * 0.5f, arc);
            Assert.AreEqual(0.5f, t, 1e-4f);
            t = PullLeverMath.HandStep(t, arc, arc);
            Assert.AreEqual(1f, t, 1e-6f, "el tope de abajo no se pasa");
            t = PullLeverMath.HandStep(0f, -0.2f, arc);
            Assert.AreEqual(0f, t, 1e-6f, "empujar hacia arriba desde el reposo no la mueve");
        }

        [Test]
        public void Mouse_HaciaAbajoBaja_HaciaArribaSube()
        {
            Assert.AreEqual(0.5f, PullLeverMath.PcStep(0f, -PullLeverMath.PcFullRangePixels * 0.5f), 1e-4f);
            Assert.AreEqual(0f, PullLeverMath.PcStep(0.2f, 1000f), 1e-6f);
        }

        [Test]
        public void Tope_CuentaUnaSolaVezAlLlegar_YSoloElContrario()
        {
            Assert.AreEqual(0, PullLeverMath.Thrown(0f, 0.3f, 0.9f), "a mitad de camino no acciona");
            Assert.AreEqual(1, PullLeverMath.Thrown(0f, 0.9f, 1f), "llegar abajo acciona");
            Assert.AreEqual(0, PullLeverMath.Thrown(0f, 1f, 1f), "quedarse en el tope no vuelve a accionar");
            Assert.AreEqual(0, PullLeverMath.Thrown(0f, 0.1f, 0f), "volver al reposo no acciona");
            // Interruptor encendido (descansa abajo): accionar es subirla.
            Assert.AreEqual(-1, PullLeverMath.Thrown(1f, 0.1f, 0f));
            Assert.AreEqual(0, PullLeverMath.Thrown(1f, 0.9f, 1f));
            Assert.AreEqual(1f, PullLeverMath.StopOf(1));
            Assert.AreEqual(0f, PullLeverMath.StopOf(-1));
        }

        [Test]
        public void AlSoltar_VuelveSolaAlReposo()
        {
            float t = 1f;
            for (int i = 0; i < 60; i++) t = PullLeverMath.Return(t, PullLeverMath.Rest(false), 1f / 60f);
            Assert.AreEqual(0f, t, 1e-6f, "en un segundo ya volvio arriba");
            Assert.AreEqual(1f, PullLeverMath.Return(1f, PullLeverMath.Rest(true), 0.1f), "un interruptor encendido se queda abajo");
            Assert.AreEqual(-22.5f, PullLeverMath.Angle(0f, -45f, 0.5f), 1e-4f);
        }
    }
}

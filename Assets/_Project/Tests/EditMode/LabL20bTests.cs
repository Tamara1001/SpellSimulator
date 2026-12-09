using NUnit.Framework;
using SpellSimulator.Lab;

namespace SpellSimulator.Tests
{
    /// <summary>Laboratorio 20 (L20b): barra de las variables y aviso de LANZAR.</summary>
    public class LabL20bTests
    {
        [Test]
        public void Barra_SeLlenaEntreMinYMaxYRecorta()
        {
            Assert.AreEqual(0f, LabPokeMath.Fill01(2f, 2f, 6f), 1e-5f);
            Assert.AreEqual(0.5f, LabPokeMath.Fill01(4f, 2f, 6f), 1e-5f);
            Assert.AreEqual(1f, LabPokeMath.Fill01(9f, 2f, 6f), 1e-5f);
            Assert.AreEqual(0f, LabPokeMath.Fill01(-1f, 2f, 6f), 1e-5f);
            Assert.AreEqual(1f, LabPokeMath.Fill01(3f, 3f, 3f), 1e-5f, "rango vacío con valor: llena");
        }

        [Test]
        public void Lanzar_EstadoYLeyenda()
        {
            Assert.AreEqual(LabLaunchState.Ready, LabLaunchCueMath.State(false, 0f));
            Assert.AreEqual(LabLaunchState.Cooldown, LabLaunchCueMath.State(false, 0.3f));
            Assert.AreEqual(LabLaunchState.Network, LabLaunchCueMath.State(true, 0f), "en red no funciona aunque no esté recargando");
            Assert.AreEqual("Lanza tu dibujo del atril", LabLaunchCueMath.Caption(LabLaunchState.Ready, true));
            Assert.AreEqual("Lanza el sello armado", LabLaunchCueMath.Caption(LabLaunchState.Ready, false));
            foreach (LabLaunchState s in new[] { LabLaunchState.Ready, LabLaunchState.Cooldown, LabLaunchState.Network })
                foreach (bool d in new[] { false, true })
                    StringAssert.DoesNotContain("…", LabLaunchCueMath.Caption(s, d), "Nunito SDF no tiene «…»");
        }

        [Test]
        public void Lanzar_LateSoloCuandoEstaListo()
        {
            float lo = float.MaxValue, hi = float.MinValue;
            for (float t = 0f; t < LabLaunchCueMath.PulsePeriod; t += 0.05f)
            {
                float g = LabLaunchCueMath.Glow(LabLaunchState.Ready, t);
                lo = UnityEngine.Mathf.Min(lo, g);
                hi = UnityEngine.Mathf.Max(hi, g);
            }
            Assert.Greater(hi - lo, 0.4f, "late");
            Assert.GreaterOrEqual(lo, LabLaunchCueMath.GlowLow - 1e-4f);
            Assert.AreEqual(LabLaunchCueMath.GlowOff, LabLaunchCueMath.Glow(LabLaunchState.Cooldown, 0.4f), 1e-5f);
            Assert.Less(LabLaunchCueMath.GlowOff, LabLaunchCueMath.GlowLow, "apagado se distingue del latido");
        }
    }
}

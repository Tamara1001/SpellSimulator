using NUnit.Framework;
using SpellSimulator.Core;
using UnityEngine;

namespace SpellSimulator.Tests
{
    /// <summary>tiro26: tiro cargado con Q (toque = cerquita, mantener = más lejos, con tope y respetando la masa).</summary>
    public class ThrowChargeMathTests
    {
        [Test]
        public void ToqueCorto_TiraAlMinimo()
        {
            Assert.AreEqual(0f, ThrowChargeMath.Charge(0f));
            Assert.AreEqual(0f, ThrowChargeMath.Charge(ThrowChargeMath.TapSeconds), "el toque entero es mínimo");
            Assert.AreEqual(0f, ThrowChargeMath.Charge(-1f));
            Assert.AreEqual(0f, ThrowChargeMath.Charge(float.NaN));
            Assert.AreEqual(7f * ThrowChargeMath.MinFactor, ThrowChargeMath.Speed(0f, 7f), 1e-5f);
        }

        [Test]
        public void Mantener_CargaConCurva_HastaElTope()
        {
            float prev = 0f;
            for (float t = ThrowChargeMath.TapSeconds + 0.05f; t <= ThrowChargeMath.FullSeconds; t += 0.05f)
            {
                float c = ThrowChargeMath.Charge(t);
                Assert.Greater(c, prev, $"sube siempre ({t:F2} s)");
                prev = c;
            }
            Assert.AreEqual(1f, ThrowChargeMath.Charge(ThrowChargeMath.FullSeconds), 1e-5f, "llena al tope");
            Assert.AreEqual(1f, ThrowChargeMath.Charge(5f), "no pasa del tope");
            float mid = (ThrowChargeMath.TapSeconds + ThrowChargeMath.FullSeconds) * 0.5f;
            Assert.AreEqual(0.5f, ThrowChargeMath.Charge(mid), 1e-4f, "simétrica en el medio");
            float early = ThrowChargeMath.TapSeconds + (ThrowChargeMath.FullSeconds - ThrowChargeMath.TapSeconds) * 0.25f;
            Assert.Less(ThrowChargeMath.Charge(early), 0.25f, "fina al principio (curva, no lineal)");
        }

        [Test]
        public void Fuerza_Interpolada_ConUmbrales()
        {
            Assert.AreEqual(7f * ThrowChargeMath.MaxFactor, ThrowChargeMath.Speed(1f, 7f), 1e-5f, "carga llena");
            Assert.AreEqual(7f * ThrowChargeMath.MaxFactor, ThrowChargeMath.Speed(3f, 7f), 1e-5f, "carga fuera de rango: tope");
            Assert.AreEqual(ThrowChargeMath.MinLift, ThrowChargeMath.Lift(0f), 1e-5f);
            Assert.AreEqual(ThrowChargeMath.MaxLift, ThrowChargeMath.Lift(1f), 1e-5f);
            Assert.Greater(ThrowChargeMath.Speed(0.5f, 7f), ThrowChargeMath.Speed(0f, 7f));
            Assert.Less(ThrowChargeMath.Speed(0.5f, 7f), ThrowChargeMath.Speed(1f, 7f));
        }

        [Test]
        public void LoPesado_SaleMasLento()
        {
            Assert.AreEqual(1f, ThrowChargeMath.MassFactor(0.2f), "una pluma");
            Assert.AreEqual(1f, ThrowChargeMath.MassFactor(ThrowChargeMath.MassFree));
            Assert.AreEqual(1f / Mathf.Sqrt(2f), ThrowChargeMath.MassFactor(22f), 1e-4f, "22 kg");
            Assert.Less(ThrowChargeMath.MassFactor(600f), 0.2f, "600 kg");
            Assert.Greater(ThrowChargeMath.MassFactor(600f), 0f, "pero algo sale");
            Vector3 light = ThrowChargeMath.Velocity(Vector3.forward, 1f, 1f, 7f);
            Vector3 heavy = ThrowChargeMath.Velocity(Vector3.forward, 1f, 100f, 7f);
            Assert.Greater(light.magnitude, heavy.magnitude * 2f);
        }

        [Test]
        public void Velocidad_HaciaLaMira_ConImpulsoArriba()
        {
            Vector3 v = ThrowChargeMath.Velocity(new Vector3(0f, 0f, 2f), 0f, 1f, 7f);
            Assert.AreEqual(7f * ThrowChargeMath.MinFactor, v.z, 1e-5f, "la mira se normaliza");
            Assert.AreEqual(ThrowChargeMath.MinLift, v.y, 1e-5f);
            Assert.AreEqual(0f, v.x, 1e-5f);
            Assert.AreNotEqual(Vector3.zero, ThrowChargeMath.Velocity(Vector3.zero, 0f, 1f, 7f), "sin mira no queda en cero");
        }

        [Test]
        public void Indicador_SoloAlCargar()
        {
            Assert.AreEqual(-1f, ThrowChargeMath.Indicator(-1f), "no se carga");
            Assert.AreEqual(-1f, ThrowChargeMath.Indicator(0.05f), "un toque no parpadea el indicador");
            Assert.AreEqual(1f, ThrowChargeMath.Indicator(2f));
            Assert.GreaterOrEqual(ThrowChargeMath.Indicator(ThrowChargeMath.TapSeconds + 0.01f), 0f);
        }
    }
}

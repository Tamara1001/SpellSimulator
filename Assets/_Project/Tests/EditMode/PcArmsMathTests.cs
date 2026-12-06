using NUnit.Framework;
using SpellSimulator.Player;
using UnityEngine;

namespace SpellSimulator.Tests
{
    public class PcArmsMathTests
    {
        [Test]
        public void Retraction_SinPared_EsCero()
        {
            Assert.AreEqual(0f, PcArmsMath.Retraction(2f, 0.8f, 0.2f), 1e-5f);
        }

        [Test]
        public void Retraction_PegadoALaPared_EsUno()
        {
            Assert.AreEqual(1f, PcArmsMath.Retraction(0.1f, 0.8f, 0.2f), 1e-5f);
        }

        [Test]
        public void Retraction_AMitadDeCamino_EsMedio()
        {
            Assert.AreEqual(0.5f, PcArmsMath.Retraction(0.5f, 0.8f, 0.2f), 1e-5f);
        }

        [Test]
        public void Smoothing_SiempreEntreCeroYUno_YCreceConElTiempo()
        {
            float a = PcArmsMath.Smoothing(10f, 0.01f);
            float b = PcArmsMath.Smoothing(10f, 0.1f);
            Assert.That(a, Is.GreaterThan(0f).And.LessThan(b));
            Assert.That(b, Is.LessThan(1f));
            Assert.AreEqual(0f, PcArmsMath.Smoothing(10f, 0f), 1e-6f);
        }

        [Test]
        public void Bob_QuietoNoSeMueve()
        {
            Assert.AreEqual(Vector2.zero, PcArmsMath.Bob(1.3f, 0f, 0.02f));
        }

        [Test]
        public void ClampReach_RecortaLoQueNoAlcanza()
        {
            Vector3 clamped = PcArmsMath.ClampReach(Vector3.zero, new Vector3(0f, 0f, 2f), 0.6f, 0.9f);
            Assert.AreEqual(0.54f, clamped.magnitude, 1e-4f);
            Vector3 near = new Vector3(0f, 0f, 0.3f);
            Assert.AreEqual(near, PcArmsMath.ClampReach(Vector3.zero, near, 0.6f, 0.9f));
        }

        [Test]
        public void ReachShift_AdelantaSoloLoQueFalta()
        {
            Assert.AreEqual(0f, PcArmsMath.ReachShift(Vector3.zero, new Vector3(0f, 0f, 0.4f), 0.6f, 0.9f, 0.2f), 1e-5f);
            Assert.AreEqual(0.06f, PcArmsMath.ReachShift(Vector3.zero, new Vector3(0f, 0f, 0.6f), 0.6f, 0.9f, 0.2f), 1e-5f);
            Assert.AreEqual(0.2f, PcArmsMath.ReachShift(Vector3.zero, new Vector3(0f, 0f, 2f), 0.6f, 0.9f, 0.2f), 1e-5f);
            Assert.AreEqual(0.05f, PcArmsMath.ReachShift(Vector3.zero, new Vector3(0f, 0f, 0.49f), 0.6f, 0.9f, 0.2f, 0.1f), 1e-5f,
                "ya adelantado de mas: vuelve atras");
        }
    }
}

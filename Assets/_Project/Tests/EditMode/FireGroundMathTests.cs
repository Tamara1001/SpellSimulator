using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Reactions;

namespace SpellSimulator.Tests
{
    /// <summary>Donde un hechizo de fuego muestrea el suelo para prender el pasto (pedido 2026-12-06: no quemar lo de atras).</summary>
    public class FireGroundMathTests
    {
        private readonly Vector3[] samples = new Vector3[FireGroundMath.MaxSamples];

        [Test]
        public void ChorroAlFrente_MuestreaAbajoYHaciaAdelante_NuncaAtras()
        {
            int n = FireGroundMath.GroundSamples(new Vector3(0f, 1.2f, 0f), Vector3.forward, 4f, samples);
            Assert.AreEqual(FireGroundMath.MaxSamples, n);
            Assert.AreEqual(Vector3.zero, samples[0]);
            for (int i = 1; i < n; i++)
            {
                Assert.Greater(samples[i].z, 0f, "ninguna muestra detras del sello");
                Assert.AreEqual(0f, samples[i].y);
            }
            Assert.AreEqual(4f, samples[n - 1].z, 1e-4f);
        }

        [Test]
        public void HaciaArriba_SoloElPuntoDeAbajo()
        {
            Assert.AreEqual(1, FireGroundMath.GroundSamples(new Vector3(2f, 1f, 3f), Vector3.up, 4f, samples));
            Assert.AreEqual(new Vector3(2f, 0f, 3f), samples[0]);
        }

        [Test]
        public void FueraDeAlcance_SoloSiElSueloQuedaLejos()
        {
            Assert.IsTrue(FireGroundMath.OutOfReach(5f, 2f));
            Assert.IsFalse(FireGroundMath.OutOfReach(1.2f, 2f));
        }
    }
}

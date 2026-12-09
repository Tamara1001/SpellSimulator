using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>flotar-fisico: el resorte de lo que flota (PinnedBody) vuelve a su altura sin rebotar, frena de costado y se aquieta.</summary>
    public class FloatSpringMathTests
    {
        private const float Dt = 0.02f;   // Fixed Timestep del proyecto

        /// <summary>Integra como PhysX (Euler semi-implicito) desde dy y velocidad; devuelve los pasos hasta quedar quieto (o -1).</summary>
        private static int Simulate(float dy, Vector3 v, int maxSteps, out float minDy, out float travel)
        {
            float y = -dy;   // altura relativa: 0 es la de flotar
            minDy = 0f;
            travel = 0f;
            int calm = 0;
            for (int i = 0; i < maxSteps; i++)
            {
                Vector3 a = FloatSpringMath.Acceleration(-y, v);
                v += a * Dt;
                y += v.y * Dt;
                travel += new Vector2(v.x, v.z).magnitude * Dt;
                minDy = Mathf.Min(minDy, -y);
                if (FloatSpringMath.Settled(-y, v, Vector3.zero)) { if (++calm >= FloatSpringMath.SettleSteps) return i; }
                else calm = 0;
            }
            return -1;
        }

        [Test]
        public void Bajado1m_VuelveASuAlturaEnPocosSegundos_SinPasarseMucho()
        {
            int steps = Simulate(1f, Vector3.zero, 400, out float minDy, out _);
            Assert.That(steps, Is.GreaterThan(0), "se aquieta");
            Assert.That(steps * Dt, Is.LessThan(3f), "en menos de 3 s");
            Assert.That(minDy, Is.GreaterThan(-0.1f), "se pasa menos de 10 cm (ζ ≈ 0,7)");
        }

        [Test]
        public void Empujon_LoLlevaUnosMetros_YFrena()
        {
            int steps = Simulate(0f, new Vector3(6f, 0.5f, 0f), 500, out _, out float travel);
            Assert.That(steps, Is.GreaterThan(0), "frena y se aquieta");
            Assert.That(steps * Dt, Is.LessThan(5f));
            Assert.That(travel, Is.InRange(3f, 5f), "un empujon de la mano (6 m/s) lo lleva ~4 m");
        }

        [Test]
        public void ElTopeEvitaLaCatapulta_YNoDependeDeLaMasa()
        {
            Assert.That(FloatSpringMath.Acceleration(10f, Vector3.zero).magnitude, Is.EqualTo(FloatSpringMath.MaxAcceleration).Within(1e-4f));
            Assert.That(FloatSpringMath.Acceleration(-10f, Vector3.zero).y, Is.LessThan(0f), "por arriba de su altura baja");
            Assert.That(FloatSpringMath.Acceleration(0f, Vector3.zero), Is.EqualTo(Vector3.zero), "en su altura y quieto no empuja");
        }

        [Test]
        public void Quieto_SoloCercaDeSuAltura_YSinMoverse()
        {
            Assert.IsTrue(FloatSpringMath.Settled(0.01f, new Vector3(0.02f, 0f, 0f), new Vector3(0f, 0.05f, 0f)));
            Assert.IsFalse(FloatSpringMath.Settled(0.05f, Vector3.zero, Vector3.zero), "lejos de su altura");
            Assert.IsFalse(FloatSpringMath.Settled(0f, new Vector3(0.2f, 0f, 0f), Vector3.zero), "se mueve");
            Assert.IsFalse(FloatSpringMath.Settled(0f, Vector3.zero, new Vector3(0.5f, 0f, 0f)), "gira");
            Assert.That(FloatSpringMath.SpinAcceleration(new Vector3(0f, 2f, 0f)).y, Is.LessThan(0f), "frena el giro");
        }
    }
}

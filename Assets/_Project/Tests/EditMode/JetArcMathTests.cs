using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Output;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>agua29: forma del arco del chorro de agua por angulo de tiro (<see cref="JetArcMath"/>).</summary>
    public class JetArcMathTests
    {
        private const float G = 9.81f;
        private const float L = 4f;

        private static Vector3[] Arc(Vector3 dir, out float endTime)
        {
            dir.Normalize();
            Vector3 v0 = dir * JetArcMath.LaunchSpeed(L, 1f, G);
            endTime = JetArcMath.EndTime(v0, G, JetArcMath.Classify(dir));
            var points = new Vector3[JetArcMath.Segments + 1];
            JetArcMath.Sample(Vector3.zero, v0, G, endTime, points);
            return points;
        }

        [Test]
        public void ClasificaArribaCostadoYAbajo()
        {
            Assert.AreEqual(JetAim.Up, JetArcMath.Classify(Vector3.up));
            Assert.AreEqual(JetAim.Up, JetArcMath.Classify(new Vector3(0f, 1f, 0.5f)));
            Assert.AreEqual(JetAim.Side, JetArcMath.Classify(Vector3.forward));
            Assert.AreEqual(JetAim.Side, JetArcMath.Classify(new Vector3(0f, 0.5f, 1f)));
            Assert.AreEqual(JetAim.Down, JetArcMath.Classify(new Vector3(0f, -1f, 1f)));
            Assert.AreEqual(JetAim.Down, JetArcMath.Classify(Vector3.down));
        }

        [Test]
        public void DeCostadoBajaUnCuartoDelLargoALaDistanciaDelCono()
        {
            Vector3 v0 = Vector3.forward * JetArcMath.LaunchSpeed(L, 1f, G);
            float t = L / v0.z;
            Vector3 p = JetArcMath.PositionAt(Vector3.zero, v0, G, t);
            Assert.AreEqual(L, p.z, 1e-3f);
            Assert.AreEqual(-JetArcMath.SideDropFraction * L, p.y, 1e-3f);
        }

        [Test]
        public void HaciaArribaEsMasCortoYTerminaEnElApice()
        {
            Vector3[] up = Arc(Vector3.up, out float upTime);
            Vector3[] side = Arc(Vector3.forward, out _);
            var cum = new float[up.Length];
            float upLen = JetArcMath.Accumulate(up, up.Length, cum);
            float sideLen = JetArcMath.Accumulate(side, side.Length, cum);
            Assert.Less(upLen, L, "el geiser no llega al largo del cono");
            Assert.Less(upLen, sideLen * 0.5f, "hacia arriba es mucho mas corto que de costado");
            // La punta es el apice: velocidad vertical nula y el punto mas alto.
            Vector3 v0 = Vector3.up * JetArcMath.LaunchSpeed(L, 1f, G);
            Assert.AreEqual(0f, JetArcMath.VelocityAt(v0, G, upTime).y, 1e-3f);
            Assert.AreEqual(JetArcMath.ApexHeight(v0, G), up[up.Length - 1].y, 1e-3f);
            for (int i = 1; i < up.Length; i++) Assert.GreaterOrEqual(up[i].y, up[i - 1].y - 1e-4f);
        }

        [Test]
        public void DeCostadoRecorreMuchoYDespuesCae()
        {
            Vector3[] side = Arc(Vector3.forward, out _);
            // Cruza el piso (1,2 m bajo la boca) lejos: mas alla del largo del cono.
            Assert.IsTrue(JetArcMath.CrossHeight(side, side.Length, -1.2f, out int seg, out float f));
            Vector3 hit = Vector3.Lerp(side[seg], side[seg + 1], f);
            Assert.Greater(hit.z, L * 0.9f);
            // Al principio casi recto: a un cuarto del largo bajo menos de 10 cm.
            Vector3 v0 = Vector3.forward * JetArcMath.LaunchSpeed(L, 1f, G);
            Assert.Greater(JetArcMath.PositionAt(Vector3.zero, v0, G, L * 0.25f / v0.z).y, -0.1f);
        }

        [Test]
        public void HaciaAbajoPegaCerca()
        {
            Vector3[] down = Arc(new Vector3(0f, -1f, 0.6f), out _);
            Assert.IsTrue(JetArcMath.CrossHeight(down, down.Length, -1.2f, out int seg, out float f));
            Vector3 hit = Vector3.Lerp(down[seg], down[seg + 1], f);
            Assert.Less(JetArcMath.Horizontal(Vector3.zero, hit), L * 0.3f);
        }

        [Test]
        public void LaTintaPoderosaLlevaElAguaMasLejosConTope()
        {
            float normal = JetArcMath.LaunchSpeed(L, 1f, G);
            Assert.Greater(JetArcMath.LaunchSpeed(L, 2f, G), normal);
            Assert.AreEqual(normal * JetArcMath.MaxInkSpeed, JetArcMath.LaunchSpeed(L, 100f, G), 1e-3f);
            Assert.AreEqual(normal * JetArcMath.MinInkSpeed, JetArcMath.LaunchSpeed(L, 0f, G), 1e-3f);
        }

        [Test]
        public void CortarYMedirElArco()
        {
            var points = new[] { Vector3.zero, new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, 2f), new Vector3(0f, 0f, 3f) };
            int n = JetArcMath.Truncate(points, points.Length, 1, 0.5f);
            Assert.AreEqual(3, n);
            Assert.AreEqual(1.5f, points[2].z, 1e-5f);
            var cum = new float[points.Length];
            Assert.AreEqual(1.5f, JetArcMath.Accumulate(points, n, cum), 1e-5f);

            Vector3 p = JetArcMath.PointAtLength(points, cum, n, 1.25f, out Vector3 tangent);
            Assert.AreEqual(1.25f, p.z, 1e-5f);
            Assert.AreEqual(1f, tangent.z, 1e-5f);

            float off = JetArcMath.DistanceToPath(points, cum, n, new Vector3(0.3f, 0f, 0.5f), out float along, out _);
            Assert.AreEqual(0.3f, off, 1e-5f);
            Assert.AreEqual(0.5f, along, 1e-5f);
        }
    }
}

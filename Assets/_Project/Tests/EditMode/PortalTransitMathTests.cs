using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>Viaje de objetos por los portales (tanda portales-objetos): cruce del disco y salida con velocidad y orientación relativas.</summary>
    public class PortalTransitMathTests
    {
        // Origen en el origen mirando a +Z; destino en (10, 0, 0) mirando a +X (girado 90°).
        private static readonly PortalFrame From = new PortalFrame(Vector3.zero, Quaternion.identity, new Vector2(0.75f, 0.95f), 0.125f);
        private static readonly PortalFrame To = new PortalFrame(new Vector3(10f, 0f, 0f), Quaternion.LookRotation(Vector3.right), new Vector2(0.75f, 0.95f), 0.125f);

        [Test]
        public void Crossed_SoloCuandoElCentroPasaDeLado()
        {
            Assert.IsTrue(PortalTransitMath.Crossed(0.1f, -0.05f, out bool front));
            Assert.IsTrue(front, "venía del lado de la llegada");
            Assert.IsTrue(PortalTransitMath.Crossed(-0.1f, 0.02f, out front));
            Assert.IsFalse(front);
            Assert.IsFalse(PortalTransitMath.Crossed(0.1f, 0.05f, out _), "se acerca sin cruzar");
            Assert.IsFalse(PortalTransitMath.Crossed(0f, 0f, out _), "quieto en el plano");
        }

        [Test]
        public void EntraPorElFrente_SalePorElFrenteDelDestino_ConLaMismaRapidez()
        {
            Vector3 v = new Vector3(0.5f, -1f, -4f);                 // hacia el disco, un poco a la derecha y cayendo
            Quaternion rot = Quaternion.Euler(10f, 30f, 0f);
            PortalTransitMath.Transit(From, To, true, 0.2f, new Vector3(0.3f, 0.4f, -0.01f), rot, v, Vector3.up * 2f,
                out Vector3 p, out Quaternion r, out Vector3 vo, out Vector3 wo);

            Assert.Greater(Vector3.Dot(vo, To.Out), 3.9f, "sale hacia afuera del destino con la misma componente");
            Assert.AreEqual(v.magnitude, vo.magnitude, 1e-4f, "conserva la rapidez");
            Assert.AreEqual(-1f, vo.y, 1e-4f, "lo vertical no cambia");
            Assert.AreEqual(To.HalfDepth + 0.2f + PortalTransitMath.ExitMargin, To.Side(p), 1e-4f, "queda fuera del volumen del destino");
            Assert.AreEqual(0.4f, p.y, 1e-4f, "a la misma altura en el disco");
            Quaternion rel = Quaternion.AngleAxis(270f, Vector3.up);   // 90° del destino + 180° de atravesar
            Assert.Less(Quaternion.Angle(rel * rot, r), 0.01f, "la orientación gira con el portal");
            Assert.AreEqual(2f, wo.y, 1e-4f, "el giro alrededor del vertical se conserva");
        }

        [Test]
        public void EntraPorDetras_TambienSalePorElFrente_YQuedaDentroDelDisco()
        {
            PortalTransitMath.Transit(From, To, false, 0.1f, new Vector3(3f, 5f, 0.01f), Quaternion.identity, new Vector3(0f, 0f, 2f), Vector3.zero,
                out Vector3 p, out _, out Vector3 vo, out _);
            Assert.Greater(Vector3.Dot(vo, To.Out), 1.99f);
            Vector3 local = Quaternion.Inverse(To.Rotation) * (p - To.Center);
            Assert.LessOrEqual(Mathf.Abs(local.x), To.HalfSize.x - PortalTransitMath.EdgeMargin + 1e-4f, "dentro del ancho del disco");
            Assert.LessOrEqual(Mathf.Abs(local.y), To.HalfSize.y - PortalTransitMath.EdgeMargin + 1e-4f, "dentro del alto del disco");
        }

        [Test]
        public void VelocidadParalelaAlDisco_NoVuelveAEntrar()
        {
            PortalTransitMath.Transit(From, To, true, 0f, Vector3.zero, Quaternion.identity, new Vector3(0f, -3f, 0.5f), Vector3.zero,
                out _, out _, out Vector3 vo, out _);
            Assert.GreaterOrEqual(Vector3.Dot(vo, To.Out), -1e-5f);
        }

        [Test]
        public void Enfriamiento_PorCuerpo_YBufferCircular()
        {
            PortalBodyCooldowns.Clear();
            PortalBodyCooldowns.Mark(7, 10f, 0.5f);
            Assert.IsFalse(PortalBodyCooldowns.Ready(7, 10.2f));
            Assert.IsTrue(PortalBodyCooldowns.Ready(8, 10.2f));
            Assert.IsTrue(PortalBodyCooldowns.Ready(7, 10.6f));
            for (int i = 100; i < 140; i++) PortalBodyCooldowns.Mark(i, 20f, 1f);   // se llena: pisa los más viejos
            Assert.IsFalse(PortalBodyCooldowns.Ready(139, 20.5f));
            PortalBodyCooldowns.Clear();
        }
    }
}

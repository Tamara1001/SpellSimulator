using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Net;

namespace SpellSimulator.Tests
{
    /// <summary>Pose de cabeza cuantizada y búfer de interpolación de los remotos (opt-faseB-red2).</summary>
    public class PoseBufferTests
    {
        [Test]
        public void HeadPose_RoundTrip_WithinAMillimeterAndHalfADegree()
        {
            Quaternion rot = Quaternion.Euler(-25f, 140f, 8f);
            NetHeadPose p = NetHeadPose.Encode(1234, new Vector3(0.12f, 0.71f, -0.05f), rot, true, new Vector3(0.3f, 0.2f, 0.35f), new Vector3(-0.28f, 0.1f, 0.4f));
            Assert.IsTrue(p.Valid);
            Assert.IsTrue(p.HasSpheres);
            Assert.AreEqual(1234, p.Stamp);
            Assert.Less(Vector3.Distance(p.Head, new Vector3(0.12f, 0.71f, -0.05f)), 0.001f);
            Assert.Less(Quaternion.Angle(p.HeadRotation, rot), 0.5f);
            Assert.Less(Vector3.Distance(p.MainHand, new Vector3(0.3f, 0.2f, 0.35f)), 0.001f);
            Assert.Less(Vector3.Distance(p.SecondaryHand, new Vector3(-0.28f, 0.1f, 0.4f)), 0.001f);
            Assert.AreEqual(29, p.WireBytes, "PC: con esferas");
        }

        [Test]
        public void HeadPose_WithoutSpheres_IsSmaller_AndContentIgnoresStamp()
        {
            NetHeadPose a = NetHeadPose.Encode(10, new Vector3(0f, 0.7f, 0f), Quaternion.identity, false, new Vector3(9f, 9f, 9f), Vector3.one);
            Assert.IsFalse(a.HasSpheres);
            Assert.AreEqual(Vector3.zero, a.MainHand, "sin esferas no se guardan");
            Assert.AreEqual(17, a.WireBytes, "VR: 17 B contra 52 de antes");
            NetHeadPose b = a;
            b.Stamp = 60;
            Assert.IsTrue(a.SameContent(b));
            Assert.IsFalse(a.Equals(b), "la marca nueva la hace distinta para Netcode (se manda)");
            NetHeadPose c = NetHeadPose.Encode(10, new Vector3(0f, 0.702f, 0f), Quaternion.identity, false, Vector3.zero, Vector3.zero);
            Assert.IsFalse(a.SameContent(c), "2 mm cambian el contenido");
            Assert.IsFalse(default(NetHeadPose).Valid);
        }

        [Test]
        public void Stamp_WrapsAndUnwraps()
        {
            Assert.AreEqual(1500, NetHeadPose.StampFor(1.5f));
            Assert.AreEqual((ushort)((70000) & 0xFFFF), NetHeadPose.StampFor(70f));
            Assert.AreEqual(10.05, PoseBufferMath.Unwrap(10.0, 1000, 1050), 1e-9);
            Assert.AreEqual(10.05, PoseBufferMath.Unwrap(10.0, 65510, 24), 1e-9, "da la vuelta: 65510 → 24 son 50 ms");
        }

        [Test]
        public void Bracket_FindsNeighbours_AndHoldsAtTheEnds()
        {
            double[] t = { 0.0, 0.05, 0.10, 0.15 };
            Assert.AreEqual(1, PoseBufferMath.Bracket(t, 4, 0.075, out float f));
            Assert.AreEqual(0.5f, f, 1e-4f);
            Assert.AreEqual(0, PoseBufferMath.Bracket(t, 4, -1.0, out f));
            Assert.AreEqual(0f, f);
            Assert.AreEqual(3, PoseBufferMath.Bracket(t, 4, 0.5, out f), "pasada la última: se queda en la última");
            Assert.AreEqual(0f, f);
            Assert.AreEqual(0, PoseBufferMath.Bracket(t, 1, 0.5, out f));
            Assert.AreEqual(-1, PoseBufferMath.Bracket(t, 0, 0.5, out f));
        }

        [Test]
        public void Clock_StaysADelayBehind_SnapsOnLongStalls_AndHoldsWhenIdle()
        {
            // Muestras cada 50 ms y el reloj a 90 cuadros por segundo: converge a newest − Delay.
            double play = -PoseBufferMath.Delay, newest = 0.0;
            float dt = 1f / 90f;
            for (int frame = 0; frame < 900; frame++)
            {
                double now = frame * dt;
                if (now >= newest + 0.05) newest += 0.05;
                play = PoseBufferMath.Advance(play, newest, dt, out bool snapped);
                Assert.IsFalse(snapped, "con paquetes parejos nunca salta");
            }
            Assert.AreEqual(newest - PoseBufferMath.Delay, play, 0.06, "anda unos 100 ms atrás de lo último");

            // Tirón: no llega nada 0,6 s y después llega todo junto → salta adelante (no se queda medio segundo atrás).
            double behind = PoseBufferMath.Advance(0.0, 1.0, dt, out bool jumped);
            Assert.IsTrue(jumped);
            Assert.AreEqual(1.0 - PoseBufferMath.Delay, behind, 1e-9);

            // Quieto: el dueño no manda; el reloj llega a la última muestra y se queda ahí, sin volver atrás.
            double idle = 0.95;
            for (int i = 0; i < 100; i++) idle = PoseBufferMath.Advance(idle, 1.0, dt, out _);
            Assert.AreEqual(1.0, idle, 1e-9);
        }

        [Test]
        public void Hold_OnlyAfterASilence()
        {
            Assert.IsFalse(PoseBufferMath.NeedsHold(1.0, 1.05));
            Assert.IsFalse(PoseBufferMath.NeedsHold(1.0, 1.2));
            Assert.IsTrue(PoseBufferMath.NeedsHold(1.0, 1.5), "medio segundo quieto: repetir la última justo antes de la nueva");
        }

        [Test]
        public void Clock_NeverGoesBackwards()
        {
            // multiplayer22: el reloj quedó adelantado (un paquete llegó tarde): la corrección lo frena, pero nunca lo hace volver atrás.
            double play = 1.0;
            for (int i = 0; i < 30; i++)
            {
                double next = PoseBufferMath.Advance(play, 1.0, 1f / 60f, out _);
                Assert.GreaterOrEqual(next, play, "no repite una pose vieja");
                play = next;
            }
            double ahead = PoseBufferMath.Advance(1.0, 1.05, 1f / 60f, out bool snapped);
            Assert.IsFalse(snapped);
            Assert.GreaterOrEqual(ahead, 1.0);
        }

        [Test]
        public void HeadPose_HoldFlags_DefaultToReachingOnOldBuilds()
        {
            // multiplayer22: sin el dato (build vieja) los brazos van a la esfera; con el dato, solo la mano que sostiene algo.
            NetHeadPose old = NetHeadPose.Encode(0, Vector3.up, Quaternion.identity, true, Vector3.zero, Vector3.zero);
            Assert.IsTrue(old.HoldsMain && old.HoldsSecondary);
            NetHeadPose mainOnly = NetHeadPose.Encode(0, Vector3.up, Quaternion.identity, true, Vector3.zero, Vector3.zero, NetHeadPose.HoldFlags(true, false));
            Assert.IsTrue(mainOnly.HoldsMain);
            Assert.IsFalse(mainOnly.HoldsSecondary);
            Assert.IsTrue(mainOnly.HasSpheres && mainOnly.Valid, "los bits nuevos no pisan los de siempre");
            Assert.AreEqual(29, mainOnly.WireBytes, "mismo tamaño");
        }
    }
}

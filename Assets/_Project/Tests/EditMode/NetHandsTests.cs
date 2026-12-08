using NUnit.Framework;
using SpellSimulator.Net;
using SpellSimulator.Player;
using UnityEngine;

namespace SpellSimulator.Tests
{
    /// <summary>Manos en red: lo que se cuantiza (mm, cierre en un byte) y que las manitos remotas copien muñeca y dedos.</summary>
    public class NetHandsTests
    {
        [Test]
        public void Cuantizado_PosicionEnMmYCierreEnUnByte()
        {
            foreach (float m in new[] { 0f, 0.4567f, -1.2345f, 2.5f })
                Assert.AreEqual(m, NetHandMath.UnpackMeters(NetHandMath.PackMeters(m)), 0.0006f, "metros " + m);
            Assert.AreEqual(32.767f, NetHandMath.UnpackMeters(NetHandMath.PackMeters(100f)), 0.001f, "se recorta, no da la vuelta");
            foreach (float c in new[] { 0f, 0.3f, 0.75f, 1f })
                Assert.AreEqual(c, NetHandMath.UnpackCurl(NetHandMath.PackCurl(c)), 0.003f, "cierre " + c);
            Assert.AreEqual(255, NetHandMath.PackCurl(1.7f));
            Assert.AreEqual(0, NetHandMath.PackCurl(-0.2f));
            Assert.AreEqual(0.05f, NetHandMath.SendInterval, 1e-6f, "20 Hz");
        }

        [Test]
        public void ManitosRemotas_CopianMunecaYCierre()
        {
            var avatar = new GameObject("AvatarDePrueba");
            try
            {
                avatar.transform.SetPositionAndRotation(new Vector3(3f, 1f, -2f), Quaternion.Euler(0f, 40f, 0f));
                VrRemoteHands hands = VrRemoteHands.Mount(avatar.transform);
                Assert.IsNotNull(hands, "No se montaron las manitos remotas (¿FBX sin Read/Write?)");
                Assert.IsFalse(hands.Visible, "Sin datos de red no se ven");

                var open = new float[5];
                var closed = new[] { 1f, 1f, 1f, 1f, 1f };
                Vector3 local = new Vector3(0.25f, 0.9f, 0.35f);
                Quaternion rotation = Quaternion.Euler(10f, 20f, 30f);
                hands.SetTarget(true, true, local, rotation, open);
                hands.ApplyNow();
                Assert.IsTrue(hands.Visible);
                hands.Probe(true, out Vector3 wrist, out Vector3 openTip);
                Assert.Less(Vector3.Distance(wrist, avatar.transform.TransformPoint(local)), 0.001f, "La muñeca va al punto recibido");

                hands.SetTarget(true, true, local, rotation, closed);
                hands.ApplyNow();
                hands.Probe(true, out _, out Vector3 closedTip);
                Assert.Greater(Vector3.Distance(openTip, closedTip), 0.03f, "El índice tiene que cerrarse");

                hands.SetTarget(true, false, Vector3.zero, Quaternion.identity, open);
                hands.ApplyNow();
                Assert.IsFalse(hands.Visible, "Sin VR (Valid = 0) se ocultan");
            }
            finally { Object.DestroyImmediate(avatar); }
        }
    }
}

using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>Giro del cuerpo de un jugador remoto en VR sin pose de cuerpo (multiplayer4).</summary>
    public class RemoteBodyYawTests
    {
        [Test]
        public void LaCabezaGiraLibreHastaElTope()
        {
            float body = RemoteGaitMath.FollowYaw(0f, 30f, 0f, 0f);
            Assert.AreEqual(0f, body, 1e-4f, "sin tiempo y dentro del tope, el cuerpo no se mueve");
            body = RemoteGaitMath.FollowYaw(0f, 120f, 0f, 0f);
            Assert.AreEqual(120f - RemoteGaitMath.MaxTwist, body, 1e-3f, "pasado el tope, el cuerpo acompaña");
            body = RemoteGaitMath.FollowYaw(170f, -170f, 0f, 0f);
            Assert.AreEqual(170f, body, 1e-3f, "cruzar ±180 es un giro chico");
        }

        [Test]
        public void CaminandoSeAlineaMasRapido()
        {
            float still = 0f, walking = 0f;
            for (int i = 0; i < 30; i++)
            {
                still = RemoteGaitMath.FollowYaw(still, 40f, 0f, 1f / 60f);
                walking = RemoteGaitMath.FollowYaw(walking, 40f, 1f, 1f / 60f);
            }
            Assert.Greater(walking, still);
            Assert.Greater(walking, 30f, "medio segundo caminando ya casi mira hacia la cabeza");
        }

        [Test]
        public void EnPcNoGira()
        {
            float body = 0f;
            for (int i = 0; i < 100; i++) body = RemoteGaitMath.FollowYaw(body, 0f, 0.5f, 1f / 60f);
            Assert.AreEqual(0f, body, 1e-4f);
        }

        [Test]
        public void GiroYCabeceoDeUnaRotacion()
        {
            Assert.AreEqual(90f, RemoteGaitMath.Yaw(Quaternion.Euler(0f, 90f, 0f), 0f), 1e-3f);
            Assert.AreEqual(12f, RemoteGaitMath.Yaw(Quaternion.Euler(90f, 0f, 0f), 12f), 1e-3f, "mirando abajo: se queda con el anterior");
            Assert.AreEqual(30f, RemoteGaitMath.Pitch(Quaternion.Euler(30f, 50f, 0f)), 1e-2f);
            Assert.AreEqual(180f, RemoteGaitMath.Wrap(-180f), 1e-4f);
            Assert.AreEqual(-90f, RemoteGaitMath.Wrap(270f), 1e-4f);
        }
    }
}

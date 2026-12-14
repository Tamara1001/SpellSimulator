using NUnit.Framework;
using SpellSimulator.Net;

namespace SpellSimulator.Tests
{
    /// <summary>red25: saludo de conexión, rechazo por versión y explicaciones de cortes y rechazos.</summary>
    public class NetLinkTests
    {
        private static NetLinkMath.Hello Hello(ushort protocol, string build = "0.9", string player = "abc") =>
            new NetLinkMath.Hello(protocol, build, "Android", player, "Tamara");

        [Test]
        public void Hello_RoundTrip_AndSeparatorIsCleaned()
        {
            var h = new NetLinkMath.Hello(NetLinkMath.ProtocolVersion, "1.2|x", "WindowsPlayer", "pid-1", "Ma|go");
            Assert.IsTrue(NetLinkMath.TryDecode(NetLinkMath.Encode(h), out var back));
            Assert.AreEqual(NetLinkMath.ProtocolVersion, back.Protocol);
            Assert.AreEqual("1.2/x", back.Build);
            Assert.AreEqual("WindowsPlayer", back.Platform);
            Assert.AreEqual("pid-1", back.PlayerId);
            Assert.AreEqual("Ma/go", back.Name);
        }

        [Test]
        public void Decode_RejectsMissingOrForeignPayloads()
        {
            Assert.IsFalse(NetLinkMath.TryDecode(null, out _));
            Assert.IsFalse(NetLinkMath.TryDecode(new byte[0], out _));
            Assert.IsFalse(NetLinkMath.TryDecode(System.Text.Encoding.UTF8.GetBytes("hola|que|tal|como|va"), out _));
            Assert.IsFalse(NetLinkMath.TryDecode(System.Text.Encoding.UTF8.GetBytes("SSx|a|b|c|d"), out _));
        }

        [Test]
        public void Reject_OnlyWhenProtocolDiffersOrNoHello()
        {
            Assert.IsNull(NetLinkMath.RejectReason(Hello(2), true, Hello(2, build: "otra")), "misma versión de red, otra build: pasa");
            StringAssert.Contains("La sala usa otra versión del juego (anfitrión v2", NetLinkMath.RejectReason(Hello(2), true, Hello(1)));
            StringAssert.Contains("vos v1", NetLinkMath.RejectReason(Hello(2), true, Hello(1)));
            StringAssert.Contains("Actualicen los dos a la misma build.", NetLinkMath.RejectReason(Hello(2), false, default));
        }

        [Test]
        public void RoomSameVersion_OnlyWhenThePropertyMatches()
        {
            Assert.IsTrue(NetLinkMath.RoomSameVersion(NetLinkMath.ProtocolVersion.ToString(), NetLinkMath.ProtocolVersion));
            Assert.IsFalse(NetLinkMath.RoomSameVersion((NetLinkMath.ProtocolVersion + 1).ToString(), NetLinkMath.ProtocolVersion));
            Assert.IsFalse(NetLinkMath.RoomSameVersion(null, NetLinkMath.ProtocolVersion), "sala de una build sin la propiedad: otra versión");
            Assert.IsFalse(NetLinkMath.RoomSameVersion("x", NetLinkMath.ProtocolVersion));
        }

        [Test]
        public void SameAccount_IgnoresEmptyIds()
        {
            Assert.IsTrue(NetLinkMath.SameAccount("abc", "abc"));
            Assert.IsFalse(NetLinkMath.SameAccount("", ""), "por IP directa no hay cuenta: nunca es fantasma");
            Assert.IsFalse(NetLinkMath.SameAccount("abc", "abd"));
        }

        [Test]
        public void DescribeDrop_ExplainsPauseVersionAndSilence()
        {
            StringAssert.Contains("congelado 25 s", NetLinkMath.DescribeDrop("", 60, 25, 3, false));
            StringAssert.Contains("para todos", NetLinkMath.DescribeDrop("", 60, 25, 3, true));
            StringAssert.Contains("apenas al entrar", NetLinkMath.DescribeDrop("", 1.5, 0, -1, false), "corte sin motivo al conectar");
            StringAssert.Contains("dejó de responder", NetLinkMath.DescribeDrop("", 120, 0, -1, false));
            StringAssert.DoesNotContain("congelado", NetLinkMath.DescribeDrop("", 120, 25, 600, false), "una pausa vieja no es la causa");
            string version = "Versión de red distinta: la sala es v2";
            Assert.AreEqual(version, NetLinkMath.DescribeDrop(version, 1, 0, -1, false));
        }

        [Test]
        public void DescribeJoinFailure_MapsServiceErrors()
        {
            StringAssert.Contains("llena", NetLinkMath.DescribeJoinFailure("Lobby is full"));
            StringAssert.Contains("ninguna sala con ese código", NetLinkMath.DescribeJoinFailure("lobby not found"));
            StringAssert.Contains("Ese código no existe", NetLinkMath.DescribeJoinFailure("lobby code 'LULULU' contains an invalid character 'L'"));
            StringAssert.Contains("eligió el anfitrión", NetLinkMath.DescribeJoinFailure("Lobby is full"));
            StringAssert.DoesNotContain("4", NetLinkMath.DescribeJoinFailure("Lobby is full"), "optim27b: el máximo es de 2 a 4, sin número fijo");
            StringAssert.Contains("no responde", NetLinkMath.DescribeJoinFailure("Failed to start the network manager"));
            StringAssert.Contains("Versión de red", NetLinkMath.DescribeJoinFailure("Versión de red distinta: la sala es v2"));
            StringAssert.StartsWith("No se pudo entrar", NetLinkMath.DescribeJoinFailure("algo raro"));
        }

        [Test]
        public void RelayChannel_BrowserUsesWebSockets_NativeUsesUdp()
        {
            Assert.IsTrue(NetLinkMath.PrefersWebSockets(true, false));
            Assert.IsFalse(NetLinkMath.PrefersWebSockets(false, false));
            Assert.IsTrue(NetLinkMath.PrefersWebSockets(false, true));
        }

        [Test]
        public void RelayChannel_RetriesOnceAndOnlyIfTheConnectionFailed()
        {
            Assert.IsTrue(NetLinkMath.RetryWithWebSockets(0, false, true, ""));
            Assert.IsFalse(NetLinkMath.RetryWithWebSockets(1, true, true, ""), "una sola vez");
            Assert.IsFalse(NetLinkMath.RetryWithWebSockets(0, true, true, ""), "ya iba por WebSocket");
            Assert.IsFalse(NetLinkMath.RetryWithWebSockets(0, false, false, ""), "código malo: no es el canal");
            Assert.IsFalse(NetLinkMath.RetryWithWebSockets(0, false, true, "otra versión"), "el anfitrión lo rechazó");
        }
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using SpellSimulator.Core;

namespace SpellSimulator.Tests
{
    public class PlayerListMathTests
    {
        [Test]
        public void Status_RoundTrips()
        {
            PlayerListMath.UnpackStatus(PlayerListMath.PackStatus(73, true, 4), out int h, out bool vr, out int f);
            Assert.AreEqual(73, h); Assert.IsTrue(vr); Assert.AreEqual(4, f);
            PlayerListMath.UnpackStatus(PlayerListMath.PackStatus(-1, false, 300), out h, out vr, out f);
            Assert.AreEqual(-1, h); Assert.IsFalse(vr); Assert.AreEqual(255, f);
            PlayerListMath.UnpackStatus(PlayerListMath.PackStatus(150, false, 0), out h, out _, out _);
            Assert.AreEqual(100, h);
        }

        [Test]
        public void Percent_NeverShowsZeroWhileAlive()
        {
            Assert.AreEqual(0, PlayerListMath.Percent(0f));
            Assert.AreEqual(1, PlayerListMath.Percent(0.004f));
            Assert.AreEqual(50, PlayerListMath.Percent(0.5f));
            Assert.AreEqual(100, PlayerListMath.Percent(1.2f));
        }

        [Test]
        public void Sort_HostFirstThenByArrival()
        {
            var list = new List<PlayerRosterEntry>
            {
                new PlayerRosterEntry { OwnerId = 3 },
                new PlayerRosterEntry { OwnerId = 1 },
                new PlayerRosterEntry { OwnerId = 0, IsHost = true },
            };
            PlayerListMath.Sort(list);
            Assert.AreEqual(0, list[0].OwnerId); Assert.AreEqual(1, list[1].OwnerId); Assert.AreEqual(3, list[2].OwnerId);
        }

        [Test]
        public void Line_ShowsRoleModeHealthAndFaints()
        {
            var e = new PlayerRosterEntry { OwnerId = 0, Name = "Ana", IsHost = true, IsLocal = true, IsVr = true, HealthPercent = 80, Faints = 2 };
            Assert.AreEqual("Ana (anfitrión, vos)  ·  VR  ·  vida 80 %  ·  2 desmayos", PlayerListMath.Line(e));
            var unknown = new PlayerRosterEntry { OwnerId = 2, Name = " ", HealthPercent = -1 };
            Assert.AreEqual("Jugador 3  ·  PC", PlayerListMath.Line(unknown));
        }
    }
}

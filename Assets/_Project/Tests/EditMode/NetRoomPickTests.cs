using System;
using NUnit.Framework;
using SpellSimulator.Net;

namespace SpellSimulator.Tests
{
    public class NetRoomPickTests
    {
        [Test]
        public void Joinable_OnlyOpenRoomsWithSlots()
        {
            Assert.IsTrue(NetRoomPick.Joinable(false, false, 1));
            Assert.IsFalse(NetRoomPick.Joinable(true, false, 3), "cerrada");
            Assert.IsFalse(NetRoomPick.Joinable(false, true, 3), "con clave");
            Assert.IsFalse(NetRoomPick.Joinable(false, false, 0), "llena");
        }

        [Test]
        public void Better_NewestWins()
        {
            var old = new DateTime(2026, 12, 7, 10, 0, 0);
            var fresh = old.AddMinutes(5);
            Assert.IsTrue(NetRoomPick.Better(old, false, default), "la primera siempre entra");
            Assert.IsTrue(NetRoomPick.Better(fresh, true, old));
            Assert.IsFalse(NetRoomPick.Better(old, true, fresh));
            Assert.IsFalse(NetRoomPick.Better(old, true, old), "empate: se queda la primera");
        }
    }
}

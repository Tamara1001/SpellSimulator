using NUnit.Framework;
using SpellSimulator.Net;

namespace SpellSimulator.Tests
{
    public class NetAvatarLookTests
    {
        [Test]
        public void RoundTrip_KeepsEveryOption()
        {
            int[] look = { 3, 0, 11, 7, 255, 5 };
            ulong packed = NetAvatarLook.Pack(look);
            var back = new int[NetAvatarLook.Options];
            Assert.IsTrue(NetAvatarLook.Unpack(packed, back));
            CollectionAssert.AreEqual(look, back);
        }

        [Test]
        public void DefaultValue_IsNotALook()
        {
            Assert.IsFalse(NetAvatarLook.IsValid(0UL), "la variable de red arranca en 0: todavía no llegó el aspecto");
            Assert.IsFalse(NetAvatarLook.Unpack(0UL, new int[NetAvatarLook.Options]));
            Assert.IsTrue(NetAvatarLook.IsValid(NetAvatarLook.Pack(new int[NetAvatarLook.Options])), "todo en 0 sigue siendo un aspecto válido");
        }

        [Test]
        public void OutOfRange_IsClamped()
        {
            var back = new int[NetAvatarLook.Options];
            NetAvatarLook.Unpack(NetAvatarLook.Pack(new[] { -4, 300, 1, 1, 1, 1 }), back);
            Assert.AreEqual(0, back[0]);
            Assert.AreEqual(255, back[1]);
        }
    }
}

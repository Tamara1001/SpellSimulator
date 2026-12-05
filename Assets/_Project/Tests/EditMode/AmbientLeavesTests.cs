using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>Rafagas de hojas del ambiente: nacen viento arriba del jugador y la direccion del viento es horizontal.</summary>
    public class AmbientLeavesTests
    {
        [Test]
        public void Flat_IsHorizontalAndNormalized_WithFallback()
        {
            Vector3 f = AmbientLeavesMath.Flat(new Vector3(2f, 5f, 0f));
            Assert.AreEqual(0f, f.y, 1e-5f);
            Assert.AreEqual(1f, f.magnitude, 1e-4f);
            Assert.AreEqual(Vector3.right, AmbientLeavesMath.Flat(Vector3.up));
        }

        [Test]
        public void GustOrigin_IsUpwind_AtTheGivenHeight()
        {
            Vector3 player = new Vector3(3f, 1f, -2f);
            Vector3 wind = AmbientLeavesMath.Flat(new Vector3(1f, 0f, 1f));
            Vector3 o = AmbientLeavesMath.GustOrigin(player, wind, 9f, 2f, 3f);
            Vector3 toPlayer = player - o;
            toPlayer.y = 0f;
            Assert.Greater(Vector3.Dot(toPlayer, wind), 8.9f);
            Assert.AreEqual(player.y + 3f, o.y, 1e-4f);
        }
    }
}

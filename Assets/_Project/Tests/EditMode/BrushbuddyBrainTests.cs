using NUnit.Framework;
using SpellSimulator.World.Companion;
using UnityEngine;

namespace SpellSimulator.Tests
{
    public class BrushbuddyBrainTests
    {
        private static BuddySenses Calm(float dist) => new BuddySenses
        {
            DistanceToPlayer = dist, Grounded = true, FireDistance = float.PositiveInfinity,
        };

        [Test]
        public void Idle_CloseToPlayer_StaysIdle()
        {
            Assert.AreEqual(BuddyState.Idle, BrushbuddyBrain.Next(BuddyState.Idle, 5f, Calm(2f)));
        }

        [Test]
        public void Idle_FarFromPlayer_Follows()
        {
            Assert.AreEqual(BuddyState.Follow, BrushbuddyBrain.Next(BuddyState.Idle, 0f, Calm(BrushbuddyBrain.FollowStart + 0.1f)));
        }

        [Test]
        public void Follow_UsesHysteresis_UntilClose()
        {
            float mid = (BrushbuddyBrain.FollowStart + BrushbuddyBrain.FollowStop) * 0.5f;
            Assert.AreEqual(BuddyState.Follow, BrushbuddyBrain.Next(BuddyState.Follow, 1f, Calm(mid)), "a media distancia sigue caminando");
            Assert.AreEqual(BuddyState.Idle, BrushbuddyBrain.Next(BuddyState.Idle, 1f, Calm(mid)), "a media distancia no arranca");
            Assert.AreEqual(BuddyState.Idle, BrushbuddyBrain.Next(BuddyState.Follow, 1f, Calm(BrushbuddyBrain.FollowStop - 0.1f)));
        }

        [Test]
        public void FireNear_Flees_AndKeepsFleeingUntilCalm()
        {
            var s = Calm(2f);
            s.FireNear = true;
            s.FireDistance = BrushbuddyBrain.FleeRadius - 1f;
            Assert.AreEqual(BuddyState.Flee, BrushbuddyBrain.Next(BuddyState.Idle, 0f, s));

            s.FireDistance = (BrushbuddyBrain.FleeRadius + BrushbuddyBrain.CalmRadius) * 0.5f;
            Assert.AreEqual(BuddyState.Flee, BrushbuddyBrain.Next(BuddyState.Flee, 3f, s), "entre los dos radios sigue huyendo");
            Assert.AreEqual(BuddyState.Idle, BrushbuddyBrain.Next(BuddyState.Idle, 3f, s), "entre los dos radios no empieza a huir");

            var calm = Calm(2f);
            Assert.AreEqual(BuddyState.Flee, BrushbuddyBrain.Next(BuddyState.Flee, BrushbuddyBrain.MinFleeTime * 0.5f, calm), "tiempo mínimo");
            Assert.AreEqual(BuddyState.Idle, BrushbuddyBrain.Next(BuddyState.Flee, BrushbuddyBrain.MinFleeTime + 0.1f, calm));
        }

        [Test]
        public void FarFireDoesNotScare()
        {
            var s = Calm(2f);
            s.FireNear = true;
            s.FireDistance = BrushbuddyBrain.FleeRadius + 0.5f;
            Assert.AreEqual(BuddyState.Idle, BrushbuddyBrain.Next(BuddyState.Idle, 0f, s));
        }

        [Test]
        public void OffGround_LongEnough_IsAirborne_AndLandsWhenSlow()
        {
            var s = Calm(2f);
            s.Grounded = false;
            s.AirTime = BrushbuddyBrain.AirborneAfter * 0.5f;
            Assert.AreEqual(BuddyState.Idle, BrushbuddyBrain.Next(BuddyState.Idle, 0f, s), "un saltito no cuenta");
            s.AirTime = BrushbuddyBrain.AirborneAfter + 0.05f;
            Assert.AreEqual(BuddyState.Airborne, BrushbuddyBrain.Next(BuddyState.Idle, 0f, s));

            s.Grounded = true; s.AirTime = 0f; s.Speed = 3f;
            Assert.AreEqual(BuddyState.Airborne, BrushbuddyBrain.Next(BuddyState.Airborne, 1f, s), "todavía rodando");
            s.Speed = 0.1f;
            Assert.AreEqual(BuddyState.Idle, BrushbuddyBrain.Next(BuddyState.Airborne, 1f, s));
            s.DistanceToPlayer = 10f;
            Assert.AreEqual(BuddyState.Follow, BrushbuddyBrain.Next(BuddyState.Airborne, 1f, s), "al aterrizar lejos vuelve a seguir");
        }

        [Test]
        public void Airborne_IgnoresFire()
        {
            var s = Calm(2f);
            s.Grounded = false; s.AirTime = 1f; s.FireNear = true; s.FireDistance = 0.5f;
            Assert.AreEqual(BuddyState.Airborne, BrushbuddyBrain.Next(BuddyState.Airborne, 0.5f, s));
        }

        [Test]
        public void GotWet_Shakes_ForShakeTime()
        {
            var s = Calm(2f);
            s.GotWet = true;
            Assert.AreEqual(BuddyState.Shake, BrushbuddyBrain.Next(BuddyState.Idle, 0f, s));
            var dry = Calm(2f);
            Assert.AreEqual(BuddyState.Shake, BrushbuddyBrain.Next(BuddyState.Shake, BrushbuddyBrain.ShakeTime * 0.5f, dry));
            Assert.AreEqual(BuddyState.Idle, BrushbuddyBrain.Next(BuddyState.Shake, BrushbuddyBrain.ShakeTime + 0.1f, dry));
        }

        [Test]
        public void Fire_BeatsShake()
        {
            var s = Calm(2f);
            s.FireNear = true; s.FireDistance = 1f;
            Assert.AreEqual(BuddyState.Flee, BrushbuddyBrain.Next(BuddyState.Shake, 0.1f, s));
        }

        [Test]
        public void SpeedFor_CatchesUpWhenVeryFar()
        {
            Assert.AreEqual(0f, BrushbuddyBrain.SpeedFor(BuddyState.Idle, 1f));
            Assert.AreEqual(BrushbuddyBrain.FollowSpeed, BrushbuddyBrain.SpeedFor(BuddyState.Follow, 5f));
            Assert.AreEqual(BrushbuddyBrain.CatchUpSpeed, BrushbuddyBrain.SpeedFor(BuddyState.Follow, BrushbuddyBrain.FollowStart * 2f + 1e-3f), 0.01f);
            Assert.AreEqual(BrushbuddyBrain.DashSpeed, BrushbuddyBrain.SpeedFor(BuddyState.Follow, 20f));
            Assert.AreEqual(BrushbuddyBrain.FleeSpeed, BrushbuddyBrain.SpeedFor(BuddyState.Flee, 1f));
        }

        [Test]
        public void SpeedFor_FarAway_OutrunsTheWalkingPlayer()
        {
            // KI-160: el jugador camina a 4,2 m/s en PC (2,6 en VR); lejos tiene que alcanzarlo, no quedar atrás.
            Assert.Greater(BrushbuddyBrain.SpeedFor(BuddyState.Follow, BrushbuddyBrain.DashDistance), 4.2f);
            float mid = BrushbuddyBrain.SpeedFor(BuddyState.Follow, 11f);
            Assert.Greater(mid, BrushbuddyBrain.CatchUpSpeed);
            Assert.Less(mid, BrushbuddyBrain.DashSpeed);
        }

        [Test]
        public void ShouldTeleport_OnlyWhenPlayerNotLooking()
        {
            Assert.IsTrue(BrushbuddyBrain.ShouldTeleport(30f, 0f, 0f, 0f, false, false));
            Assert.IsFalse(BrushbuddyBrain.ShouldTeleport(30f, 0f, 0f, 0f, false, true));
            Assert.IsTrue(BrushbuddyBrain.ShouldTeleport(5f, 0f, 4f, 0f, false, false), "trabado");
            Assert.IsFalse(BrushbuddyBrain.ShouldTeleport(5f, 0f, 1f, 0f, false, false));
            Assert.IsTrue(BrushbuddyBrain.ShouldTeleport(BrushbuddyBrain.TeleportDistance + 1f, 0f, 0f, 0f, false, false));
        }

        [Test]
        public void ShouldTeleport_OtherFloor_WhenNotLooking()
        {
            // El jugador subió un piso de la torre (5 m) y quedó justo encima: lejos en altura, cerca en el plano.
            Assert.IsTrue(BrushbuddyBrain.ShouldTeleport(1f, -5f, 0f, 0f, false, false));
            Assert.IsTrue(BrushbuddyBrain.ShouldTeleport(1f, 5f, 0f, 0f, false, false));
            Assert.IsFalse(BrushbuddyBrain.ShouldTeleport(1f, -5f, 0f, 0f, false, true));
            Assert.IsFalse(BrushbuddyBrain.ShouldTeleport(1f, -1f, 0f, 0f, false, false), "un escalón no es otro piso");
        }

        [Test]
        public void ShouldTeleport_Airborne_OnlyWhenLostOrFallen()
        {
            Assert.IsFalse(BrushbuddyBrain.ShouldTeleport(30f, 0f, 5f, 1f, true, false), "el viento lo lleva: no reaparece");
            Assert.IsTrue(BrushbuddyBrain.ShouldTeleport(3f, 0f, 0f, BrushbuddyBrain.LostAirTime + 0.5f, true, true), "trabado en el aire");
            Assert.IsTrue(BrushbuddyBrain.ShouldTeleport(0.5f, -(BrushbuddyBrain.FallLimit + 1f), 0f, 0.5f, true, true), "cayó del mundo");
        }

        [Test]
        public void RespawnCandidate_FirstBehind_ThenSides()
        {
            Vector3 feet = new Vector3(10f, 1f, 0f), fwd = new Vector3(0f, -0.3f, 2f);
            Assert.AreEqual(new Vector3(10f, 1f, -2.5f).ToString("F3"), BrushbuddyBrain.RespawnCandidate(feet, fwd, 0).ToString("F3"));
            Vector3 left = BrushbuddyBrain.RespawnCandidate(feet, fwd, 3), right = BrushbuddyBrain.RespawnCandidate(feet, fwd, 4);
            Assert.Less(left.x, feet.x);
            Assert.Greater(right.x, feet.x);
            for (int i = 0; i < BrushbuddyBrain.RespawnOffsets.Length; i++)
            {
                Vector3 c = BrushbuddyBrain.RespawnCandidate(feet, fwd, i);
                Assert.AreEqual(feet.y, c.y, 1e-5f);
                float d = Vector3.Distance(feet, c);
                Assert.That(d, Is.InRange(1f, 3f));
            }
        }

        [Test]
        public void FleeDirection_PointsAwayFromFire_NearestWeighsMore()
        {
            var fires = new[] { new Vector3(1f, 0f, 0f), new Vector3(0f, 0f, 5f) };
            Vector3 d = BrushbuddyBrain.FleeDirection(Vector3.zero, fires, 2, Vector3.forward);
            Assert.AreEqual(1f, d.magnitude, 1e-4f);
            Assert.Less(d.x, -0.9f, "se aleja sobre todo del fuego cercano");
            Assert.AreEqual(0f, d.y, 1e-5f);
        }

        [Test]
        public void FleeDirection_NoFires_UsesFlatFallback()
        {
            Vector3 d = BrushbuddyBrain.FleeDirection(Vector3.zero, new Vector3[1], 0, new Vector3(0f, 5f, 2f));
            Assert.AreEqual(Vector3.forward, d);
        }

        [Test]
        public void BehindPlayer_IsOppositeToForward()
        {
            Vector3 p = BrushbuddyBrain.BehindPlayer(new Vector3(10f, 1f, 0f), new Vector3(0f, -0.5f, 2f), 2.5f);
            Assert.AreEqual(new Vector3(10f, 1f, -2.5f).ToString("F3"), p.ToString("F3"));
        }

        [Test]
        public void CrawlAngle_IsBoundedAndTravels()
        {
            for (int i = 0; i < 8; i++)
                Assert.LessOrEqual(Mathf.Abs(BrushbuddyBrain.CrawlAngle(1.3f, i, 12f)), 12f + 1e-4f);
            Assert.AreNotEqual(BrushbuddyBrain.CrawlAngle(0f, 0, 10f), BrushbuddyBrain.CrawlAngle(0f, 3, 10f));
            Assert.AreEqual(0f, BrushbuddyBrain.CrawlAngle(2f, 4, 0f));
        }
    }
}

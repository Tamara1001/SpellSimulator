using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World.Companion;

namespace SpellSimulator.Tests
{
    /// <summary>Reacciones del Brushbuddy (brushbuddy2): susto, festejo, curiosidad y sacudida (curvas de BrushbuddyMotion).</summary>
    public class BrushbuddyReactionsTests
    {
        [Test]
        public void Startle_JumpsUpFast_HoldsThenFades()
        {
            Assert.AreEqual(0f, BrushbuddyMotion.Startle(-0.1f));
            Assert.AreEqual(1f, BrushbuddyMotion.Startle(BrushbuddyMotion.StartleRise), 1e-4f);
            Assert.AreEqual(1f, BrushbuddyMotion.Startle(0.2f));
            float mid = BrushbuddyMotion.Startle(0.7f);
            Assert.Greater(mid, 0f);
            Assert.Less(mid, 1f);
            Assert.AreEqual(0f, BrushbuddyMotion.Startle(BrushbuddyMotion.StartleEnd));
            Assert.Greater(BrushbuddyMotion.StartleHop(0.09f), 0.04f);
            Assert.AreEqual(0f, BrushbuddyMotion.StartleHop(BrushbuddyMotion.StartleHopTime + 0.01f));
        }

        [Test]
        public void Startle_OnlyWhenANewSpellAppearsNear_NotInTheAir()
        {
            Assert.IsTrue(BrushbuddyMotion.ShouldStartle(1, 0, BuddyState.Idle));
            Assert.IsTrue(BrushbuddyMotion.ShouldStartle(2, 1, BuddyState.Follow));
            Assert.IsFalse(BrushbuddyMotion.ShouldStartle(1, 1, BuddyState.Idle), "el mismo hechizo no lo asusta dos veces");
            Assert.IsFalse(BrushbuddyMotion.ShouldStartle(0, 1, BuddyState.Idle));
            Assert.IsFalse(BrushbuddyMotion.ShouldStartle(1, 0, BuddyState.Airborne));
        }

        [Test]
        public void StartleKick_StrongerWhenCloser_ZeroOutside()
        {
            float close = BrushbuddyMotion.StartleKickSpeed(0.1f), edge = BrushbuddyMotion.StartleKickSpeed(BrushbuddyMotion.StartleRange - 0.01f);
            Assert.Greater(close, edge);
            Assert.Greater(edge, 0f);
            Assert.LessOrEqual(close, BrushbuddyMotion.StartleKick);
            Assert.AreEqual(0f, BrushbuddyMotion.StartleKickSpeed(BrushbuddyMotion.StartleRange));
            Assert.AreEqual(BrushbuddyMotion.StartleKick, BrushbuddyMotion.StartleKickSpeed(-1f), 1e-5f);
        }

        [Test]
        public void Cheer_OnlyForLaunchedSpells_NearAndCalm()
        {
            Assert.IsTrue(BrushbuddyMotion.ShouldCheer(true, true, 3f, BuddyState.Idle));
            Assert.IsTrue(BrushbuddyMotion.ShouldCheer(true, true, 9f, BuddyState.Follow));
            Assert.IsFalse(BrushbuddyMotion.ShouldCheer(false, true, 3f, BuddyState.Idle), "sello inválido");
            Assert.IsFalse(BrushbuddyMotion.ShouldCheer(true, false, 3f, BuddyState.Idle), "anillo abierto (preparado)");
            Assert.IsFalse(BrushbuddyMotion.ShouldCheer(true, true, BrushbuddyMotion.CheerRange + 1f, BuddyState.Idle));
            Assert.IsFalse(BrushbuddyMotion.ShouldCheer(true, true, 3f, BuddyState.Flee));
            Assert.IsFalse(BrushbuddyMotion.ShouldCheer(true, true, 3f, BuddyState.Shake));
            Assert.IsFalse(BrushbuddyMotion.ShouldCheer(true, true, 3f, BuddyState.Airborne));
        }

        [Test]
        public void CelebrateHop_TwoHops_HigherThanTheLookHop_GroundBetween()
        {
            float first = 0f, second = 0f;
            for (float t = 0f; t < 0.5f; t += 0.01f) first = Mathf.Max(first, BrushbuddyMotion.CelebrateHop(t));
            for (float t = 0.5f; t < 1.2f; t += 0.01f) second = Mathf.Max(second, BrushbuddyMotion.CelebrateHop(t));
            Assert.Greater(first, BrushbuddyMotion.HopHeight);
            Assert.Greater(second, 0.05f);
            Assert.AreEqual(0f, BrushbuddyMotion.CelebrateHop(BrushbuddyMotion.CelebrateHop1 + BrushbuddyMotion.CelebrateHopTime + 0.05f), "toca el piso entre saltos");
            Assert.AreEqual(0f, BrushbuddyMotion.CelebrateHop(0f));
            Assert.AreEqual(0f, BrushbuddyMotion.CelebrateHop(BrushbuddyMotion.HappyTime));
        }

        [Test]
        public void PlayerStill_AddsUpWhileStill_ResetsWhenMoving()
        {
            float s = 0f;
            for (int i = 0; i < 8; i++) s = BrushbuddyMotion.PlayerStill(s, 0.05f, 0.125f);
            Assert.AreEqual(1f, s, 1e-4f);
            Assert.AreEqual(0f, BrushbuddyMotion.PlayerStill(s, 1.2f, 0.125f));
        }

        [Test]
        public void CuriousWalk_WaitsThenApproachesSlowly_AndStopsClose()
        {
            Assert.AreEqual(0f, BrushbuddyMotion.CuriousWalk(BrushbuddyMotion.CuriousAfter - 0.1f, 2f), "todavía no");
            float v = BrushbuddyMotion.CuriousWalk(BrushbuddyMotion.CuriousAfter + 2f, 2f);
            Assert.AreEqual(BrushbuddyMotion.CuriousSpeed, v, 1e-4f);
            Assert.Less(v, BrushbuddyBrain.FollowSpeed, "más despacio que cuando te sigue");
            Assert.AreEqual(0f, BrushbuddyMotion.CuriousWalk(10f, BrushbuddyMotion.CuriousStop));
            Assert.Less(BrushbuddyMotion.CuriousWalk(10f, BrushbuddyMotion.CuriousStop + 0.1f), v, "frena al llegar");
            Assert.AreEqual(0f, BrushbuddyMotion.CuriousWalk(10f, float.PositiveInfinity));
        }

        [Test]
        public void CuriousTilt_Bounded_AndOffWhenNotCurious()
        {
            Assert.AreEqual(0f, BrushbuddyMotion.CuriousTilt(0.7f, 0f));
            float max = 0f;
            for (float t = 0f; t < 6f; t += 0.05f) max = Mathf.Max(max, Mathf.Abs(BrushbuddyMotion.CuriousTilt(t, 1f)));
            Assert.Greater(max, BrushbuddyMotion.CuriousTiltAngle * 0.9f);
            Assert.LessOrEqual(max, BrushbuddyMotion.CuriousTiltAngle + 1e-4f);
        }

        [Test]
        public void Shake_StartsFast_FadesBeforeTheStateEnds_OnlyTheFrontTurns()
        {
            Assert.AreEqual(1f, BrushbuddyMotion.ShakeEnvelope(BrushbuddyMotion.ShakeRise), 1e-4f);
            Assert.Greater(BrushbuddyMotion.ShakeEnvelope(0.3f), BrushbuddyMotion.ShakeEnvelope(0.9f));
            Assert.AreEqual(0f, BrushbuddyMotion.ShakeEnvelope(BrushbuddyBrain.ShakeTime));
            // brushbuddy-no20: el «no» es de las patitas traseras para adelante; la cola y el lomo (Spine_0 a Spine_5) no giran.
            float tail = 0f, neck = 0f, head = 0f;
            for (float t = 0f; t < 2f; t += 0.005f)
            {
                for (int b = 0; b < BrushbuddyMotion.ShakeFirstBone; b++) tail = Mathf.Max(tail, Mathf.Abs(BrushbuddyMotion.ShakeYaw(t, b, 1f)));
                neck = Mathf.Max(neck, Mathf.Abs(BrushbuddyMotion.ShakeYaw(t, 6, 1f)));
                head = Mathf.Max(head, Mathf.Abs(BrushbuddyMotion.ShakeYaw(t, 7, 1f)));
                Assert.GreaterOrEqual(BrushbuddyMotion.ShakeBob(t, 1f), 0f);
                Assert.LessOrEqual(BrushbuddyMotion.ShakeBob(t, 1f), BrushbuddyMotion.ShakeBobHeight + 1e-5f);
            }
            Assert.AreEqual(0f, tail, "la cola y el lomo se quedan quietos");
            Assert.Greater(neck, 10f, "el cuello gira");
            Assert.Greater(head, 10f, "la cabeza gira");
            Assert.LessOrEqual(neck, BrushbuddyMotion.ShakeAngle + 1e-3f);
            Assert.LessOrEqual(neck + head, 2f * BrushbuddyMotion.ShakeAngle + 1e-3f, "un «no», no una vuelta entera");
            Assert.AreEqual(0f, BrushbuddyMotion.ShakeYaw(0.4f, 3, 0f));
        }
    }
}

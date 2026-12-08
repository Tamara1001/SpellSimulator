using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World.Companion;

namespace SpellSimulator.Tests
{
    /// <summary>Animaciones del Brushbuddy (KI-160): oruga, respiración, mirar alrededor, mirarte, «te vio», alegría y saltito.</summary>
    public class BrushbuddyMotionTests
    {
        [Test]
        public void Caterpillar_TailStaysDown_AndStill_WhenNotMoving()
        {
            Assert.AreEqual(0f, BrushbuddyMotion.CaterpillarPitch(1.3f, 0, 10f));
            for (int i = 0; i < 8; i++) Assert.AreEqual(0f, BrushbuddyMotion.CaterpillarPitch(2f, i, 0f));
        }

        [Test]
        public void Caterpillar_HumpTravelsFromTailToHead()
        {
            // La pendiente más alta (la joroba) avanza hacia la cabeza al crecer la fase.
            int crestA = Crest(0.5f), crestB = Crest(1.4f);
            Assert.Greater(crestB, crestA);
        }

        [Test]
        public void Caterpillar_StaysBounded()
        {
            for (float p = 0f; p < 7f; p += 0.37f)
                for (int i = 0; i < 8; i++)
                {
                    Assert.LessOrEqual(Mathf.Abs(BrushbuddyMotion.CaterpillarPitch(p, i, 9f)), 2f * 9f + 1e-4f);
                    Assert.LessOrEqual(Mathf.Abs(BrushbuddyMotion.CaterpillarSlope(p, i, 9f)), 2f * 9f + 1e-4f);
                }
        }

        private static int Crest(float phase)
        {
            int best = 1;
            for (int i = 1; i < 8; i++)
                if (BrushbuddyMotion.CaterpillarSlope(phase, i, 9f) > BrushbuddyMotion.CaterpillarSlope(phase, best, 9f)) best = i;
            return best;
        }

        [Test]
        public void Breath_OnlyMiddleBones_SmallAndPeriodic()
        {
            Assert.AreEqual(0f, BrushbuddyMotion.Breath(0.8f, 0));
            Assert.AreEqual(0f, BrushbuddyMotion.Breath(0.8f, 7));
            float a = BrushbuddyMotion.Breath(0.8f, 3);
            Assert.AreNotEqual(0f, a);
            Assert.LessOrEqual(Mathf.Abs(a), BrushbuddyMotion.BreathAngle + 1e-5f);
            Assert.AreEqual(a, BrushbuddyMotion.Breath(0.8f + BrushbuddyMotion.BreathPeriod, 3), 1e-3f);
        }

        [Test]
        public void LookAround_HoldsThenTurnsSmoothly_WithinRange()
        {
            float hold = BrushbuddyMotion.LookHold;
            // Sostiene la mirada después del giro.
            Assert.AreEqual(BrushbuddyMotion.LookAroundYaw(hold * 4 + 1f, 7), BrushbuddyMotion.LookAroundYaw(hold * 4 + 2.5f, 7), 1e-4f);
            // Sin saltos: de un cuadro a otro cambia poco.
            float prev = BrushbuddyMotion.LookAroundYaw(0f, 7);
            for (float t = 0.02f; t < 30f; t += 0.02f)
            {
                float y = BrushbuddyMotion.LookAroundYaw(t, 7);
                Assert.LessOrEqual(Mathf.Abs(y), BrushbuddyMotion.LookRange + 1e-3f);
                Assert.Less(Mathf.Abs(y - prev), 6f, $"salto en t={t}");
                prev = y;
            }
            // Mira a los dos lados en un rato, y no es igual para todos.
            float min = 0f, max = 0f; bool differs = false;
            for (int n = 0; n < 30; n++)
            {
                float v = BrushbuddyMotion.LookTarget(n, 7);
                min = Mathf.Min(min, v); max = Mathf.Max(max, v);
                if (!Mathf.Approximately(v, BrushbuddyMotion.LookTarget(n, 8))) differs = true;
            }
            Assert.Less(min, -10f); Assert.Greater(max, 10f); Assert.IsTrue(differs);
        }

        [Test]
        public void LookAngles_FacesTheTarget_AndClamps()
        {
            Vector3 head = new Vector3(0f, 0.1f, 0.5f);
            Vector2 ahead = BrushbuddyMotion.LookAngles(new Vector3(0f, 0.1f, 3f), head);
            Assert.AreEqual(0f, ahead.x, 1e-3f); Assert.AreEqual(0f, ahead.y, 1e-3f);
            Vector2 up = BrushbuddyMotion.LookAngles(new Vector3(0f, 1.7f, 2f), head);
            Assert.Greater(up.y, 20f, "la cara del jugador está arriba: levanta la cabeza");
            Vector2 right = BrushbuddyMotion.LookAngles(new Vector3(2f, 0.1f, 0.5f), head);
            Assert.AreEqual(BrushbuddyMotion.LookYawMax, right.x, 1e-3f);
            Vector2 behind = BrushbuddyMotion.LookAngles(new Vector3(-0.5f, 5f, -3f), head);
            Assert.AreEqual(-BrushbuddyMotion.LookYawMax, behind.x, 1e-3f);
            Assert.AreEqual(BrushbuddyMotion.LookPitchUp, behind.y, 1e-3f);
        }

        [Test]
        public void Notice_RisesFast_HoldsAndFades()
        {
            Assert.AreEqual(0f, BrushbuddyMotion.Notice(-1f));
            Assert.Greater(BrushbuddyMotion.Notice(0.06f), 0.3f);
            Assert.AreEqual(1f, BrushbuddyMotion.Notice(0.25f));
            Assert.Less(BrushbuddyMotion.Notice(0.8f), 0.5f);
            Assert.AreEqual(0f, BrushbuddyMotion.Notice(BrushbuddyMotion.NoticeEnd));
        }

        [Test]
        public void Happy_OnlyWhenIdleLookedAtCloseAndRested()
        {
            Assert.IsTrue(BrushbuddyMotion.ShouldGetHappy(true, true, 2f, 0f));
            Assert.IsFalse(BrushbuddyMotion.ShouldGetHappy(false, true, 2f, 0f), "gateando");
            Assert.IsFalse(BrushbuddyMotion.ShouldGetHappy(true, false, 2f, 0f), "no lo miran");
            Assert.IsFalse(BrushbuddyMotion.ShouldGetHappy(true, true, 4f, 0f), "lejos");
            Assert.IsFalse(BrushbuddyMotion.ShouldGetHappy(true, true, 2f, 1f), "recién se alegró");
        }

        [Test]
        public void Happy_WagsTheTail_AndHopsOnce()
        {
            Assert.AreEqual(0f, BrushbuddyMotion.Happy(-0.1f));
            Assert.AreEqual(1f, BrushbuddyMotion.Happy(BrushbuddyMotion.HappyTime * 0.5f), 1e-4f);
            Assert.AreEqual(0f, BrushbuddyMotion.Happy(BrushbuddyMotion.HappyTime));
            Assert.AreEqual(0f, BrushbuddyMotion.Wag(1f, 5, 1f), "solo la cola");
            Assert.AreEqual(0f, BrushbuddyMotion.Wag(1f, 0, 0f));
            float maxWag = 0f;
            for (float t = 0f; t < 1f; t += 0.01f) maxWag = Mathf.Max(maxWag, Mathf.Abs(BrushbuddyMotion.Wag(t, 0, 1f)));
            Assert.Greater(maxWag, BrushbuddyMotion.WagAngle * 0.8f);

            float top = 0f;
            for (float t = 0f; t < 2f; t += 0.01f)
            {
                float h = BrushbuddyMotion.Hop(t);
                Assert.GreaterOrEqual(h, 0f);
                top = Mathf.Max(top, h);
            }
            Assert.AreEqual(BrushbuddyMotion.HopHeight, top, 0.005f);
            Assert.AreEqual(0f, BrushbuddyMotion.Hop(BrushbuddyMotion.HopStart + BrushbuddyMotion.HopTime + 0.05f));
        }
    }
}

using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World.Companion;

namespace SpellSimulator.Tests
{
    /// <summary>Pose «parado» del Brushbuddy (tanda brushbuddy22): el cuello se para y la cabeza queda mirando al frente.</summary>
    public class BrushbuddyPoseMathTests
    {
        private static float NeckLift(float scale)
        {
            float sum = 0f;
            for (int i = 0; i < BrushbuddyPoseMath.LiftProfile.Length - 1; i++) sum += BrushbuddyPoseMath.LiftProfile[i] * scale;
            return sum;
        }

        [TestCase(1f)]
        [TestCase(1.6f)]   // parado y «te vio» (NoticeLift 0,6)
        public void Parado_ElCuelloSube_LaCabezaQuedaCasiAlFrente(float scale)
        {
            float neck = NeckLift(scale);
            float head = neck + BrushbuddyPoseMath.HeadCounterPitch(neck) + BrushbuddyPoseMath.LiftProfile[BrushbuddyPoseMath.LiftProfile.Length - 1] * scale;
            Assert.GreaterOrEqual(neck, 30f, "el cuerpito se para");
            Assert.Greater(head, 0f, "la cara sigue un poquito para arriba");
            Assert.LessOrEqual(head, 15f, "los ojos no miran al cielo");
        }

        [Test]
        public void Agarrado_LejosDelPiso_NoSeDobla()
        {
            Assert.AreEqual(-1f, BrushbuddyPoseMath.FoldJoint(1.5f, 0.125f, 7));
            Assert.AreEqual(-1f, BrushbuddyPoseMath.FoldJoint(7 * 0.125f, 0.125f, 7), "la cola justo toca: todavía no");
        }

        [Test]
        public void Agarrado_CercaDelPiso_SeDoblaDondeLlega_YEsContinuo()
        {
            Assert.AreEqual(3f, BrushbuddyPoseMath.FoldJoint(4 * 0.125f, 0.125f, 7), 1e-5f, "a 4 huesos del piso, dobla en el hueso 3");
            Assert.AreEqual(7f, BrushbuddyPoseMath.FoldJoint(-0.2f, 0.125f, 7), 1e-5f, "la cabeza en el piso: todo acostado");
            float last = -1f;
            for (float d = 0.9f; d >= 0f; d -= 0.01f)
            {
                float k = Mathf.Max(0f, BrushbuddyPoseMath.FoldJoint(d, 0.125f, 7));
                Assert.GreaterOrEqual(k, last - 1e-5f, "baja la mano: se acuesta más");
                Assert.LessOrEqual(k - Mathf.Max(0f, last), 0.09f, "sin saltos");
                last = k;
            }
        }

        [Test]
        public void MirarArriba_TieneTope() => Assert.LessOrEqual(BrushbuddyPoseMath.LookPitchMax, 20f);

        [Test]
        public void Tendido_NoCompensaNada() => Assert.AreEqual(0f, BrushbuddyPoseMath.HeadCounterPitch(0f), 1e-6f);

        [Test]
        public void StandWeight_DeCaminarAParado_Suave()
        {
            Assert.AreEqual(0f, BrushbuddyPoseMath.StandWeight(0f), 1e-6f);
            Assert.AreEqual(0f, BrushbuddyPoseMath.StandWeight(BrushbuddyPoseMath.WalkLift), 1e-6f);
            Assert.AreEqual(1f, BrushbuddyPoseMath.StandWeight(1f), 1e-6f);
            float last = 0f;
            for (int i = 1; i <= 20; i++)
            {
                float w = BrushbuddyPoseMath.StandWeight(BrushbuddyPoseMath.WalkLift + (1f - BrushbuddyPoseMath.WalkLift) * i / 20f);
                Assert.GreaterOrEqual(w, last);
                last = w;
            }
        }
    }
}

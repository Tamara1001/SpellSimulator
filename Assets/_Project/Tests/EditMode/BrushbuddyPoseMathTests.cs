using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World.Companion;

namespace SpellSimulator.Tests
{
    /// <summary>Pose del Brushbuddy: siempre erguido (brushbuddy23) y «parado» (brushbuddy22): el cuerpito se para y la cara sigue al frente.</summary>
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
            Assert.GreaterOrEqual(neck, 15f, "el cuerpito se para");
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
        public void EnCuatroPatas_SoloElCuello_YLaCabezaQuedaVertical()
        {
            float sum = 0f;
            for (int i = 0; i < BrushbuddyPoseMath.ErectQuad.Length; i++)
            {
                sum += BrushbuddyPoseMath.ErectQuad[i];
                if (i < BrushbuddyPoseMath.RearLegBone) Assert.AreEqual(0f, BrushbuddyPoseMath.ErectQuad[i], "el tronco y las traseras quedan en el piso");
            }
            Assert.LessOrEqual(BrushbuddyPoseMath.ErectQuad[BrushbuddyPoseMath.RearLegBone], 0f,
                "Spine_5 no sube: la panza donde se pegan las delanteras queda abajo");
            Assert.AreEqual(BrushbuddyPoseMath.ErectAngle, sum, 1e-4f);
        }

        [Test]
        public void EnDosPatas_SeParaSobreLasTraseras_YLaCabezaQuedaVertical()
        {
            float sum = 0f;
            for (int i = 0; i < BrushbuddyPoseMath.ErectBiped.Length; i++)
            {
                sum += BrushbuddyPoseMath.ErectBiped[i];
                if (i < BrushbuddyPoseMath.RearLegBone) Assert.AreEqual(0f, BrushbuddyPoseMath.ErectBiped[i], "la cola y las traseras quedan en el piso");
            }
            Assert.AreEqual(BrushbuddyPoseMath.ErectAngle, sum, 1e-4f);
            for (float w = 0f; w <= 1f; w += 0.25f)
            {
                float s = 0f;
                for (int i = 0; i < 8; i++) s += BrushbuddyPoseMath.Erect(i, w);
                Assert.AreEqual(BrushbuddyPoseMath.ErectAngle, s, 1e-3f, "en la transición la cabeza sigue vertical");
            }
        }

        [Test]
        public void PatitasDelanteras_PlantadasEnCuatroPatas_BracitosEnDos()
        {
            Assert.AreEqual(1f, BrushbuddyPoseMath.FrontLegsPlanted(0f, 0f, false), 1e-6f, "en 4 patas, en el piso");
            Assert.AreEqual(0f, BrushbuddyPoseMath.FrontLegsPlanted(1f, 0f, false), 1e-6f, "en 2 patas, bracitos");
            Assert.AreEqual(0f, BrushbuddyPoseMath.FrontLegsPlanted(0f, 1f, false), 1e-6f, "agarrado, cuelgan");
            Assert.AreEqual(0f, BrushbuddyPoseMath.FrontLegsPlanted(0f, 0f, true), 1e-6f, "en el aire, sueltas");
            Assert.AreEqual(0.5f, BrushbuddyPoseMath.FrontLegsPlanted(0.5f, 0f, false), 1e-6f, "transición continua");
        }

        [Test]
        public void PesosDeLaPiel_ComoElSkinDelModelo()
        {
            var w = new float[8];
            BrushbuddyPoseMath.SkinWeights(6.1f, w);   // patitas delanteras: 17,5 cm de la punta
            float sum = 0f; foreach (float x in w) sum += x;
            Assert.AreEqual(1f, sum, 1e-5f, "suman 1");
            Assert.Greater(w[6], w[7], "más en Spine_6, de donde cuelgan");
            Assert.Greater(w[7], w[5], "y después la cabeza, que está más cerca que Spine_5");
            Assert.AreEqual(0f, w[3], 1e-6f, "más de dos huesos lejos, nada");
            BrushbuddyPoseMath.SkinWeights(3f, w);
            Assert.AreEqual(4f / 6f, w[3], 1e-5f, "en el centro de un hueso, 2/3 de ese hueso");
            Assert.AreEqual(1f / 6f, w[2], 1e-5f);
            BrushbuddyPoseMath.SkinWeights(-3f, w);
            Assert.Greater(w[0], 0.7f, "antes de la cola, la cola");
        }

        [Test]
        public void CayendoORodando_VaRecto_AgarradoNo()
        {
            Assert.IsTrue(BrushbuddyPoseMath.Tumbling(BuddyState.Airborne, false), "lo soltaron o lo tiró el viento: recto");
            Assert.IsFalse(BrushbuddyPoseMath.Tumbling(BuddyState.Airborne, true), "agarrado cuelga de la mano");
            Assert.IsFalse(BrushbuddyPoseMath.Tumbling(BuddyState.Idle, false));
            Assert.IsFalse(BrushbuddyPoseMath.Tumbling(BuddyState.Flee, false));
            Assert.AreEqual(0f, BrushbuddyPoseMath.TumbleKeep(1f), 1e-6f, "rodando no queda nada de la pose: el cuerpo estirado");
            Assert.AreEqual(1f, BrushbuddyPoseMath.TumbleKeep(0f), 1e-6f, "en el piso, la pose entera");
            Assert.AreEqual(0.5f, BrushbuddyPoseMath.TumbleKeep(0.5f), 1e-6f, "transición continua");
            Assert.Greater(BrushbuddyPoseMath.TumbleBlend * 0.25f, 1f, "en un cuarto de segundo ya está recto (antes de tocar el piso)");
        }

        [Test]
        public void ADosPatas_ARatos_NoSiempreNiNunca()
        {
            int on = 0, n = 400;
            for (int k = 0; k < n; k++) if (BrushbuddyPoseMath.BipedBout(k * BrushbuddyPoseMath.BoutSeconds + 0.5f, 12345)) on++;
            Assert.Greater(on, n * 0.2f);
            Assert.Less(on, n * 0.5f);
            Assert.AreEqual(BrushbuddyPoseMath.BipedBout(3.1f, 7), BrushbuddyPoseMath.BipedBout(3.9f, 7), "dentro de un tramo no cambia");
        }

        [Test]
        public void GiroDeLaCabeza_ErguidaEsSobreSuEjeLargo()
        {
            Vector3 up = Vector3.up, fwd = Vector3.forward;
            Assert.Greater(Vector3.Dot(BrushbuddyPoseMath.TwistAxis(up, fwd, 0f), up), 0.999f, "acostada: sobre su arriba");
            Assert.Greater(Vector3.Dot(BrushbuddyPoseMath.TwistAxis(up, fwd, 90f), fwd), 0.999f, "erguida: sobre su eje largo (vertical)");
            Assert.Greater(Vector3.Dot(BrushbuddyPoseMath.TiltAxis(up, fwd, 90f), Vector3.down), 0.999f, "erguida: se ladea sobre lo que mira la cara");
            // Para cualquier cabeceo, el eje es el vertical del mundo visto desde el hueso: el «no» gira en el plano del piso.
            foreach (float p in new[] { 0f, 30f, 50f, 90f, 108f })
            {
                Quaternion pitched = Quaternion.AngleAxis(-p, Vector3.right);
                Assert.Greater(Vector3.Dot(pitched * BrushbuddyPoseMath.TwistAxis(up, fwd, p), Vector3.up), 0.999f, "cabeceo " + p);
            }
        }
    }
}

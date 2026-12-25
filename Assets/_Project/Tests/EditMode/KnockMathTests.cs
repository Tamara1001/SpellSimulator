using NUnit.Framework;
using SpellSimulator.Net;
using SpellSimulator.Player;
using UnityEngine;

namespace SpellSimulator.Tests
{
    /// <summary>fisica31: los empujones se sienten (el freno del movimiento ya no se los come) y agarrar del brazo.</summary>
    public class KnockMathTests
    {
        // Números de PlayerMovement: PC (fuerza 40, freno 0,175, caminar 4,2) y VR (14, 0,45, 2,6). Piso con roce solo en PC.
        private static float Travel(Vector3 push, bool vr, bool knock, out float peak)
        {
            float force = vr ? 14f : 40f, brake = vr ? 0.45f : 0.175f, cap = vr ? 2.6f : 4.2f, rub = vr ? 0f : 9f;
            const float dt = 0.02f;
            Vector3 v = knock ? KnockMath.Raise(Vector3.zero, KnockMath.Shape(push, vr)) : push;
            float total = knock ? KnockMath.Seconds(KnockMath.Shape(push, vr).magnitude) : 0f, left = total, x = 0f, y = 0f;
            peak = 0f;
            for (int i = 0; i < 300; i++)
            {
                bool ground = y <= 0.02f && v.y <= 0.01f;
                float grip = KnockMath.Grip(left, total);
                left = KnockMath.Step(left, ground, dt);
                if (ground && grip >= 1f && v.z < GroundHoldMath.StopSpeed) break;
                if (left <= 0f) v.z = Mathf.Min(v.z, cap);
                v.z -= v.z * force * brake * grip * dt;
                if (ground) v.z = Mathf.Max(0f, v.z - rub * dt);
                v.y -= 15f * dt;
                x += v.z * dt;
                y = Mathf.Max(0f, y + v.y * dt);
                if (y <= 0f) v.y = Mathf.Max(0f, v.y);
                peak = Mathf.Max(peak, y);
            }
            return x;
        }

        [Test]
        public void ElManotazoFuerte_CorreAlOtroMasDeUnMetro()
        {
            Vector3 push = PlayerContactMath.SlapPush(Vector3.forward * 6f);
            Assert.Less(Travel(push.normalized * 3.2f, false, false, out _), 0.4f, "como era antes: 34 cm");
            Assert.Greater(Travel(push, false, true, out float up), 1.5f, "PC");
            Assert.Greater(up, 0.05f, "despega los pies");
            Assert.That(Travel(push, true, true, out _), Is.InRange(1f, 3.5f), "VR: se siente sin salir disparado");
        }

        [Test]
        public void UnLibroMueve_YUnaRocaHaceVolar()
        {
            float book = Travel(PlayerContactMath.ObjectPush(Vector3.forward * 10f, 1f), false, true, out _);
            float rock = Travel(PlayerContactMath.ObjectPush(Vector3.forward * 12f, 30f), false, true, out float up);
            Assert.Greater(book, 0.15f);
            Assert.Greater(rock, 2.5f);
            Assert.Greater(up, 0.3f);
        }

        [Test]
        public void Forma_TopesRocesYNumerosRotos()
        {
            Assert.AreEqual(Vector3.zero, KnockMath.Shape(Vector3.forward * 0.2f, false), "rozarse no empuja");
            Assert.AreEqual(Vector3.zero, KnockMath.Shape(new Vector3(float.NaN, 0f, 0f), false));
            Vector3 huge = KnockMath.Shape(new Vector3(50f, 50f, 0f), true);
            Assert.LessOrEqual(huge.x, KnockMath.MaxFlatVr + 1e-3f);
            Assert.LessOrEqual(huge.y, KnockMath.MaxUpVr + 1e-3f);
        }

        [Test]
        public void Elevar_NoSumaDosVecesElMismoGolpe()
        {
            Vector3 once = KnockMath.Raise(Vector3.zero, new Vector3(0f, 1f, 3f));
            Assert.AreEqual(once, KnockMath.Raise(once, new Vector3(0f, 1f, 3f)));
            Assert.AreEqual(5f, KnockMath.Raise(Vector3.forward * 5f, Vector3.forward * 3f).z, 1e-4f, "no frena a quien ya va más rápido");
        }

        [Test]
        public void ElControlVuelve_YEnElAireTardaMas()
        {
            Assert.AreEqual(KnockMath.MinGrip, KnockMath.Grip(1f, 1f), 1e-4f);
            Assert.AreEqual(1f, KnockMath.Grip(0f, 1f));
            Assert.Less(KnockMath.Step(1f, true, 0.1f), KnockMath.Step(1f, false, 0.1f));
        }

        [Test]
        public void Brazo_ArrastraSoloPasadoElLargoYSeCorta()
        {
            Vector3 shoulder = new Vector3(0f, 1.4f, 0f);
            Assert.AreEqual(Vector3.zero, ArmGrabMath.Tow(shoulder, shoulder + Vector3.forward * 0.5f, false), "el brazo alcanza: no arrastra");
            Vector3 tow = ArmGrabMath.Tow(shoulder, shoulder + new Vector3(0f, -0.3f, 1.1f), false);
            Assert.Greater(tow.z, 1f);
            Assert.AreEqual(0f, tow.y, "no levanta");
            Assert.LessOrEqual(ArmGrabMath.Tow(shoulder, shoulder + Vector3.forward * 9f, true).magnitude, ArmGrabMath.TowMaxVr + 1e-3f);
            Assert.IsFalse(ArmGrabMath.Plausible(Vector3.zero, Vector3.forward * 9f, Vector3.forward * 9f), "lejos");
            Assert.IsFalse(ArmGrabMath.Plausible(Vector3.zero, Vector3.forward, new Vector3(float.NaN, 0f, 0f)), "números rotos");
            Assert.AreEqual(0.2f, ArmGrabMath.SegmentDistance(new Vector3(0.5f, 0.2f, 0f), Vector3.zero, Vector3.right), 1e-4f);
            Assert.AreEqual(0.1f, ArmGrabMath.SegmentDistance(new Vector3(1.1f, 0f, 0f), Vector3.zero, Vector3.right), 1e-4f);
        }

        [Test]
        public void PesoDelBrazo_EntraYSaleSuave()
        {
            Assert.AreEqual(0f, ArmReach.WeightAt(5f, -10f, -10f));
            Assert.Greater(ArmReach.WeightAt(1f, 1f, 1.5f), 0f, "el primer cuadro ya cuenta");
            Assert.AreEqual(1f, ArmReach.WeightAt(1.2f, 1f, 1.5f), 1e-4f);
            Assert.That(ArmReach.WeightAt(1.5f + ArmReach.EaseOut * 0.5f, 1f, 1.5f), Is.InRange(0.4f, 0.6f));
            Assert.AreEqual(0f, ArmReach.WeightAt(2f, 1f, 1.5f));
        }

        [Test]
        public void PuntosDeBrazoPorRed_IdaYVuelta()
        {
            NetArmReach r = default;
            r.Set(true, new Vector3(0.25f, -0.1f, 0.6f));
            Assert.IsTrue(r.TryGet(true, out Vector3 p));
            Assert.AreEqual(0.6f, p.z, 1e-3f);
            Assert.IsFalse(r.TryGet(false, out _));
            Assert.IsFalse(r.Equals(default));
        }

        [Test]
        public void ManoDePc_SubeAlAgarrarYSeGuarda()
        {
            Assert.AreEqual(1f, PcArmsMath.StepShown(0f, true, 0f), "sin tiempo va directo");
            Assert.AreEqual(1f, PcArmsMath.StepShown(0f, true, PcArmsMath.ShowSeconds), 1e-3f);
            Assert.AreEqual(0.5f, PcArmsMath.StepShown(1f, false, PcArmsMath.HideSeconds * 0.5f), 1e-3f);
        }
    }
}

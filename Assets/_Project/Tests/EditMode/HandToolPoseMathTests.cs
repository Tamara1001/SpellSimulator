using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>manos-pc: manos de PC ancladas al cuerpo (inercia, inclinación parcial, idle) y herramienta puesta según su pose.</summary>
    public class HandToolPoseMathTests
    {
        [Test]
        public void Cuerpo_SigueSoloUnaParteDeLaInclinacion()
        {
            Assert.AreEqual(0f, HandToolPoseMath.BodyPitch(0f), 1e-4f);
            Assert.AreEqual(20f * HandToolPoseMath.PitchFollow, HandToolPoseMath.BodyPitch(20f), 1e-3f, "abajo: sigue una fracción");
            Assert.AreEqual(HandToolPoseMath.MaxBodyPitchDown, HandToolPoseMath.BodyPitch(85f), 1e-3f, "abajo: con tope");
            // Unity da el euler de mirar arriba como 300 (= -60).
            Assert.AreEqual(-HandToolPoseMath.MaxBodyPitchUp, HandToolPoseMath.BodyPitch(300f), 1e-3f, "arriba: con tope");
        }

        [Test]
        public void MirarArriba_ManoFueraDeVista_MirarAbajo_Adentro()
        {
            // Mano de reposo (como PcRestRight) en el marco del cuerpo; la cámara ve ±30° en vertical (fov 60).
            Vector3 rest = new Vector3(0.22f, -0.22f, 0.46f);
            Assert.Greater(AngleBelowView(rest, -60f), 30f, "mirando arriba la mano queda debajo de la vista");
            Assert.Less(Mathf.Abs(AngleBelowView(rest, 60f)), 25f, "mirando abajo la mano entra en la vista");
            Assert.Less(Mathf.Abs(AngleBelowView(rest, 0f)), 30f, "al frente se ve");
        }

        private static float AngleBelowView(Vector3 handInBody, float cameraPitch)
        {
            Quaternion body = HandToolPoseMath.BodyFrame(0f, HandToolPoseMath.BodyPitch(cameraPitch));
            Vector3 hand = body * handInBody;
            Vector3 camLocal = Quaternion.Inverse(Quaternion.Euler(cameraPitch, 0f, 0f)) * hand;
            return Mathf.Atan2(-camLocal.y, camLocal.z) * Mathf.Rad2Deg;
        }

        [Test]
        public void Giro_ConInercia_PeroConTope()
        {
            float vel = 0f;
            float yaw = HandToolPoseMath.LagAngle(0f, 10f, ref vel, HandToolPoseMath.YawLagTime, HandToolPoseMath.MaxYawLag, 1f / 60f);
            Assert.Greater(yaw, 0f, "empieza a seguir");
            Assert.Less(yaw, 10f, "con retraso");
            vel = 0f;
            yaw = HandToolPoseMath.LagAngle(0f, 90f, ref vel, HandToolPoseMath.YawLagTime, HandToolPoseMath.MaxYawLag, 1f / 60f);
            Assert.LessOrEqual(Mathf.DeltaAngle(yaw, 90f), HandToolPoseMath.MaxYawLag + 1e-3f, "nunca queda más atrás que el tope");
            float y = 0f; vel = 0f;
            for (int i = 0; i < 120; i++) y = HandToolPoseMath.LagAngle(y, 45f, ref vel, HandToolPoseMath.YawLagTime, HandToolPoseMath.MaxYawLag, 1f / 60f);
            Assert.AreEqual(45f, y, 0.1f, "termina alcanzando");
            vel = 3f;
            Assert.AreEqual(45f, HandToolPoseMath.LagAngle(0f, 45f, ref vel, 0.1f, 18f, 0f), 1e-4f, "dt 0 (harness): sin retraso");
        }

        [Test]
        public void Idle_EsSutil()
        {
            for (float t = 0f; t < 10f; t += 0.37f)
            {
                Assert.Less(HandToolPoseMath.Idle(t, 1f).magnitude, 0.006f, "menos de 6 mm");
                float c = HandToolPoseMath.IdleCurl(0.3f, t, 2);
                Assert.That(c, Is.InRange(0.24f - 1e-4f, 0.36f + 1e-4f));
            }
            Assert.AreNotEqual(HandToolPoseMath.IdleCurl(0.3f, 1f, 0), HandToolPoseMath.IdleCurl(0.3f, 1f, 3), "cada dedo a su ritmo");
            Assert.AreEqual(Vector3.zero, HandToolPoseMath.Idle(3f, 1f, 0f));
        }

        [Test]
        public void Herramienta_IdaYVueltaAlMarcoDeLaMano()
        {
            Vector3 wristPos = new Vector3(1f, 2f, 3f);
            Quaternion wristRot = Quaternion.Euler(20f, 130f, -40f);
            Vector3 local = new Vector3(0.01f, 0.03f, 0.09f);
            Quaternion localRot = Quaternion.Euler(-60f, 10f, 5f);
            HandToolPoseMath.ToWorld(wristPos, wristRot, local, localRot, out Vector3 wp, out Quaternion wr);
            HandToolPoseMath.ToLocal(wristPos, wristRot, wp, wr, out Vector3 back, out Quaternion backRot);
            Assert.Less(Vector3.Distance(local, back), 1e-5f);
            Assert.Less(Quaternion.Angle(localRot, backRot), 0.01f);
            Assert.AreEqual(local.magnitude, Vector3.Distance(wristPos, wp), 1e-5f, "sin escala");
        }

        [Test]
        public void Espejo_DeLaManoIzquierda()
        {
            Vector3 p = new Vector3(0.02f, 0.03f, 0.08f);
            Quaternion r = Quaternion.Euler(-50f, 20f, 10f);
            Vector3 pm = p; Quaternion rm = r;
            HandToolPoseMath.Mirror(ref pm, ref rm);
            Assert.AreEqual(-p.x, pm.x, 1e-6f);
            Assert.AreEqual(p.y, pm.y, 1e-6f);
            // Un eje reflejado: la punta (Z de la herramienta) se refleja en X.
            Vector3 tip = r * Vector3.forward, tipM = rm * Vector3.forward;
            Assert.AreEqual(-tip.x, tipM.x, 1e-5f);
            Assert.AreEqual(tip.y, tipM.y, 1e-5f);
            Assert.AreEqual(tip.z, tipM.z, 1e-5f);
            HandToolPoseMath.Mirror(ref pm, ref rm);
            Assert.Less(Quaternion.Angle(r, rm), 0.01f, "dos espejos = original");
        }
    }
}

using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>agarre17: el gatillo como unico boton de agarrar (con histeresis) y el rayo desde la pose de apuntado.</summary>
    public class VrGrabInputTests
    {
        [Test]
        public void Gatillo_AgarraAlPasarElMedio_Y_SueltaRecienAlAflojarBastante()
        {
            var s = new GrabTriggerMath.State();
            s.Step(0.4f);
            Assert.IsFalse(s.Held, "a medio apretar todavia no agarra");
            s.Step(0.6f);
            Assert.IsTrue(s.Held && s.Down, "agarra al pasar el umbral");
            s.Step(0.45f);
            Assert.IsTrue(s.Held && !s.Down && !s.Up, "aflojar un poco no suelta (antes soltaba en el mismo 0,5)");
            s.Step(0.2f);
            Assert.IsTrue(!s.Held && s.Up, "suelta al aflojar de verdad");
            s.Step(0.2f);
            Assert.IsFalse(s.Up, "el soltar dura un cuadro");
        }

        [Test]
        public void Gatillo_TemblandoEnElUmbral_NoSueltaYAgarra()
        {
            var s = new GrabTriggerMath.State();
            int downs = 0, ups = 0;
            float[] values = { 0.51f, 0.49f, 0.52f, 0.48f, 0.5f, 0.53f, 0.47f };
            foreach (float v in values)
            {
                s.Step(v);
                if (s.Down) downs++;
                if (s.Up) ups++;
            }
            Assert.AreEqual(1, downs);
            Assert.AreEqual(0, ups);
        }

        [Test]
        public void BotonDigital_ManosRastreadas()
        {
            var s = new GrabTriggerMath.State();
            s.Set(true);
            Assert.IsTrue(s.Down && s.Held);
            s.Set(false);
            Assert.IsTrue(s.Up && !s.Held);
        }

        [Test]
        public void PoseDeApuntado_RelativaAlAgarre_SigueAlMando()
        {
            // Pose de agarre y de apuntado en el espacio de seguimiento, con la de apuntado 5 cm adelante y 40° hacia abajo.
            Vector3 gripPos = new Vector3(0.2f, 1.1f, 0.3f);
            Quaternion gripRot = Quaternion.Euler(-35f, 20f, 5f);
            Vector3 aimPos = gripPos + gripRot * new Vector3(0f, 0.01f, 0.05f);
            Quaternion aimRot = gripRot * Quaternion.Euler(40f, 0f, 0f);
            AimPoseMath.Relative(gripPos, gripRot, aimPos, aimRot, out Vector3 local, out Quaternion localRot);

            // El mando en el mundo, en otra pose: el rayo sale del mismo punto del mando y apunta igual respecto de el.
            Vector3 handPos = new Vector3(5f, 0.9f, -2f);
            Quaternion handRot = Quaternion.Euler(10f, -70f, 0f);
            Ray ray = AimPoseMath.WorldRay(handPos, handRot, local, localRot);
            Assert.Less(Vector3.Distance(ray.origin, handPos + handRot * new Vector3(0f, 0.01f, 0.05f)), 1e-4f);
            Vector3 expected = handRot * Quaternion.Euler(40f, 0f, 0f) * Vector3.forward;
            Assert.Greater(Vector3.Dot(ray.direction, expected), 0.9999f);
        }

        [Test]
        public void ManoVacia_ElGatilloCierraElPunoDeFormaAnalogica()
        {
            Assert.AreEqual(0f, GrabTriggerMath.FistCurl(0f), "suelto: mano abierta");
            Assert.AreEqual(0f, GrabTriggerMath.FistCurl(0.03f), "el dedo apoyado no la mueve");
            float half = GrabTriggerMath.FistCurl(0.5f);
            Assert.Greater(half, 0.4f);
            Assert.Less(half, 0.6f, "a medio gatillo, medio puño");
            Assert.Less(GrabTriggerMath.FistCurl(0.3f), half, "crece con el gatillo");
            Assert.AreEqual(1f, GrabTriggerMath.FistCurl(0.95f), "al fondo: puño cerrado");
            Assert.AreEqual(1f, GrabTriggerMath.FistCurl(1f));
        }

        [Test]
        public void PoseDeApuntado_CuaternionVacio_NoSeUsa()
        {
            Assert.IsFalse(AimPoseMath.IsUsable(new Quaternion(0f, 0f, 0f, 0f)));
            Assert.IsTrue(AimPoseMath.IsUsable(Quaternion.identity));
        }
    }
}

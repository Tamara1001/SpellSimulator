using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    public class HeldPoseMathTests
    {
        [Test]
        public void HojaAcostada_QuedaDePieMirandoALaCabeza()
        {
            // Hoja modelada en XY (normal +Z), acostada boca arriba.
            Quaternion lying = Quaternion.Euler(-90f, 0f, 0f);
            Vector3 toHead = new Vector3(0f, 0.3f, -1f);
            Quaternion r = HeldPoseMath.FaceToward(lying, Vector3.forward, toHead, Vector3.up);
            Assert.Greater(Vector3.Dot(r * Vector3.forward, toHead.normalized), 0.999f, "la cara mira a la cabeza");
            Vector3 top = r * Vector3.up;
            Assert.Greater(top.y, 0.9f, "el borde de arriba queda arriba");
            Assert.AreEqual(0f, top.x, 1e-3f, "sin girar de costado");
        }

        [Test]
        public void HojaModeladaEnXZ_UsaSuZComoArriba()
        {
            Quaternion r = HeldPoseMath.FaceToward(Quaternion.identity, Vector3.up, Vector3.back, Vector3.up);
            Assert.Greater(Vector3.Dot(r * Vector3.up, Vector3.back), 0.999f);
            Assert.Greater((r * Vector3.forward).y, 0.99f);
        }

        [Test]
        public void HojaDeCabeza_SeEndereza()
        {
            Quaternion upsideDown = Quaternion.Euler(0f, 180f, 180f);
            Quaternion r = HeldPoseMath.FaceToward(upsideDown, Vector3.forward, Vector3.back, Vector3.up);
            Assert.Greater((r * Vector3.up).y, 0.999f);
            Assert.Greater(Vector3.Dot(r * Vector3.forward, Vector3.back), 0.999f);
        }

        [Test]
        public void CentroDelBordeDeAbajo_QuedaSobreLaMano()
        {
            Vector3 hand = new Vector3(1f, 1.2f, 0.5f);
            Vector3 c = HeldPoseMath.BottomGripCenter(hand, Vector3.up, 0.2f);
            Assert.AreEqual(1.2f + 0.2f + HeldPoseMath.GripMargin, c.y, 1e-5f);
            Assert.AreEqual(hand.x, c.x, 1e-5f);
            Assert.AreEqual(hand.z, c.z, 1e-5f);
            Assert.AreEqual(hand.y + HeldPoseMath.GripMargin, HeldPoseMath.BottomGripCenter(hand, Vector3.up, -1f).y, 1e-5f);
        }
    }
}

using System.IO;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Trailer;

namespace SpellSimulator.Tests
{
    public class VrTakeTests
    {
        private static VrInputFrame Frame(float t) => new VrInputFrame
        {
            t = t, headPos = new Vector3(0f, 1.6f, t), headRot = Quaternion.Euler(0f, 30f, 0f), anyController = true, anyHand = true,
            hasSpace = true, spacePos = new Vector3(t, 5f, 2f), spaceYaw = 45f,
            left = new VrControllerFrame { grip = 0.5f, buttons = 17, localRot = Quaternion.identity },
            right = new VrControllerFrame { trigger = 1f, stickX = -1f, devicePos = Vector3.one },
            leftHand = new VrHandFrame { joints = new Vector3[0] },
            rightHand = new VrHandFrame { tracked = true, joints = new[] { Vector3.up, Vector3.right } },
        };

        private static byte[] Write()
        {
            var ms = new MemoryStream();
            var w = new BinaryWriter(ms);
            VrTake.WriteHeader(w, new[] { 1, 0, 6 });
            VrTake.WriteFrame(w, Frame(0f));
            VrTake.WriteGrab(w, new VrTakeGrab { t = 0.5f, path = "Torre/Roca", position = Vector3.one, rotation = Quaternion.identity });
            VrTake.WriteFrame(w, Frame(1f));
            VrTake.WriteMark(w, 1f);
            VrTake.WriteFrame(w, Frame(2f));
            w.Flush();
            return ms.ToArray();
        }

        [Test]
        public void IdaYVueltaConservaTodo()
        {
            VrInputRecording take = VrTake.Load(new MemoryStream(Write()));
            Assert.AreEqual(3, take.frames.Count);
            CollectionAssert.AreEqual(new[] { 1, 0, 6 }, take.look);
            VrInputFrame f = take.frames[1];
            Assert.AreEqual(17, f.left.buttons);
            Assert.AreEqual(-1f, f.right.stickX);
            Assert.AreEqual(Vector3.right, f.rightHand.joints[1]);
            Assert.IsFalse(f.leftHand.tracked);
            Assert.IsTrue(f.anyHand && f.anyController && f.hasSpace);
            Assert.AreEqual(45f, f.spaceYaw);
            Assert.AreEqual("Torre/Roca", take.grabs[0].path);
            Assert.AreEqual(1f, take.marks[0]);
        }

        [Test]
        public void ArchivoCortadoDevuelveLoGuardado()
        {
            byte[] all = Write();
            var cut = new byte[all.Length - 20];
            System.Array.Copy(all, cut, cut.Length);
            VrInputRecording take = VrTake.Load(new MemoryStream(cut));
            Assert.AreEqual(2, take.frames.Count);
            Assert.AreEqual(1, take.grabs.Count);
        }

        [Test]
        public void TramoEmpiezaEnCero()
        {
            VrInputRecording take = VrTake.Slice(VrTake.Load(new MemoryStream(Write())), 0.4f, 1f);
            Assert.AreEqual(1, take.frames.Count);
            Assert.AreEqual(0.6f, take.frames[0].t, 1e-4f);
            Assert.AreEqual(0.1f, take.grabs[0].t, 1e-4f);
            Assert.AreEqual(0.6f, take.marks[0], 1e-4f);
        }

        [Test]
        public void CorreccionDejaElEspacioDondeEstaba()
        {
            // el espacio de rastreo está corrido 1 m a la derecha del cuerpo
            var body = new Vector3(3f, 1f, 4f);
            var space = body + Vector3.right;
            VrTake.Correction(body, 0f, space, 0f, new Vector3(10f, 2f, 0f), 90f, out Vector3 pos, out float yaw);
            Assert.AreEqual(90f, yaw, 1e-3f);
            Vector3 newSpace = pos + Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            Assert.Less((newSpace - new Vector3(10f, 2f, 0f)).magnitude, 1e-3f);
        }
    }
}

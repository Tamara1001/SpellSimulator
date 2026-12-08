using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Net;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>Pose del Brushbuddy y pose del cuerpo de VR en red (multiplayer4).</summary>
    public class NetPosesTests
    {
        [Test]
        public void Brushbuddy_IdaYVuelta()
        {
            Quaternion rot = Quaternion.Euler(10f, 135f, -20f);
            NetBuddyPose p = NetBuddyPose.Encode(new Vector3(1.5f, 2f, -3f), rot, 4, 1.2f, 3.4f, true, 7, 250);
            Assert.IsTrue(p.Valid);
            Assert.IsTrue(p.Looking);
            Assert.AreEqual(new Vector3(1.5f, 2f, -3f), p.Position);
            Assert.Less(Quaternion.Angle(rot, p.Rotation), 0.5f);
            Assert.AreEqual(4, p.State);
            Assert.AreEqual(1.2f, p.GroundSpeed, NetBuddyPose.SpeedStep);
            Assert.AreEqual(3.4f, p.StillTime, NetBuddyPose.StillStep);
            Assert.AreEqual(7, p.Celebrations);
            Assert.AreEqual(250, p.Startles);
            Assert.IsFalse(default(NetBuddyPose).Valid, "el valor por defecto es «no tiene gusano»");
            Assert.AreEqual(255, NetBuddyPose.PackUnit(99f, NetBuddyPose.SpeedStep), "con tope");
        }

        [Test]
        public void Brushbuddy_ContadoresQueDanLaVuelta()
        {
            Assert.AreEqual(0, NetBuddyPose.CounterDelta(5, 5));
            Assert.AreEqual(2, NetBuddyPose.CounterDelta(5, 7));
            Assert.AreEqual(3, NetBuddyPose.CounterDelta(254, 1), "dio la vuelta");
        }

        [Test]
        public void Cuerpo_IdaYVuelta()
        {
            var pose = new BodyPose
            {
                PelvisLocal = new Vector3(0.05f, -0.3f, 0.1f),
                PelvisLocalRot = Quaternion.Euler(0f, 40f, 5f),
                SpineLocalRot = Quaternion.Euler(-10f, 50f, 0f),
                ChestLocalRot = Quaternion.Euler(15f, 60f, 0f),
                Valid = true,
            };
            BodyPose back = NetBodyPose.Encode(pose).Decode();
            Assert.IsTrue(back.Valid);
            Assert.AreEqual(0f, Vector3.Distance(pose.PelvisLocal, back.PelvisLocal), 0.001f);
            Assert.Less(Quaternion.Angle(pose.PelvisLocalRot, back.PelvisLocalRot), 0.5f);
            Assert.Less(Quaternion.Angle(pose.SpineLocalRot, back.SpineLocalRot), 0.5f);
            Assert.Less(Quaternion.Angle(pose.ChestLocalRot, back.ChestLocalRot), 0.5f);
        }

        [Test]
        public void Cuerpo_InvalidaNoViaja()
        {
            Assert.AreEqual(0, NetBodyPose.Encode(default).Valid);
            Assert.IsFalse(default(NetBodyPose).Decode().Valid);
        }

        [Test]
        public void Limitador_CanalesNuevosSonIndependientes()
        {
            var l = new NetRateLimiter();
            for (int i = 0; i < 50; i++) l.Allow(1, NetChannel.Contact, 0f);
            Assert.IsFalse(l.Allow(1, NetChannel.Contact, 0f), "el contacto tiene tope");
            Assert.IsTrue(l.Allow(1, NetChannel.PortalOpen, 0f), "abrir portales va por otro canal");
            Assert.IsTrue(l.Allow(2, NetChannel.Grab, 0f), "el canal 8 de un cliente no pisa el 0 del siguiente");
        }
    }
}

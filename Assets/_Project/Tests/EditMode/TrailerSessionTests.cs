using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Trailer;

namespace SpellSimulator.Tests
{
    public class TrailerSessionTests
    {
        private static List<SessionFrame> Frames() => new List<SessionFrame>
        {
            new SessionFrame { t = 0f, root = new Vector3(0, 1, 0), yaw = 350f, canvas = -1 },
            new SessionFrame { t = 1f, root = new Vector3(2, 1, 0), yaw = 10f, canvas = 0, canvasCenter = Vector3.forward },
            new SessionFrame { t = 2f, root = new Vector3(2, 3, 0), yaw = 10f, canvas = 0, canvasCenter = Vector3.forward * 3f },
        };

        [Test]
        public void Sample_InterpolaPosicionYRumboPorElCaminoCorto()
        {
            SessionFrame f = TrailerSessionMath.Sample(Frames(), 0.5f);
            Assert.AreEqual(1f, f.root.x, 1e-4f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, f.yaw), 1e-3f, "de 350 a 10 pasa por 0, no por 180");
            Assert.AreEqual(-1, f.canvas, "entre un cuadro sin lienzo y uno con lienzo manda el anterior");
            SessionFrame g = TrailerSessionMath.Sample(Frames(), 1.5f);
            Assert.AreEqual(2f, g.canvasCenter.z, 1e-4f);
            Assert.AreEqual(3f, TrailerSessionMath.Sample(Frames(), 9f).root.y, 1e-4f, "después del final queda en el último");
            Assert.AreEqual(1f, TrailerSessionMath.Sample(Frames(), -1f).root.y, 1e-4f);
        }

        [Test]
        public void Relocate_GiraAlrededorDelOrigenYLoLlevaAlLugar()
        {
            Vector3 p = TrailerSessionMath.Relocate(new Vector3(1, 0, 0), Vector3.zero, new Vector3(10, 0, 10), 90f);
            Assert.AreEqual(10f, p.x, 1e-4f);
            Assert.AreEqual(9f, p.z, 1e-4f);
        }

        [Test]
        public void LookVariant_CambiaLaRopaYSeQuedaEnRango()
        {
            int[] look = { 1, 0, 2, 3, 0, 2 };
            int[] counts = { 4, 3, 5, 6, 4, 5 };
            CollectionAssert.AreEqual(look, TrailerSessionMath.LookVariant(look, 0, counts));
            for (int v = 1; v < 5; v++)
            {
                int[] other = TrailerSessionMath.LookVariant(look, v, counts);
                Assert.AreNotEqual(look[3], other[3], "la túnica cambia");
                for (int i = 0; i < 6; i++) Assert.That(other[i], Is.InRange(0, counts[i] - 1));
            }
        }

        [Test]
        public void HudVisibleAt_SigueLosCambiosDeF11()
        {
            var s = new TrailerSession();
            Assert.IsTrue(s.HudVisibleAt(5f), "sin eventos, visible");
            s.events.Add(new SessionEvent { t = 0f, type = "hud", valid = false });
            s.events.Add(new SessionEvent { t = 3f, type = "mark" });
            s.events.Add(new SessionEvent { t = 4f, type = "hud", valid = true });
            s.events.Add(new SessionEvent { t = 9f, type = "hud", valid = false });
            Assert.IsFalse(s.HudVisibleAt(2f));
            Assert.IsTrue(s.HudVisibleAt(5f));
            Assert.IsFalse(s.HudVisibleAt(10f));
        }

        [Test]
        public void Session_IdaYVueltaPorJson()
        {
            var s = new TrailerSession { look = new[] { 1, 2, 3, 4, 5, 0 }, seconds = 3f };
            s.canvases.Add("Player/Papel");
            s.frames.AddRange(Frames());
            s.ink.Add(new SessionInk { t = 1f, canvas = 0, stroke = 0, from = 0, width = 0.004f, points = new[] { Vector2.one * 0.5f, Vector2.one } });
            s.events.Add(new SessionEvent { t = 2f, type = "cast", canvas = 0, valid = true, element = "Fire" });
            TrailerSession back = JsonUtility.FromJson<TrailerSession>(JsonUtility.ToJson(s));
            Assert.AreEqual(3, back.frames.Count);
            Assert.AreEqual(2, back.ink[0].points.Length);
            Assert.AreEqual("cast", back.events[0].type);
            Assert.AreEqual(5, back.look[4]);
        }
    }
}

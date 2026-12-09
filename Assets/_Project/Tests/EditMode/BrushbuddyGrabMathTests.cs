using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World.Companion;

namespace SpellSimulator.Tests
{
    /// <summary>Agarrar al Brushbuddy (tanda brushbuddy-agarrar): cuelga de la cabeza con la cola abajo, y reacciona al caer.</summary>
    public class BrushbuddyGrabMathTests
    {
        private const float Eps = 1e-4f;
        // Gusano de 1 m: cabeza 0,45 m adelante del origen del modelo, cola 0,5 m atrás (raíz con la cabeza a +Z).
        private static readonly Vector3 Head = new Vector3(0f, 0.08f, 0.45f), Tail = new Vector3(0f, 0.05f, -0.5f);
        private static readonly Vector3 Anchor = new Vector3(0f, 0.075f, 0f);

        [TestCase(0f)]
        [TestCase(0.7f)]
        [TestCase(3.1f)]
        public void Colgando_LaCabezaQuedaEnElAncla(float t)
        {
            BrushbuddyGrabMath.DanglePose(Head, Anchor, t, out Vector3 p, out Quaternion r);
            Vector3 head = p + r * Head;
            Assert.AreEqual(0f, (head - Anchor).magnitude, Eps, "la mano lo tiene de la cabeza");
        }

        [Test]
        public void Colgando_LaColaCuelgaDebajoDeLaCabeza()
        {
            BrushbuddyGrabMath.DanglePose(Head, Anchor, 0f, out Vector3 p, out Quaternion r);
            Vector3 head = p + r * Head, tail = p + r * Tail;
            float drop = head.y - tail.y;
            Assert.Greater(drop, 0.85f, "casi todo el largo (0,95 m) queda colgando");
            Vector2 flat = new Vector2(head.x - tail.x, head.z - tail.z);
            Assert.Less(flat.magnitude, 0.25f, "la cola cae casi derecha, no queda acostada");
            Assert.Greater((r * Vector3.forward).y, 0.9f, "la cabeza (+Z) apunta para arriba");
        }

        [Test]
        public void Colgando_SeHamacaPoco()
        {
            float min = 90f, max = 0f;
            for (float t = 0f; t < 10f; t += 0.05f)
            {
                BrushbuddyGrabMath.DanglePose(Head, Anchor, t, out _, out Quaternion r);
                float a = Vector3.Angle(r * Vector3.forward, Vector3.up);
                min = Mathf.Min(min, a);
                max = Mathf.Max(max, a);
            }
            Assert.Greater(max - min, 2f, "se mueve");
            Assert.Less(max, 25f, "pero no se acuesta");
        }

        [Test]
        public void AlCaer_DejadoSeAlegra_TiradoSeAsusta()
        {
            Assert.AreEqual(BuddyLanding.Happy, BrushbuddyGrabMath.LandingFor(0f));
            Assert.AreEqual(BuddyLanding.Happy, BrushbuddyGrabMath.LandingFor(BrushbuddyGrabMath.ThrowSpeed - 0.1f));
            Assert.AreEqual(BuddyLanding.Startled, BrushbuddyGrabMath.LandingFor(BrushbuddyGrabMath.ThrowSpeed));
            Assert.AreEqual(BuddyLanding.Startled, BrushbuddyGrabMath.LandingFor(8f), "Q en PC");
        }
    }
}

using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>Puntero de la interfaz en VR (KI-167): coordenadas del panel, gatillo con histeresis y corte con el plano.</summary>
    public class VrUiPointerMathTests
    {
        [Test]
        public void PanelPoint_MapsQuadToPanel_TopLeftOrigin()
        {
            Assert.IsTrue(VrUiPointerMath.TryPanelPoint(Vector3.zero, 1920f, 1080f, out Vector2 center));
            Assert.AreEqual(new Vector2(960f, 540f), center, "centro del cuadro = centro del panel");
            Assert.IsTrue(VrUiPointerMath.TryPanelPoint(new Vector3(-0.5f, 0.5f, 0f), 1920f, 1080f, out Vector2 topLeft));
            Assert.AreEqual(Vector2.zero, topLeft, "arriba a la izquierda = origen del panel (+y del panel va hacia abajo)");
            Assert.IsTrue(VrUiPointerMath.TryPanelPoint(new Vector3(0.25f, -0.25f, 0f), 1920f, 1080f, out Vector2 p));
            Assert.AreEqual(new Vector2(1440f, 810f), p);
        }

        [Test]
        public void PanelPoint_OutsideQuad_ReturnsOutside()
        {
            Assert.IsFalse(VrUiPointerMath.TryPanelPoint(new Vector3(0.51f, 0f, 0f), 1920f, 1080f, out Vector2 p));
            Assert.AreEqual(VrUiPointerMath.Outside, p);
            Assert.IsFalse(VrUiPointerMath.TryPanelPoint(new Vector3(0f, -0.6f, 0f), 1920f, 1080f, out _));
        }

        [Test]
        public void Trigger_HasHysteresis()
        {
            Assert.IsFalse(VrUiPointerMath.Pressed(false, 0.5f), "a medias no aprieta");
            Assert.IsTrue(VrUiPointerMath.Pressed(false, 0.7f), "pasando el umbral aprieta");
            Assert.IsTrue(VrUiPointerMath.Pressed(true, 0.45f), "ya apretado, aflojar un poco no suelta (sin rebote)");
            Assert.IsFalse(VrUiPointerMath.Pressed(true, 0.2f), "soltar del todo suelta");
            Assert.IsTrue(VrUiPointerMath.Pressed(false, 1f), "pellizco de las manos (1) aprieta");
            Assert.IsFalse(VrUiPointerMath.Pressed(true, 0f), "pellizco suelto (0) suelta");
        }

        // Un clic completo con una mano: apunta, aprieta el gatillo, lo suelta. Devuelve si hubo Down y despues Up con esa mano.
        private static bool Click(ref VrUiPointerMath.PointerState s, bool right)
        {
            bool inL = !right, inR = right;
            var down = VrUiPointerMath.Step(ref s, inL, inR, right ? 0f : 1f, right ? 1f : 0f);
            bool activeOk = s.Left == !right;
            var up = VrUiPointerMath.Step(ref s, inL, inR, 0f, 0f);
            return activeOk && (down & VrUiPointerMath.PointerAction.Down) != 0 && (up & VrUiPointerMath.PointerAction.Up) != 0;
        }

        [Test]
        public void Step_TriggerClicks_WithEitherController()
        {
            var s = new VrUiPointerMath.PointerState();
            Assert.IsTrue(Click(ref s, right: true), "mando derecho: apuntar + gatillo = clic");
            Assert.IsTrue(Click(ref s, right: false), "mando izquierdo: apuntar + gatillo = clic (y pasa a mandar el izquierdo)");
            Assert.IsTrue(Click(ref s, right: true), "vuelve al derecho sin quedar trabado");
            Assert.IsFalse(s.Down);
        }

        [Test]
        public void Step_HeldTriggerWhenMenuOpens_DoesNotClick()
        {
            var s = new VrUiPointerMath.PointerState();
            VrUiPointerMath.Track(ref s, 0f, 1f); // menu cerrado, gatillo derecho apretado (por ej. el que abrio el menu)
            var a = VrUiPointerMath.Step(ref s, false, true, 0f, 1f);
            Assert.AreEqual(VrUiPointerMath.PointerAction.None, a, "un gatillo que ya venia apretado no aprieta");
            VrUiPointerMath.Step(ref s, false, true, 0f, 0f);
            Assert.IsTrue(Click(ref s, right: true), "soltado y vuelto a apretar, si");
        }

        [Test]
        public void Step_TriggerOffPanel_DoesNotClick_AndSwitchReleases()
        {
            var s = new VrUiPointerMath.PointerState();
            Assert.AreEqual(VrUiPointerMath.PointerAction.None, VrUiPointerMath.Step(ref s, false, false, 0f, 1f), "apretar sin apuntar al panel no hace nada");
            VrUiPointerMath.Step(ref s, false, false, 0f, 0f);
            Assert.IsTrue((VrUiPointerMath.Step(ref s, false, true, 0f, 1f) & VrUiPointerMath.PointerAction.Down) != 0);
            var a = VrUiPointerMath.Step(ref s, true, true, 1f, 1f);
            Assert.IsTrue((a & VrUiPointerMath.PointerAction.UpBeforeSwitch) != 0, "si aprieta la otra mano, se suelta el de la primera");
            Assert.IsTrue((a & VrUiPointerMath.PointerAction.Down) != 0, "y aprieta la segunda");
            Assert.IsTrue(s.Left);
        }

        [Test]
        public void RayPlane_HitsInFront_IgnoresParallel()
        {
            float t = VrUiPointerMath.RayPlane(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 2f), Vector3.forward);
            Assert.AreEqual(2f, t, 1e-5f);
            Assert.Less(VrUiPointerMath.RayPlane(Vector3.zero, Vector3.right, new Vector3(0f, 0f, 2f), Vector3.forward), 0f, "paralelo");
            Assert.Less(VrUiPointerMath.RayPlane(Vector3.zero, Vector3.back, new Vector3(0f, 0f, 2f), Vector3.forward), 0f, "detras");
        }
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>Vista de frente en VR (agarre-vr5): el lienzo viene delante de los ojos y vuelve EXACTAMENTE a su lugar.</summary>
    public class VrCanvasViewTests
    {
        private readonly List<GameObject> created = new List<GameObject>();

        [TearDown]
        public void Clean()
        {
            foreach (GameObject go in created) if (go != null) Object.DestroyImmediate(go);
            created.Clear();
        }

        private GameObject Make(string name, Transform parent = null)
        {
            var go = new GameObject(name);
            created.Add(go);
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        // ------------------------------------------------------------ matematica

        [Test]
        public void Distancia_AlAlcanceDelBrazo()
        {
            Assert.AreEqual(VrCanvasViewMath.MinDistance, VrCanvasViewMath.Distance(new Vector2(0.35f, 0.35f)), 1e-4f, "hoja chica: cerca");
            Assert.AreEqual(VrCanvasViewMath.MaxDistance, VrCanvasViewMath.Distance(new Vector2(1f, 1.4f)), 1e-4f, "lienzo de atril: al alcance");
            float mid = VrCanvasViewMath.Distance(new Vector2(0.65f, 0.65f));
            Assert.Greater(mid, VrCanvasViewMath.MinDistance);
            Assert.LessOrEqual(mid, VrCanvasViewMath.MaxDistance);
        }

        [Test]
        public void Centro_AdelanteEnHorizontal_AunqueSeMireAbajo()
        {
            Vector3 eye = new Vector3(1f, 1.7f, 2f);
            Vector3 c = VrCanvasViewMath.Center(eye, new Vector3(0f, -0.8f, 0.6f), 0.6f);
            Assert.AreEqual(eye.x, c.x, 1e-4f);
            Assert.AreEqual(eye.z + 0.6f, c.z, 1e-4f);
            Assert.AreEqual(eye.y - VrCanvasViewMath.BelowEyes, c.y, 1e-4f);
        }

        [Test]
        public void Orientacion_LaTintaMiraALosOjosYElArribaQuedaArriba()
        {
            // Lienzo acostado en el piso (tinta hacia arriba), como los tutoriales PaperFlat: +Z local hacia abajo, Y local lejos.
            Quaternion lying = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            Vector3 face = lying * Vector3.back; // la cara con tinta es -Z local
            Assert.Greater(face.y, 0.99f);
            Vector3 eye = new Vector3(0f, 1.7f, 0f), center = new Vector3(0f, 1.62f, 0.6f);
            Quaternion r = VrCanvasViewMath.Facing(lying, face, center, eye);
            Vector3 newFace = r * (Quaternion.Inverse(lying) * face);
            Assert.Greater(Vector3.Dot(newFace, (eye - center).normalized), 0.999f, "la tinta mira a los ojos");
            Assert.Greater((r * Vector3.up).y, 0.98f, "el arriba del dibujo queda arriba");
        }

        [Test]
        public void AlejarseDevuelve()
        {
            Vector3 c = new Vector3(0f, 1.6f, 0.6f);
            Assert.IsFalse(VrCanvasViewMath.ShouldReturn(Vector3.zero, c));
            Assert.IsTrue(VrCanvasViewMath.ShouldReturn(new Vector3(0f, 0f, -3f), c));
        }

        // ------------------------------------------------------------ presentar y devolver

        [Test]
        public void LienzoDeAtril_VuelveAlMismoPadreYPose_ConSuCuerpoComoEstaba()
        {
            Transform easel = Make("AtrilPrueba").transform;
            easel.SetPositionAndRotation(new Vector3(5f, 0f, 3f), Quaternion.Euler(0f, 30f, 0f));
            Transform canvas = Make("LienzoPrueba", easel).transform;
            canvas.SetLocalPositionAndRotation(new Vector3(0f, 1.3f, 0.1f), Quaternion.Euler(-10f, 180f, 0f));
            var rb = canvas.gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            Vector3 localPos = canvas.localPosition;
            Quaternion localRot = canvas.localRotation;

            var view = new VrCanvasView();
            Vector3 eye = new Vector3(4f, 1.7f, 1f);
            view.Present(canvas, new Vector2(1f, 1.4f), canvas.rotation * Vector3.back, Vector3.zero, eye, Vector3.forward);
            Assert.IsTrue(view.Active);
            Assert.AreSame(easel, canvas.parent, "no cambia de padre");
            float d = Vector3.Distance(new Vector3(eye.x, 0f, eye.z), new Vector3(canvas.position.x, 0f, canvas.position.z));
            Assert.AreEqual(VrCanvasViewMath.MaxDistance, d, 0.01f, "delante de los ojos");
            Assert.AreEqual(RigidbodyInterpolation.None, rb.interpolation);

            easel.position += Vector3.right * 0.2f; // empujaron el atril mientras tanto
            view.Tick(new Vector3(4f, 0f, 1f), false);
            Assert.AreEqual(eye.z + VrCanvasViewMath.MaxDistance, canvas.position.z, 0.01f, "el atril no lo arrastra");

            view.Return();
            Assert.IsFalse(view.Active);
            Assert.AreSame(easel, canvas.parent);
            Assert.Less((canvas.localPosition - localPos).magnitude, 1e-5f, "vuelve exacto a su lugar en el atril");
            Assert.Less(Quaternion.Angle(canvas.localRotation, localRot), 0.01f);
            Assert.IsTrue(rb.isKinematic);
            Assert.AreEqual(RigidbodyInterpolation.Interpolate, rb.interpolation);
        }

        [Test]
        public void LienzoSuelto_VuelveDinamico()
        {
            Transform canvas = Make("HojaPrueba").transform;
            canvas.position = new Vector3(0f, 0.8f, 1f);
            var rb = canvas.gameObject.AddComponent<Rigidbody>();
            rb.useGravity = false;
            var view = new VrCanvasView();
            view.Present(canvas, new Vector2(0.35f, 0.35f), canvas.rotation * Vector3.back, Vector3.zero, new Vector3(0f, 1.7f, 0f), Vector3.forward);
            Assert.IsTrue(rb.isKinematic, "quieto mientras esta delante");
            view.Return();
            Assert.IsFalse(rb.isKinematic);
            Assert.Less((canvas.position - new Vector3(0f, 0.8f, 1f)).magnitude, 1e-5f);
        }

        [Test]
        public void AgarradoMientrasEstaDelante_SeSueltaSinMoverlo_YAlejarseLoDevuelve()
        {
            Transform canvas = Make("HojaPrueba").transform;
            var view = new VrCanvasView();
            view.Present(canvas, new Vector2(0.35f, 0.35f), Vector3.back, Vector3.zero, new Vector3(0f, 1.7f, 0f), Vector3.forward);
            Vector3 shown = canvas.position;
            view.Tick(Vector3.zero, true);
            Assert.IsFalse(view.Active);
            Assert.AreEqual(shown, canvas.position, "lo tiene la mano: no se mueve");

            view.Present(canvas, new Vector2(0.35f, 0.35f), Vector3.back, Vector3.zero, new Vector3(0f, 1.7f, 0f), Vector3.forward);
            view.Tick(new Vector3(0f, 0f, -5f), false);
            Assert.IsFalse(view.Active, "el jugador se fue: vuelve solo");
            Assert.AreEqual(shown, canvas.position, "volvio a donde estaba antes de la segunda vista");
        }

        [Test]
        public void SoporteDestruido_VuelveALaPoseDelMundo()
        {
            Transform support = Make("PostePrueba").transform;
            support.position = new Vector3(2f, 0f, 2f);
            Transform canvas = Make("LienzoPrueba", support).transform;
            canvas.localPosition = new Vector3(0f, 1.2f, 0f);
            Vector3 world = canvas.position;
            var view = new VrCanvasView();
            view.Present(canvas, Vector2.one * 0.55f, Vector3.back, Vector3.zero, new Vector3(0f, 1.7f, 0f), Vector3.forward);
            canvas.SetParent(null, true);
            Object.DestroyImmediate(support.gameObject);
            view.Return();
            Assert.Less((canvas.position - world).magnitude, 1e-5f);
        }
    }
}

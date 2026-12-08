using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>Agarre de cerca con mandos (matriz de agarre, punto 3): el rayo apunta a lo que esta al lado del mando.</summary>
    public class VrNearGrabTests
    {
        // Lejos de todo lo que pueda tener la escena abierta.
        private static readonly Vector3 Origin = new Vector3(5000f, -5000f, 5000f);
        private readonly List<GameObject> created = new List<GameObject>();
        private readonly Collider[] buffer = new Collider[16];

        [TearDown]
        public void Clean()
        {
            foreach (GameObject go in created) if (go != null) Object.DestroyImmediate(go);
            created.Clear();
        }

        private GameObject Box(Vector3 position, bool dynamic, float size = 0.04f, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            created.Add(go);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * size;
            if (dynamic) go.AddComponent<Rigidbody>().useGravity = false;
            return go;
        }

        private Collider Find(Vector3 point, Transform self = null)
        {
            Physics.SyncTransforms();
            return VrNearGrab.Find(Physics.defaultPhysicsScene, point, VrNearGrab.Radius, self, buffer);
        }

        [Test]
        public void AimAt_ApuntaAlObjetoDesdeAntes()
        {
            Vector3 palm = new Vector3(0f, 1f, 0f), target = new Vector3(0f, 0.95f, 0.05f);
            Ray r = VrNearGrab.AimAt(palm, target, Vector3.forward);
            Assert.Greater(Vector3.Dot(r.direction, (target - palm).normalized), 0.999f, "va de la mano al objeto");
            Assert.AreEqual(VrNearGrab.Back, Vector3.Distance(r.origin, target), 1e-4f, "arranca un tramo antes del objeto");
        }

        [Test]
        public void AimAt_ManoEncimada_UsaElRayoDeSiempre()
        {
            Vector3 p = new Vector3(1f, 1f, 1f);
            Ray r = VrNearGrab.AimAt(p, p, Vector3.right * 3f);
            Assert.Greater(Vector3.Dot(r.direction, Vector3.right), 0.999f);
        }

        [Test]
        public void Find_ElijeElMasCercanoAgarrable()
        {
            Box(Origin + new Vector3(0.07f, 0f, 0f), true);
            GameObject close = Box(Origin + new Vector3(0f, -0.05f, 0f), true);
            Assert.AreEqual(close.GetComponent<Collider>(), Find(Origin));
        }

        [Test]
        public void Find_IgnoraLoEstaticoYLoLejano()
        {
            Box(Origin + new Vector3(0f, -0.04f, 0f), false); // mesa, pared: no se agarra
            Box(Origin + new Vector3(0.3f, 0f, 0f), true);    // fuera del radio
            Assert.IsNull(Find(Origin));
        }

        [Test]
        public void Find_IgnoraLoDelPropioJugador()
        {
            var player = new GameObject("Jugador");
            created.Add(player);
            player.transform.position = Origin;
            Box(Origin + new Vector3(0f, -0.03f, 0f), true, 0.04f, player.transform); // lo que lleva en la otra mano
            Assert.IsNull(Find(Origin, player.transform));
        }

        [Test]
        public void StillNear_SeMantieneHastaElRadioDeAgarre()
        {
            Collider c = Box(Origin + new Vector3(0f, 0f, 0.17f), true).GetComponent<Collider>();
            Physics.SyncTransforms();
            Assert.IsFalse(VrNearGrab.StillNear(c, Origin, VrNearGrab.Radius), "fuera del radio de busqueda");
            Assert.IsTrue(VrNearGrab.StillNear(c, Origin, VrNearGrab.KeepRadius), "dentro del radio con el grip apretado");
            c.enabled = false;
            Assert.IsFalse(VrNearGrab.StillNear(c, Origin, VrNearGrab.KeepRadius), "un collider apagado no vale");
        }
    }
}

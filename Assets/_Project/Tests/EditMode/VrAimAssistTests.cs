using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.Tests
{
    /// <summary>Ayuda de punteria de VR (agarre-vr3): el rayo que pega en la mesa al lado de algo chico apunta a ese objeto.</summary>
    public class VrAimAssistTests
    {
        private static readonly Vector3 Origin = new Vector3(-5000f, -5000f, 5000f);
        private readonly List<GameObject> created = new List<GameObject>();
        private readonly Collider[] buffer = new Collider[16];
        private readonly RaycastHit[] hits = new RaycastHit[16];

        [TearDown]
        public void Clean()
        {
            foreach (GameObject go in created) if (go != null) Object.DestroyImmediate(go);
            created.Clear();
        }

        private GameObject Cube(Vector3 position, Vector3 size, bool dynamic, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            created.Add(go);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = size;
            if (dynamic) go.AddComponent<Rigidbody>().useGravity = false;
            return go;
        }

        // Mesa de 1 x 1 m con la tapa en Origin.y; la mano 1 m atras y 0,5 m arriba.
        private GameObject Table() => Cube(Origin + new Vector3(0f, -0.05f, 0f), new Vector3(1f, 0.1f, 1f), false);
        private static Vector3 Hand => Origin + new Vector3(0f, 0.5f, -1f);
        private static Ray RayTo(Vector3 point) => new Ray(Hand, (point - Hand).normalized);

        private Collider Find(Ray ray, Collider current = null, Transform self = null)
        {
            Physics.SyncTransforms();
            return VrAimAssist.Find(Physics.defaultPhysicsScene, ray, 3f, self, current, hits, buffer);
        }

        [Test]
        public void Radio_CreceConLaDistanciaConTopes()
        {
            Assert.AreEqual(VrAimAssist.MinRadius, VrAimAssist.RadiusAt(0.2f), 1e-5f);
            Assert.AreEqual(VrAimAssist.MaxRadius, VrAimAssist.RadiusAt(10f), 1e-5f);
            Assert.Greater(VrAimAssist.RadiusAt(1.5f), VrAimAssist.RadiusAt(1f));
        }

        [Test]
        public void Angulo_CeroSobreElRayo()
        {
            var ray = new Ray(Vector3.zero, Vector3.forward);
            Assert.AreEqual(0f, VrAimAssist.AngleFromRay(ray, new Vector3(0f, 0f, 2f)), 1e-3f);
            Assert.AreEqual(45f, VrAimAssist.AngleFromRay(ray, new Vector3(1f, 0f, 1f)), 1e-3f);
        }

        [Test]
        public void RayoEnLaMesaAlLadoDeUnaPluma_ApuntaALaPluma()
        {
            Table();
            GameObject pen = Cube(Origin + new Vector3(0f, 0.01f, 0f), new Vector3(0.14f, 0.012f, 0.012f), true);
            Ray ray = RayTo(Origin + new Vector3(0f, 0f, 0.05f)); // 5 cm detras de la pluma, sobre la tapa
            Physics.SyncTransforms();
            Assert.IsTrue(VrAimAssist.FirstHit(Physics.defaultPhysicsScene, ray, 3f, null, hits, out RaycastHit first));
            Assert.IsFalse(first.collider.transform.IsChildOf(pen.transform), "sin ayuda, el rayo pega en la mesa");
            Collider pick = Find(ray);
            Assert.IsNotNull(pick);
            Assert.AreSame(pen, pick.gameObject);
            Assert.IsTrue(Physics.Raycast(VrAimAssist.AimAt(Hand, pick, ray.direction), out RaycastHit hit, 3f) && hit.collider == pick,
                "el rayo corregido toca la pluma");
        }

        [Test]
        public void PincelPlanoEnDiagonal_RayoCincoCmDetrasDeLaPunta_ApuntaAlPincel()
        {
            // Como el FlatBrush (31 cm x 6 mm) girado 45°: el rayo cae 5 cm detras de su punta real, no de su caja.
            Table();
            GameObject brush = Cube(Origin + new Vector3(0f, 0.004f, 0f), new Vector3(0.019f, 0.006f, 0.31f), true);
            brush.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            Physics.SyncTransforms();
            Vector3 tip = brush.GetComponent<Collider>().ClosestPoint(Origin + new Vector3(0f, 0f, 0.3f));
            Collider pick = Find(new Ray(Hand + new Vector3(tip.x - Origin.x, 0f, 0f),
                                         (new Vector3(tip.x, Origin.y, tip.z + 0.05f) - (Hand + new Vector3(tip.x - Origin.x, 0f, 0f))).normalized));
            Assert.IsNotNull(pick, "la ayuda encuentra el pincel");
            Assert.AreSame(brush, pick.gameObject);
        }

        [Test]
        public void SiYaApuntaAAlgoAgarrable_NoCambia()
        {
            Table();
            GameObject jar = Cube(Origin + new Vector3(0f, 0.04f, 0f), new Vector3(0.06f, 0.08f, 0.06f), true);
            Assert.IsNull(Find(RayTo(jar.transform.position)));
        }

        [Test]
        public void GanaElMasCercanoAlRayo_YSeMantieneSinParpadeo()
        {
            Table();
            GameObject a = Cube(Origin + new Vector3(-0.04f, 0.01f, 0f), Vector3.one * 0.02f, true);
            GameObject b = Cube(Origin + new Vector3(0.07f, 0.01f, 0f), Vector3.one * 0.02f, true);
            Ray ray = RayTo(Origin + new Vector3(-0.02f, 0f, 0.04f));
            Assert.AreSame(a, Find(ray).gameObject, "el de menor angulo");
            Ray between = RayTo(Origin + new Vector3(0.02f, 0f, 0.04f)); // un poco mas cerca de b, pero no tanto
            Assert.AreSame(a, Find(between, a.GetComponent<Collider>()).gameObject, "lo ya elegido se mantiene");
        }

        [Test]
        public void LaMesaSolaYLoQueLlevoNoCuentan()
        {
            Table();
            var player = new GameObject("Jugador");
            created.Add(player);
            Cube(Origin + new Vector3(0f, 0.01f, 0f), Vector3.one * 0.02f, true, player.transform);
            Assert.IsNull(Find(RayTo(Origin + new Vector3(0f, 0f, 0.04f)), null, player.transform));
        }
    }
}

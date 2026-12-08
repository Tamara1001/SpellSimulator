using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>Sello en VR (sellos-vr): la base apunta por el rayo visible del mando y el rayo no se queda en la propia mano.</summary>
    public class StampAimMathTests
    {
        private static readonly Vector3 Origin = new Vector3(5000f, -5000f, -5000f);
        private readonly List<GameObject> created = new List<GameObject>();
        private readonly RaycastHit[] hits = new RaycastHit[8];

        [TearDown]
        public void Clean()
        {
            foreach (GameObject go in created) if (go != null) Object.DestroyImmediate(go);
            created.Clear();
        }

        private GameObject Cube(Vector3 position, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            created.Add(go);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 0.2f;
            return go;
        }

        [Test]
        public void BaseDelSello_SobreElRayoVisible()
        {
            // Con el cabeceo del rayo de 90° (el del Quest), la base (-Y) del sello sale por donde sale el rayo visible.
            Vector3 aim = Quaternion.AngleAxis(90f, Vector3.right) * Vector3.forward;
            Vector3 baseDir = StampAimMath.HeldRotationVr(90f) * Vector3.down;
            Assert.Greater(Vector3.Dot(baseDir, aim), 0.999f);
            // Antes (identidad) el sello disparaba por +Z del mando: 90° corrido del rayo.
            Assert.Less(Mathf.Abs(Vector3.Dot(Vector3.forward, aim)), 0.01f);
            Assert.Greater(Vector3.Dot(StampAimMath.HeldRotationVr(0f) * Vector3.down, Vector3.forward), 0.999f);
        }

        [Test]
        public void SalteaLaPropiaMano_PeroNoElGrimorio()
        {
            var player = new GameObject("JugadorPrueba");
            created.Add(player);
            player.transform.position = Origin;
            GameObject hand = Cube(Origin + new Vector3(0f, 0f, 0.3f), player.transform);
            GameObject book = Cube(Origin + new Vector3(0f, 0f, 0.6f), player.transform);
            GameObject paper = Cube(Origin + new Vector3(0f, 0f, 1.2f));
            Physics.SyncTransforms();
            int count = Physics.RaycastNonAlloc(Origin, Vector3.forward, hits, 3f);
            Assert.GreaterOrEqual(count, 3);

            Assert.IsTrue(StampAimMath.Nearest(hits, count, player.transform, null, out RaycastHit best));
            Assert.AreSame(paper, best.collider.gameObject, "sin contar al jugador, el papel");

            Collider bookCollider = book.GetComponent<Collider>();
            Assert.IsTrue(StampAimMath.Nearest(hits, count, player.transform, c => c == bookCollider, out best));
            Assert.AreSame(book, best.collider.gameObject, "el grimorio en la otra mano si cuenta");

            Assert.IsTrue(StampAimMath.Nearest(hits, count, null, null, out best));
            Assert.AreSame(hand, best.collider.gameObject, "sin filtro, el mas cercano");
        }

        [Test]
        public void SinGolpes_False()
        {
            Assert.IsFalse(StampAimMath.Nearest(hits, 0, null, null, out _));
        }
    }
}

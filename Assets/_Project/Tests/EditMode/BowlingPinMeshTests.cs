using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>Malla de los bolos del taller de tierra (bolos14): cerrada, sin tapas internas y con la base plana en y = 0.</summary>
    public class BowlingPinMeshTests
    {
        private static Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 1e4f), Mathf.RoundToInt(p.y * 1e4f), Mathf.RoundToInt(p.z * 1e4f));

        private static Mesh Build() => MapToys.PinMesh().Build("TestPin");

        [Test]
        public void Malla_Cerrada_CadaAristaEntreDosTriangulos()
        {
            Mesh mesh = Build();
            Vector3[] v = mesh.vertices;
            int[] t = mesh.triangles;
            var edges = new Dictionary<(Vector3Int, Vector3Int), int>();
            for (int i = 0; i < t.Length; i += 3)
                for (int e = 0; e < 3; e++)
                {
                    Vector3Int a = Key(v[t[i + e]]), b = Key(v[t[i + (e + 1) % 3]]);
                    if (a == b) continue;
                    var k = a.x < b.x || (a.x == b.x && (a.y < b.y || (a.y == b.y && a.z < b.z))) ? (a, b) : (b, a);
                    edges.TryGetValue(k, out int c);
                    edges[k] = c + 1;
                }
            int open = 0;
            foreach (var kv in edges) if (kv.Value != 2) open++;
            Assert.AreEqual(0, open, "aristas sueltas (agujeros) o de más de dos caras");
        }

        [Test]
        public void TieneTapaAbajo_YNingunaTapaAdentro()
        {
            Mesh mesh = Build();
            Vector3[] v = mesh.vertices;
            int[] t = mesh.triangles;
            int down = 0, inner = 0;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                float y = (a.y + b.y + c.y) / 3f;
                if (n.y < -0.99f && y < 1e-4f) down++;
                if (Mathf.Abs(n.y) > 0.99f && y > 1e-4f && y < 0.38f - 1e-4f) inner++;
            }
            Assert.AreEqual(MapToys.PinSides, down, "la base: un triángulo por lado, mirando hacia abajo");
            Assert.AreEqual(0, inner, "tapas en las uniones de los tramos (quedan adentro y tuercen el contorno de tinta)");
        }

        [Test]
        public void Base_ApoyaEnCero_YLaAlturaEsLaDelBolo()
        {
            Bounds b = Build().bounds;
            Assert.AreEqual(0f, b.min.y, 1e-4f);
            Assert.AreEqual(0.38f, b.max.y, 1e-4f);
            Assert.AreEqual(0.12f, b.size.x, 0.005f, "panza de 0,06 m de radio");
        }
    }
}

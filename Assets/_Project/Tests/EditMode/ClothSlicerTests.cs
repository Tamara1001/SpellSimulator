using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.World.Ambient;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>Ambiente 5: telas cortadas en filas para que los adornos flameen pegados a la tela.</summary>
    public class ClothSlicerTests
    {
        private const float Step = AmbientCloth.RowStep;

        /// <summary>Tela de estandarte: caja de 0,8 × 2,1 × 0,03 colgando del pivote (y de 0 a −2,1) y un rombo encima.</summary>
        private static Mesh Banner()
        {
            var b = new LowPolyMesh();
            b.Box(Matrix4x4.Translate(new Vector3(0f, -1.05f, 0f)), new Vector3(0.8f, 2.1f, 0.03f), Color.red);
            b.Box(Matrix4x4.TRS(new Vector3(0f, -0.9f, 0.025f), Quaternion.Euler(0f, 0f, 45f), Vector3.one), new Vector3(0.36f, 0.36f, 0.02f), Color.yellow);
            return b.Build("TestBanner");
        }

        private static float Area(Mesh m, out Vector3 normalSum)
        {
            var p = m.vertices;
            var t = m.triangles;
            float a = 0f;
            normalSum = Vector3.zero;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 c = Vector3.Cross(p[t[i + 1]] - p[t[i]], p[t[i + 2]] - p[t[i]]);
                a += c.magnitude * 0.5f;
                normalSum += c * 0.5f;
            }
            return a;
        }

        [Test]
        public void SinCortar_CruzaFilas_Cortada_No()
        {
            var src = Banner();
            Assert.IsFalse(ClothSlicer.IsSliced(src, Step), "la caja de la tela cruza filas");
            var sliced = ClothSlicer.Slice(src, Step);
            Assert.IsTrue(ClothSlicer.IsSliced(sliced, Step), "despues de cortar ningun triangulo cruza una fila");
            Assert.Greater(sliced.triangles.Length, src.triangles.Length);
            Object.DestroyImmediate(src);
            Object.DestroyImmediate(sliced);
        }

        [Test]
        public void ConservaArea_Vueltas_YNombre()
        {
            var src = Banner();
            var sliced = ClothSlicer.Slice(src, Step);
            float a0 = Area(src, out Vector3 n0), a1 = Area(sliced, out Vector3 n1);
            Assert.AreEqual(a0, a1, a0 * 1e-4f, "misma superficie");
            Assert.Less((n0 - n1).magnitude, a0 * 1e-4f, "mismas vueltas (la suma de normales de area no cambia)");
            Assert.AreEqual(src.name, sliced.name);
            Assert.AreEqual(src.subMeshCount, sliced.subMeshCount);
            Object.DestroyImmediate(src);
            Object.DestroyImmediate(sliced);
        }

        [Test]
        public void CadaTrianguloCortado_ConservaLaCaraYLaNormalDeTinta()
        {
            var src = Banner();
            var sliced = ClothSlicer.Slice(src, Step);
            var p = sliced.vertices;
            var n = sliced.normals;
            var tg = sliced.tangents;
            var t = sliced.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 c = Vector3.Cross(p[t[i + 1]] - p[t[i]], p[t[i + 2]] - p[t[i]]);
                if (c.sqrMagnitude < 1e-14f) continue;
                Assert.Greater(Vector3.Dot(c.normalized, n[t[i]]), 0.99f, "el triangulo sigue mirando como su cara");
            }
            foreach (var v in tg) Assert.AreEqual(2f, Mathf.Abs(v.w), 1e-4f, "tangent.w = marca de normal de tinta (LowPolyMesh)");
            Object.DestroyImmediate(src);
            Object.DestroyImmediate(sliced);
        }

        [Test]
        public void CortarDosVeces_NoCambia()
        {
            var src = Banner();
            var once = ClothSlicer.Slice(src, Step);
            var twice = ClothSlicer.Slice(once, Step);
            Assert.AreEqual(once.triangles.Length, twice.triangles.Length);
            Object.DestroyImmediate(src);
            Object.DestroyImmediate(once);
            Object.DestroyImmediate(twice);
        }

        [Test]
        public void FilaDelShader_CoincideConRowStep()
        {
            string shader = File.ReadAllText("Assets/_Project/Materials/StylizedLit.shader");
            var m = Regex.Match(shader, @"#define CLOTH_ROW ([0-9.]+)");
            Assert.IsTrue(m.Success, "StylizedLit.shader define CLOTH_ROW");
            Assert.AreEqual(Step, float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), 1e-6f);
        }
    }
}

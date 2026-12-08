using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Rendering;

namespace SpellSimulator.Tests.EditMode
{
    /// <summary>Cortinas de las barreras magicas (barreras14): la malla que lee el shader MagicBarrier.</summary>
    public class MagicCurtainMeshTests
    {
        [Test]
        public void Arc_SigueLaConvencionDePolar()
        {
            var p = MagicCurtainMesh.Arc(2f, 0f, 90f, 1.5f, 2);
            Assert.AreEqual(3, p.Length);
            Assert.That(Vector3.Distance(p[0], new Vector3(2f, 1.5f, 0f)), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(p[2], new Vector3(0f, 1.5f, 2f)), Is.LessThan(1e-4f), "90 grados = +Z, como TowerBuilder.Polar");
        }

        [Test]
        public void Anillo_CerradoConCostura_YSinExtremos()
        {
            var ring = MagicCurtainMesh.Arc(3f, 0f, 360f, 0f, 24);
            var pts = new Vector3[24];
            System.Array.Copy(ring, pts, 24);
            var mesh = MagicCurtainMesh.Strip("t", pts, 2f, true);
            Assert.AreEqual(25 * 2, mesh.vertexCount, "una columna extra para la costura de las uv");
            Assert.AreEqual(24 * 6, mesh.triangles.Length);
            var uv = new System.Collections.Generic.List<Vector4>();
            mesh.GetUVs(0, uv);
            float perimeter = 24f * 2f * 3f * Mathf.Sin(Mathf.PI / 24f);
            Assert.AreEqual(perimeter, uv[uv.Count - 1].x, 1e-3f, "el largo en metros da la vuelta entera");
            foreach (var u in uv) Assert.AreEqual(0.5f, u.w, 1e-6f, "un anillo no tiene extremos que apagar");
            Assert.AreEqual(Vector3.Distance(mesh.vertices[0], mesh.vertices[48]), 0f, 1e-4f, "la ultima columna cae sobre la primera");
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void TiraAbierta_UvsNormalesYAltoNormalizado()
        {
            var bottom = new[] { new Vector3(0f, 0f, 0f), new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f) };
            var mesh = MagicCurtainMesh.Strip("t", bottom, new[] { 1f, 2f, 1f }, false);
            var uv = new System.Collections.Generic.List<Vector4>();
            mesh.GetUVs(0, uv);
            Assert.AreEqual(0f, uv[0].w, 1e-6f);
            Assert.AreEqual(1f, uv[uv.Count - 1].w, 1e-6f);
            Assert.AreEqual(2f, uv[3].y, 1e-6f, "uv.y en metros");
            Assert.AreEqual(1f, uv[3].z, 1e-6f, "el punto mas alto llega a 1");
            Assert.AreEqual(0.5f, uv[1].z, 1e-6f, "los bajos terminan antes: no se estiran las runas");
            foreach (var n in mesh.normals)
            {
                Assert.AreEqual(0f, n.y, 1e-6f, "normales horizontales");
                Assert.AreEqual(0f, n.x, 1e-6f, "perpendiculares a la linea");
            }
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void SinLargo_Falla()
        {
            Assert.Throws<System.ArgumentException>(() => MagicCurtainMesh.Strip("t", new[] { Vector3.zero, Vector3.up }, 1f, false));
        }
    }
}

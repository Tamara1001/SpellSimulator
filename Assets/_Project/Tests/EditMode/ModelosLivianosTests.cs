using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.World;

namespace SpellSimulator.Tests
{
    /// <summary>Auditoría de modelos (2026-12-25): tope de triángulos de los faroles y malla liviana de las plumas en reposo.</summary>
    public class ModelosLivianosTests
    {
        private static readonly Color Lit = new Color(2.4f, 1.6f, 0.7f);

        [Test]
        public void Farol_RondaLosTrescientosTriangulos()
        {
            var standing = new LowPolyMesh();
            WhaProps.CocoLanternInto(standing, Vector3.zero, 0.3f, Lit);
            Assert.That(standing.TriangleCount, Is.InRange(200, 340), "apoyado");
            var hanging = new LowPolyMesh();
            WhaProps.CocoLanternInto(hanging, Vector3.zero, 0.3f, Lit, 0.2f);
            Assert.That(hanging.TriangleCount, Is.InRange(200, 340), "colgado, con cadena");
        }

        [Test]
        public void LuzDelFarol_TieneLaMismaEsferaQueElVidrio()
        {
            const int sphere = CrystalSphere;
            var glow = new LowPolyMesh();
            WhaProps.CocoGlassInto(glow, Vector3.zero, 0.3f, Lit);
            Assert.AreEqual(sphere, glow.TriangleCount);
        }

        /// <summary>La esfera va abierta abajo (falta una vuelta de triángulos): ese casquete lo tapa el plato.</summary>
        private const int CrystalSphere = WhaProps.CrystalLanternShape.GlassLon * (2 * WhaProps.CrystalLanternShape.GlassLat - 3);

        [Test]
        public void Pluma_CompletaEnLaManoYLivianaAlSoltarla()
        {
            RestingModel.Listen();
            Mesh light = new Mesh { name = "Reposo" }, full = new Mesh { name = "Completa" };
            var pen = new GameObject("PlumaTest", typeof(MeshFilter), typeof(MeshRenderer));
            var hull = new GameObject("Casco", typeof(MeshFilter), typeof(MeshRenderer));
            var ink = new GameObject("InkIndicator", typeof(MeshFilter), typeof(MeshRenderer));
            try
            {
                hull.transform.SetParent(pen.transform, false);
                ink.transform.SetParent(pen.transform, false);
                var filter = pen.GetComponent<MeshFilter>();
                filter.sharedMesh = light;
                hull.GetComponent<MeshFilter>().sharedMesh = light;
                pen.AddComponent<RestingModel>().Configure(light, full);

                Holdable.Mark(pen, 3);   // otro jugador: el id no importa
                Assert.AreSame(full, filter.sharedMesh);
                Assert.AreSame(full, hull.GetComponent<MeshFilter>().sharedMesh, "el contorno sigue a la malla");
                Assert.IsNull(ink.GetComponent<MeshFilter>().sharedMesh, "la columna de tinta no se toca");
                Holdable.Mark(pen, Holdable.NoOwner);
                Assert.AreSame(light, filter.sharedMesh);
                Assert.AreSame(light, hull.GetComponent<MeshFilter>().sharedMesh);
            }
            finally
            {
                Object.DestroyImmediate(pen);
                Object.DestroyImmediate(light);
                Object.DestroyImmediate(full);
            }
        }
    }
}

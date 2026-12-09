using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;

namespace SpellSimulator.Tests
{
    /// <summary>
    /// Caballete de los atriles de práctica (modelos17, Tamara: «el lienzo parece flotando»): respaldo pegado detrás de los bordes del papel,
    /// repisa justo bajo el borde de abajo y el centro abierto para que el hechizo salga por detrás.
    /// </summary>
    public class EaselBackingTests
    {
        private const float CenterY = 1.3f;
        private static float Half => MapTutorialStations.CanvasSize * 0.5f;

        /// <summary>Malla del soporte parado (marco del papel: tinta hacia −Z, «detrás» = +Z) sin farolito.</summary>
        private static Vector3[] Support()
        {
            var root = new GameObject("TestEaselRoot");
            try
            {
                LowPolyMesh b = MapTutorialStations.Support(root.transform, new Vector3(0f, CenterY, 0f), Quaternion.identity, false, false,
                    out _, out _, false);
                return b.Build("TestEasel").vertices;
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void Respaldo_PegadoDetrasDeLosBordesDelPapel()
        {
            int behind = 0;
            foreach (Vector3 v in Support())
            {
                bool justBehind = v.z > 0.0015f && v.z < 0.0145f;
                bool underPaper = Mathf.Abs(v.x) < Half - 0.001f && Mathf.Abs(v.y - CenterY) < Half - 0.001f;
                if (justBehind && underPaper) behind++;
            }
            Assert.Greater(behind, 0, "algo de madera tiene que estar entre 2 y 14 mm detrás del papel, bajo sus bordes");
        }

        [Test]
        public void Repisa_ApoyaElBordeDeAbajo()
        {
            float bottom = CenterY - Half;
            int top = 0;
            foreach (Vector3 v in Support())
                if (Mathf.Abs(v.y - bottom) < 0.001f && v.z < -0.01f) top++;
            Assert.Greater(top, 0, "la cara de arriba de la repisa queda en el borde de abajo del papel, del lado de quien dibuja");
        }

        [Test]
        public void CentroAbierto_ElHechizoSalePorDetras()
        {
            float open = Half - MapTutorialStations.BackingOverlap - 0.001f;
            foreach (Vector3 v in Support())
            {
                bool inWindow = Mathf.Abs(v.x) < open && Mathf.Abs(v.y - CenterY) < open;
                Assert.IsFalse(inWindow && v.z > -0.01f && v.z < 0.6f, $"madera en el medio, detrás del papel: {v}");
            }
        }
    }
}

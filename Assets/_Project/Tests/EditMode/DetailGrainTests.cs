using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.Rendering;

namespace SpellSimulator.Tests
{
    /// <summary>
    /// Pruebas de la direccion de veta por cara (DetailGrain): sigue a la pieza, no a los ejes del mundo.
    /// </summary>
    public class DetailGrainTests
    {
        private static void AssertParallel(Vector3 expected, Vector3 actual)
        {
            Assert.That(Mathf.Abs(Vector3.Dot(expected.normalized, actual)), Is.GreaterThan(0.99f), $"{expected} vs {actual}");
        }

        [Test]
        public void TapaDeMesa_SigueElLadoLargoDeLaPieza()
        {
            Vector3 grain = new Vector3(1f, 0f, 1f).normalized; // mesa girada 45 grados
            AssertParallel(grain, DetailGrain.GrainOnFace(Vector3.up, grain, Vector3.right));
        }

        [Test]
        public void CaraVerticalSinPieza_VetaHorizontal()
        {
            Vector3 g = DetailGrain.GrainOnFace(Vector3.forward, Vector3.zero, Vector3.right);
            Assert.That(Mathf.Abs(g.y), Is.LessThan(0.01f));
            AssertParallel(Vector3.right, g);
        }

        [Test]
        public void Pata_VetaVerticalEnSusCostados()
        {
            AssertParallel(Vector3.up, DetailGrain.GrainOnFace(Vector3.right, Vector3.up, Vector3.right));
        }

        [Test]
        public void VetaDePunta_CaeEnUnEjeDelPlano()
        {
            Vector3 g = DetailGrain.GrainOnFace(Vector3.up, Vector3.up, Vector3.forward);
            Assert.That(Mathf.Abs(Vector3.Dot(g, Vector3.up)), Is.LessThan(0.01f));
            AssertParallel(Vector3.forward, g);
        }

        [Test]
        public void ComputeUVs_MarcaYMideEnMetrosALoLargo()
        {
            var v = new List<Vector3> { new Vector3(0, 0, 0), new Vector3(0, 0, 1), new Vector3(2, 0, 0) };
            var g = new List<Vector3> { Vector3.right, Vector3.right, Vector3.right };
            var uv = DetailGrain.ComputeUVs(v, g, Vector3.forward);
            Assert.AreEqual(3, uv.Count);
            Assert.AreEqual(1f, uv[0].z);
            Assert.AreEqual(2f, Mathf.Abs(uv[2].y - uv[0].y), 1e-4f);
            Assert.AreEqual(0f, Mathf.Abs(uv[1].y - uv[0].y), 1e-4f);
        }
    }
}

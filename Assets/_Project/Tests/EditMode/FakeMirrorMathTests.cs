using NUnit.Framework;
using SpellSimulator.World;
using UnityEngine;

namespace SpellSimulator.Tests
{
    /// <summary>Espejo falso (espejo18): plano, reflexion, recorte de triangulos en el plano y alcance del reflejo.</summary>
    public class FakeMirrorMathTests
    {
        private static readonly Vector4 Wall = FakeMirrorMath.Plane(new Vector3(0f, 1f, 2f), Vector3.back);   // luna en z = 2 mirando a -Z

        [Test]
        public void Plane_NormalizaYDaDistanciaConSigno()
        {
            Vector4 p = FakeMirrorMath.Plane(new Vector3(0f, 0f, 2f), new Vector3(0f, 0f, -5f));
            Assert.AreEqual(-1f, p.z, 1e-5f);
            Assert.AreEqual(2f, p.w, 1e-5f);
            Assert.AreEqual(1.5f, FakeMirrorMath.SignedDistance(p, new Vector3(3f, 7f, 0.5f)), 1e-5f, "delante de la luna: positivo");
            Assert.Less(FakeMirrorMath.SignedDistance(p, new Vector3(0f, 0f, 3f)), 0f, "detras: negativo");
        }

        [Test]
        public void Reflect_PuntoYDireccion()
        {
            Vector3 r = FakeMirrorMath.Reflect(Wall, new Vector3(0.5f, 1.7f, 0.5f));
            Assert.AreEqual(new Vector3(0.5f, 1.7f, 3.5f).ToString("F4"), r.ToString("F4"));
            Vector3 d = FakeMirrorMath.ReflectDirection(Wall, new Vector3(0.3f, 0.2f, 1f));
            Assert.AreEqual(new Vector3(0.3f, 0.2f, -1f).ToString("F4"), d.ToString("F4"));
            Vector3 twice = FakeMirrorMath.Reflect(Wall, FakeMirrorMath.Reflect(Wall, new Vector3(1f, 2f, -3f)));
            Assert.AreEqual(new Vector3(1f, 2f, -3f).ToString("F4"), twice.ToString("F4"), "reflejar dos veces vuelve al original");
        }

        [Test]
        public void Reflect_PlanoInclinado()
        {
            // Luna inclinada 2° (WhaMirror.Tilt): el punto y su reflejo quedan a la misma distancia, de lados opuestos.
            Vector3 n = new Vector3(0f, Mathf.Sin(2f * Mathf.Deg2Rad), Mathf.Cos(2f * Mathf.Deg2Rad));
            Vector4 plane = FakeMirrorMath.Plane(new Vector3(0f, 1f, 0f), n);
            Vector3 p = new Vector3(0.2f, 1.6f, 1.5f);
            Vector3 r = FakeMirrorMath.Reflect(plane, p);
            Assert.AreEqual(FakeMirrorMath.SignedDistance(plane, p), -FakeMirrorMath.SignedDistance(plane, r), 1e-4f);
            Assert.AreEqual(Vector3.Distance(p, new Vector3(0f, 1f, 0f)), Vector3.Distance(r, new Vector3(0f, 1f, 0f)), 1e-4f);
        }

        [Test]
        public void ReflectBounds_ContieneLasEsquinasReflejadas()
        {
            var b = new Bounds(new Vector3(0f, 1f, 1f), new Vector3(1f, 2f, 0.5f));
            Bounds r = FakeMirrorMath.ReflectBounds(Wall, b);
            Assert.AreEqual(3f, r.center.z, 1e-4f);
            Assert.AreEqual(b.size.ToString("F4"), r.size.ToString("F4"));
        }

        [Test]
        public void ClipFront_TodoAdelante_TodoAtras_YCruzado()
        {
            var o = new ClipVertex[4];
            Assert.AreEqual(3, FakeMirrorMath.ClipFront(1f, 2f, 0.5f, o), "todo adelante: el mismo triangulo");
            Assert.AreEqual(0, o[0].A); Assert.AreEqual(1, o[1].A); Assert.AreEqual(2, o[2].A);
            Assert.AreEqual(0, FakeMirrorMath.ClipFront(-1f, -2f, -0.5f, o), "todo atras: nada");

            // Un vertice adelante: queda un triangulo chico.
            Assert.AreEqual(3, FakeMirrorMath.ClipFront(1f, -1f, -3f, o));
            Assert.AreEqual(0, o[0].A); Assert.AreEqual(0, o[0].B);
            Assert.AreEqual(0, o[1].A); Assert.AreEqual(1, o[1].B); Assert.AreEqual(0.5f, o[1].T, 1e-5f);
            Assert.AreEqual(2, o[2].A); Assert.AreEqual(0, o[2].B); Assert.AreEqual(0.75f, o[2].T, 1e-5f);

            // Dos adelante: queda un cuadrilatero, en el mismo orden de vueltas.
            Assert.AreEqual(4, FakeMirrorMath.ClipFront(1f, 1f, -1f, o));
            Assert.AreEqual(0, o[0].A); Assert.AreEqual(1, o[1].A);
            Assert.AreEqual(1, o[2].A); Assert.AreEqual(2, o[2].B); Assert.AreEqual(0.5f, o[2].T, 1e-5f);
            Assert.AreEqual(2, o[3].A); Assert.AreEqual(0, o[3].B); Assert.AreEqual(0.5f, o[3].T, 1e-5f);
        }

        [Test]
        public void ClipFront_VerticeEnElPlano_SeQueda()
        {
            var o = new ClipVertex[4];
            Assert.AreEqual(3, FakeMirrorMath.ClipFront(0f, 1f, 1f, o), "un vertice apoyado y el resto adelante: entero");
            // Un vertice apoyado y el resto atras: tres vertices en el mismo punto (sin area, no se ve).
            Assert.AreEqual(3, FakeMirrorMath.ClipFront(0f, -1f, -1f, o));
            Assert.AreEqual(0f, o[1].T, 1e-5f);
            Assert.AreEqual(1f, o[2].T, 1e-5f);
        }

        [Test]
        public void InReflectRange_DelanteCercaYDeFrente()
        {
            Vector3 c = new Vector3(0f, 1f, 0f), n = Vector3.forward, right = Vector3.right;
            Assert.IsTrue(FakeMirrorMath.InReflectRange(new Vector3(0.3f, 0f, 1.5f), c, n, right, 4f, 3.5f), "parado delante");
            Assert.IsFalse(FakeMirrorMath.InReflectRange(new Vector3(0f, 0f, -0.5f), c, n, right, 4f, 3.5f), "detras de la luna");
            Assert.IsFalse(FakeMirrorMath.InReflectRange(new Vector3(0f, 0f, 4.5f), c, n, right, 4f, 3.5f), "lejos");
            Assert.IsFalse(FakeMirrorMath.InReflectRange(new Vector3(4f, 0f, 1f), c, n, right, 4f, 3.5f), "muy de costado");
        }

        [Test]
        public void Overlaps_CajasQueSeTocan()
        {
            Assert.IsTrue(FakeMirrorMath.Overlaps(Vector3.zero, Vector3.one, new Vector3(0.5f, 0.5f, 0.5f), new Vector3(2f, 2f, 2f)));
            Assert.IsTrue(FakeMirrorMath.Overlaps(Vector3.zero, Vector3.one, Vector3.one, new Vector3(2f, 2f, 2f)), "solo el borde");
            Assert.IsFalse(FakeMirrorMath.Overlaps(Vector3.zero, Vector3.one, new Vector3(0f, 1.1f, 0f), new Vector3(1f, 2f, 1f)));
        }

        [Test]
        public void Colas_EnOrden_YDentroDeLosOpacos()
        {
            Assert.Less(FakeMirrorMath.MarkQueue, FakeMirrorMath.ClearQueue);
            Assert.Less(FakeMirrorMath.ClearQueue, FakeMirrorMath.CopyQueue);
            Assert.Less(FakeMirrorMath.CopyQueue, FakeMirrorMath.SealQueue);
            Assert.Greater(FakeMirrorMath.MarkQueue, 2000, "despues de la geometria normal (y de la pared de atras)");
            Assert.Less(FakeMirrorMath.SealQueue, 2450, "antes de AlphaTest: el pasto de afuera no se ve por el hueco");
        }
    }
}

using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.Lab;

namespace SpellSimulator.Tests
{
    /// <summary>Unión de las piezas quietas del laboratorio (lab31, <see cref="MeshPieces"/>) y placa encendida compartida.</summary>
    public class MeshPiecesTests
    {
        private const float Eps = 1e-5f;

        /// <summary>Un triángulo inclinado con su normal.</summary>
        private static MeshPieces.Data Slope()
        {
            var v = new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 1f, 1f), new Vector3(1f, 0f, 0f) };
            Vector3 n = Vector3.Cross(v[1] - v[0], v[2] - v[0]).normalized;
            return new MeshPieces.Data
            {
                Vertices = v, Normals = new[] { n, n, n }, Triangles = new[] { 0, 1, 2 },
                Tangents = new[] { new Vector4(n.x, n.y, n.z, 2f), new Vector4(n.x, n.y, n.z, 2f), new Vector4(n.x, n.y, n.z, 2f) },
                Colors = new[] { Color.red, Color.red, Color.red },
                Uv2 = new[] { new Vector4(0.1f, 0.2f, 1f, 0f), new Vector4(0.3f, 0.4f, 1f, 0f), new Vector4(0.5f, 0.6f, 1f, 0f) },
            };
        }

        private static Matrix4x4 Place(Vector3 scale, Vector3 at)
        {
            Matrix4x4 m = Matrix4x4.identity;
            m.m00 = scale.x; m.m11 = scale.y; m.m22 = scale.z;
            m.m03 = at.x; m.m13 = at.y; m.m23 = at.z;
            return m;
        }

        private static void AssertFacesMatchNormals(MeshPieces.Data d)
        {
            for (int i = 0; i < d.Triangles.Length; i += 3)
            {
                int a = d.Triangles[i], b = d.Triangles[i + 1], c = d.Triangles[i + 2];
                Vector3 cross = Vector3.Cross(d.Vertices[b] - d.Vertices[a], d.Vertices[c] - d.Vertices[a]);
                Vector3 face = cross / cross.magnitude;
                Assert.Greater(Vector3.Dot(face, d.Normals[a]), 1f - 1e-4f, "la normal no sale perpendicular a la cara");
                Assert.AreEqual(1f, d.Normals[a].magnitude, 1e-4f);
            }
        }

        [Test]
        public void Merge_CorreIndicesYLlevaCadaPiezaASuLugar()
        {
            MeshPieces.Data m = MeshPieces.Merge(new[]
            {
                new MeshPieces.Piece(Slope(), Matrix4x4.identity), new MeshPieces.Piece(Slope(), Place(Vector3.one, new Vector3(5f, 6f, 7f))),
            });
            Assert.AreEqual(6, m.Vertices.Length);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5 }, m.Triangles);
            Assert.AreEqual(0f, (m.Vertices[4] - new Vector3(5f, 7f, 8f)).magnitude, Eps);
            Assert.AreEqual(Color.red, m.Colors[4]);
            Assert.AreEqual(0.4f, m.Uv2[4].y, Eps, "la veta viaja igual: está en metros de la pieza");
            AssertFacesMatchNormals(m);
        }

        [Test]
        public void Merge_EscalaDespareja_NormalPerpendicularYMarcaDelContorno()
        {
            // Como la placa de lectura (1,36 × 1 × 1,6) y una pieza de milímetros.
            foreach (Vector3 scale in new[] { new Vector3(1.36f, 1f, 1.6f), new Vector3(0.002f, 0.001f, 0.004f) })
            {
                MeshPieces.Data m = MeshPieces.Merge(new[] { new MeshPieces.Piece(Slope(), Place(scale, Vector3.one)) });
                AssertFacesMatchNormals(m);
                Assert.AreEqual(2f, m.Tangents[0].w, "w marca «normal suavizada» para el contorno de tinta");
                Assert.AreEqual(0f, ((Vector3)m.Tangents[0] - m.Normals[0]).magnitude, 1e-4f);
            }
        }

        [Test]
        public void Merge_PiezaEspejada_NoQuedaDadaVuelta()
            => AssertFacesMatchNormals(MeshPieces.Merge(new[] { new MeshPieces.Piece(Slope(), Place(new Vector3(-1f, 1f, 2f), Vector3.zero)) }));

        [Test]
        public void Merge_CanalesQueFaltan()
        {
            MeshPieces.Data plain = Slope();
            plain.Colors = null; plain.Uv2 = null; plain.Tangents = null;
            MeshPieces.Data m = MeshPieces.Merge(new[] { new MeshPieces.Piece(plain, Matrix4x4.identity), new MeshPieces.Piece(Slope(), Matrix4x4.identity) });
            Assert.AreEqual(Color.white, m.Colors[0]);
            Assert.AreEqual(Color.red, m.Colors[3]);
            Assert.AreEqual(Vector4.zero, m.Uv2[0]);
            Assert.AreEqual(Vector4.zero, m.Tangents[0]);
            Assert.IsNull(m.Uv0, "si nadie lo trae, no se agrega");
        }

        /// <summary>Usa GameObjects: corre en el Editor, no con Tools/Offline.</summary>
        [Test]
        public void PlacaEncendida_SeMudaAlControlApuntado()
        {
            var root = new GameObject("Tablero");
            try
            {
                Renderer plate = new GameObject("HoverPlate").AddComponent<MeshRenderer>();
                plate.transform.SetParent(root.transform, false);
                plate.enabled = false;
                var controls = new LabControl[2];
                for (int i = 0; i < 2; i++)
                {
                    var go = new GameObject("Control" + i);
                    go.transform.SetParent(root.transform, false);
                    go.transform.localPosition = new Vector3(i, 0f, 0f);
                    go.AddComponent<BoxCollider>();
                    controls[i] = go.AddComponent<LabControl>();
                    var so = new SerializedObject(controls[i]);
                    so.FindProperty("hoverPlate").objectReferenceValue = plate;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                controls[0].SetHovered(true);
                Assert.IsTrue(plate.enabled && plate.transform.parent == controls[0].transform);
                controls[1].SetHovered(true);
                controls[0].SetHovered(false);   // el que la perdió no la apaga
                Assert.IsTrue(plate.enabled && plate.transform.parent == controls[1].transform);
                Assert.AreEqual(0f, plate.transform.localPosition.magnitude, Eps);
                controls[1].SetHovered(false);
                Assert.IsFalse(plate.enabled);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}

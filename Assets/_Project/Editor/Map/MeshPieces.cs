using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Junta mallas del mapa en una sola sin cambiar cómo se ven (lab31): color de vértice, UV0, veta (UV2), UV3 y la normal suavizada
    /// del contorno (tangent) viajan con cada pieza. La lógica trabaja sobre arreglos (<see cref="Data"/>), así se prueba sin Unity.
    /// </summary>
    public static class MeshPieces
    {
        /// <summary>Datos de una malla de una sola submalla. Los canales que faltan van en null.</summary>
        public sealed class Data
        {
            public Vector3[] Vertices, Normals;
            public Vector4[] Tangents, Uv0, Uv2, Uv3;
            public Color[] Colors;
            public int[] Triangles;
        }

        /// <summary>Una pieza y su lugar en el marco de la malla final.</summary>
        public readonly struct Piece
        {
            public readonly Data Mesh;
            public readonly Matrix4x4 Place;
            public Piece(Data mesh, Matrix4x4 place) { Mesh = mesh; Place = place; }
        }

        /// <summary>
        /// Une las piezas en orden. Un canal que alguna pieza no trae se completa con lo que lee el shader cuando falta: blanco para el
        /// color, cero para las UV y la tangente.
        /// </summary>
        public static Data Merge(IReadOnlyList<Piece> pieces)
        {
            int vertexCount = 0, indexCount = 0;
            bool tangents = false, colors = false, uv0 = false, uv2 = false, uv3 = false;
            foreach (Piece p in pieces)
            {
                vertexCount += p.Mesh.Vertices.Length;
                indexCount += p.Mesh.Triangles.Length;
                tangents |= p.Mesh.Tangents != null;
                colors |= p.Mesh.Colors != null;
                uv0 |= p.Mesh.Uv0 != null;
                uv2 |= p.Mesh.Uv2 != null;
                uv3 |= p.Mesh.Uv3 != null;
            }
            var all = new Data
            {
                Vertices = new Vector3[vertexCount], Normals = new Vector3[vertexCount], Triangles = new int[indexCount],
                Tangents = tangents ? new Vector4[vertexCount] : null, Colors = colors ? new Color[vertexCount] : null,
                Uv0 = uv0 ? new Vector4[vertexCount] : null, Uv2 = uv2 ? new Vector4[vertexCount] : null, Uv3 = uv3 ? new Vector4[vertexCount] : null,
            };
            int v = 0, t = 0;
            foreach (Piece p in pieces)
            {
                Data m = p.Mesh;
                var normals = new NormalMatrix(p.Place);
                for (int i = 0; i < m.Vertices.Length; i++)
                {
                    all.Vertices[v + i] = p.Place.MultiplyPoint3x4(m.Vertices[i]);
                    all.Normals[v + i] = normals.Apply(m.Normals[i]);
                    if (m.Tangents != null)
                    {
                        Vector3 n = normals.Apply(m.Tangents[i]);
                        all.Tangents[v + i] = new Vector4(n.x, n.y, n.z, m.Tangents[i].w);   // w = marca de «normal suavizada»
                    }
                    if (colors) all.Colors[v + i] = m.Colors != null ? m.Colors[i] : Color.white;
                    if (m.Uv0 != null) all.Uv0[v + i] = m.Uv0[i];
                    if (m.Uv2 != null) all.Uv2[v + i] = m.Uv2[i];
                    if (m.Uv3 != null) all.Uv3[v + i] = m.Uv3[i];
                }
                for (int i = 0; i < m.Triangles.Length; i += 3)
                {
                    // Una pieza espejada (determinante negativo) da vuelta sus triángulos: se corrige acá.
                    all.Triangles[t + i] = v + m.Triangles[i];
                    all.Triangles[t + i + 1] = v + m.Triangles[normals.Mirrored ? i + 2 : i + 1];
                    all.Triangles[t + i + 2] = v + m.Triangles[normals.Mirrored ? i + 1 : i + 2];
                }
                v += m.Vertices.Length;
                t += m.Triangles.Length;
            }
            return all;
        }

        /// <summary>Lleva normales de una pieza (inversa traspuesta: los marcos y las placas están estirados distinto en cada eje).</summary>
        private readonly struct NormalMatrix
        {
            private readonly Vector3 x, y, z;
            public readonly bool Mirrored;

            public NormalMatrix(Matrix4x4 m)
            {
                Vector3 a = new Vector3(m.m00, m.m10, m.m20), b = new Vector3(m.m01, m.m11, m.m21), c = new Vector3(m.m02, m.m12, m.m22);
                Mirrored = Vector3.Dot(a, Vector3.Cross(b, c)) < 0f;
                float sign = Mirrored ? -1f : 1f;
                x = Vector3.Cross(b, c) * sign;
                y = Vector3.Cross(c, a) * sign;
                z = Vector3.Cross(a, b) * sign;
            }

            public Vector3 Apply(Vector3 n)
            {
                // Sin Vector3.normalized: devuelve cero por debajo de 1e-5, y a escala de milímetros los cofactores son más chicos.
                Vector3 r = x * n.x + y * n.y + z * n.z;
                float length = Mathf.Sqrt(r.x * r.x + r.y * r.y + r.z * r.z);
                return length > 0f ? r / length : Vector3.zero;
            }
        }

        // ---------------------------------------------------------------- Mesh de Unity

        /// <summary>Copia de la malla (todas sus submallas en una).</summary>
        public static Data Read(Mesh mesh)
        {
            Vector4[] Uv(int channel)
            {
                var list = new List<Vector4>();
                mesh.GetUVs(channel, list);
                return list.Count > 0 ? list.ToArray() : null;
            }
            Vector4[] tangents = mesh.tangents;
            Color[] colors = mesh.colors;
            return new Data
            {
                Vertices = mesh.vertices, Normals = mesh.normals, Triangles = mesh.triangles,
                Tangents = tangents.Length > 0 ? tangents : null, Colors = colors.Length > 0 ? colors : null,
                Uv0 = Uv(0), Uv2 = Uv(2), Uv3 = Uv(3),
            };
        }

        /// <summary>Malla nueva, sin guardar (para eso, <see cref="MapBuilder.SaveMesh"/>).</summary>
        public static Mesh Write(string name, Data data)
        {
            var mesh = new Mesh { name = name };
            if (data.Vertices.Length > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(data.Vertices);
            mesh.SetNormals(data.Normals);
            if (data.Colors != null) mesh.SetColors(data.Colors);
            if (data.Uv0 != null) mesh.SetUVs(0, data.Uv0);
            if (data.Uv2 != null) mesh.SetUVs(2, data.Uv2);
            if (data.Uv3 != null) mesh.SetUVs(3, data.Uv3);
            mesh.SetTriangles(data.Triangles, 0);
            if (data.Tangents != null) mesh.SetTangents(data.Tangents);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

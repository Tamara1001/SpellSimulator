using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.World.Ambient
{
    /// <summary>
    /// Mallas low-poly de los objetos que flotan de ambiente (hoja de papel curvada con renglones y libro cerrado), con color
    /// por vertice para StylizedLit y la normal suavizada del contorno de tinta en tangent (w = 2, como LowPolyMesh del mapa).
    /// Se arman una vez al cargar la escena (no en Update).
    /// </summary>
    public static class AmbientMeshes
    {
        /// <summary>Marca de "normal suavizada del contorno" en tangent.w (igual que LowPolyMesh.InkNormalMarker).</summary>
        public const float InkNormalMarker = 2f;

        public static readonly Color Paper = new Color(0.96f, 0.93f, 0.84f);
        public static readonly Color Ink = new Color(0.25f, 0.27f, 0.36f);
        public static readonly Color Pages = new Color(0.93f, 0.88f, 0.76f);

        /// <summary>
        /// Hoja de papel (<paramref name="width"/> x <paramref name="height"/> m) curvada a lo ancho, de dos caras, con
        /// <paramref name="lines"/> renglones de tinta en la cara de arriba. Centrada en el origen, plana en XZ.
        /// </summary>
        public static Mesh Sheet(float width, float height, float curl, int lines)
        {
            var v = new List<Vector3>();
            var c = new List<Color>();
            const int cols = 4;
            float Curl(float x) => curl * (1f - Mathf.Cos((x / width + 0.5f) * Mathf.PI * 2f)) * 0.5f;
            for (int i = 0; i < cols; i++)
            {
                float x0 = -width / 2f + width * i / cols, x1 = -width / 2f + width * (i + 1) / cols;
                Vector3 a = new Vector3(x0, Curl(x0), -height / 2f), b = new Vector3(x1, Curl(x1), -height / 2f);
                Vector3 d = new Vector3(x0, Curl(x0), height / 2f), e = new Vector3(x1, Curl(x1), height / 2f);
                Quad(v, c, a, d, e, b, Paper);   // cara de arriba
                Quad(v, c, a, b, e, d, Paper);   // cara de abajo
            }
            // Renglones: tiras finas apenas por encima de la cara de arriba.
            for (int l = 0; l < lines; l++)
            {
                float z = height * (0.32f - l * 0.64f / Mathf.Max(1, lines - 1));
                float x0 = -width * 0.36f, x1 = width * (l == lines - 1 ? 0.05f : 0.36f);
                const float w = 0.006f, lift = 0.0015f;
                Vector3 a = new Vector3(x0, Curl(x0) + lift, z - w), b = new Vector3(x1, Curl(x1) + lift, z - w);
                Vector3 d = new Vector3(x0, Curl(x0) + lift, z + w), e = new Vector3(x1, Curl(x1) + lift, z + w);
                Quad(v, c, a, d, e, b, Ink);
            }
            return Build("AmbientSheet", v, c);
        }

        /// <summary>Libro cerrado: tapa y contratapa con lomo del color dado y el bloque de hojas. Centrado, acostado en XZ.</summary>
        public static Mesh Book(Vector3 size, Color cover)
        {
            var v = new List<Vector3>();
            var c = new List<Color>();
            float t = size.y * 0.16f;                   // grosor de cada tapa
            Vector3 coverSize = new Vector3(size.x, t, size.z);
            Box(v, c, new Vector3(0f, size.y / 2f - t / 2f, 0f), coverSize, cover);
            Box(v, c, new Vector3(0f, -size.y / 2f + t / 2f, 0f), coverSize, cover);
            Box(v, c, new Vector3(-size.x / 2f + t / 2f, 0f, 0f), new Vector3(t, size.y, size.z), cover * 0.85f);
            // Hojas: un poco mas chicas que las tapas, del lado abierto.
            Box(v, c, new Vector3(t * 0.4f, 0f, 0f), new Vector3(size.x - t * 1.6f, size.y - 2f * t, size.z - t * 1.2f), Pages);
            return Build("AmbientBook", v, c);
        }

        private static void Quad(List<Vector3> v, List<Color> c, Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color color)
        {
            v.Add(a); v.Add(b); v.Add(d);
            v.Add(a); v.Add(d); v.Add(e);
            for (int i = 0; i < 6; i++) c.Add(color);
        }

        private static void Box(List<Vector3> v, List<Color> c, Vector3 center, Vector3 size, Color color)
        {
            Vector3 h = size / 2f;
            Vector3 P(float x, float y, float z) => center + new Vector3(x * h.x, y * h.y, z * h.z);
            color.a = 1f;
            Quad(v, c, P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), color);      // arriba
            Quad(v, c, P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), color);  // abajo
            Quad(v, c, P(-1, -1, 1), P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), color);      // +z
            Quad(v, c, P(1, -1, -1), P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), color);  // -z
            Quad(v, c, P(1, -1, 1), P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), color);      // +x
            Quad(v, c, P(-1, -1, -1), P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), color);  // -x
        }

        private static Mesh Build(string name, List<Vector3> v, List<Color> c)
        {
            var mesh = new Mesh { name = name };
            var tris = new int[v.Count];
            for (int i = 0; i < tris.Length; i++) tris[i] = i;
            mesh.SetVertices(v);
            mesh.SetColors(c);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.SetTangents(InkNormals(v, mesh.normals));
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Normal suavizada (promedio de las caras que comparten posicion) en tangent, con w = InkNormalMarker.</summary>
        public static List<Vector4> InkNormals(List<Vector3> v, Vector3[] normals)
        {
            var sum = new Dictionary<Vector3Int, Vector3>();
            Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 1e4f), Mathf.RoundToInt(p.y * 1e4f), Mathf.RoundToInt(p.z * 1e4f));
            for (int i = 0; i < v.Count; i++)
            {
                var k = Key(v[i]);
                sum.TryGetValue(k, out var s);
                sum[k] = s + normals[i];
            }
            var result = new List<Vector4>(v.Count);
            for (int i = 0; i < v.Count; i++)
            {
                Vector3 n = sum[Key(v[i])];
                n = n.sqrMagnitude > 1e-8f ? n.normalized : normals[i];
                result.Add(new Vector4(n.x, n.y, n.z, InkNormalMarker));
            }
            return result;
        }
    }
}

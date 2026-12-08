using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Malla de las cortinas de las barreras magicas (barreras14; shader <c>SpellSimulator/MagicBarrier</c>). Una tira vertical que sigue
    /// una linea de puntos del pie: cada punto sube su alto. uv0 = (metros a lo largo, metros de alto, alto 0..1, largo 0..1); en un
    /// anillo cerrado el largo vale 0,5 en toda la tira (no hay extremos que apagar). Normales horizontales, perpendiculares a la linea.
    /// Logica pura (tests: MagicCurtainMeshTests); se arma una vez en el editor y se guarda como asset.
    /// </summary>
    public static class MagicCurtainMesh
    {
        /// <summary>Puntos de un arco horizontal con la convencion de TowerBuilder.Polar: (cos a · r, y, sin a · r), angulos en grados.</summary>
        public static Vector3[] Arc(float radius, float fromDeg, float toDeg, float y, int segments)
        {
            segments = Mathf.Max(1, segments);
            var points = new Vector3[segments + 1];
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(fromDeg, toDeg, i / (float)segments) * Mathf.Deg2Rad;
                points[i] = new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius);
            }
            return points;
        }

        /// <summary>Tira de alto fijo.</summary>
        public static Mesh Strip(string name, IReadOnlyList<Vector3> bottom, float height, bool loop)
        {
            var heights = new float[bottom.Count];
            for (int i = 0; i < heights.Length; i++) heights[i] = height;
            return Strip(name, bottom, heights, loop);
        }

        /// <summary>
        /// Tira que sube <paramref name="heights"/>[i] desde cada <paramref name="bottom"/>[i]. Con <paramref name="loop"/> la tira se
        /// cierra sobre el primer punto (que no hay que repetir al final): se agrega una columna repetida para la costura de las uv.
        /// </summary>
        public static Mesh Strip(string name, IReadOnlyList<Vector3> bottom, IReadOnlyList<float> heights, bool loop)
        {
            int n = bottom.Count;
            if (n < 2 || heights.Count != n) throw new System.ArgumentException("hacen falta 2 puntos o mas, con un alto por punto");
            int cols = loop ? n + 1 : n;

            float total = 0f;
            for (int i = 1; i < cols; i++) total += Flat(bottom[i % n] - bottom[i - 1]).magnitude;
            float maxH = 0f;
            for (int i = 0; i < n; i++) maxH = Mathf.Max(maxH, heights[i]);
            if (total <= 0f || maxH <= 0f) throw new System.ArgumentException("la tira no tiene largo o alto");

            var vertices = new List<Vector3>(cols * 2);
            var normals = new List<Vector3>(cols * 2);
            var uvs = new List<Vector4>(cols * 2);
            float along = 0f;
            for (int c = 0; c < cols; c++)
            {
                int i = c % n;
                if (c > 0) along += Flat(bottom[i] - bottom[(c - 1) % n]).magnitude;
                Vector3 normal = Normal(bottom, i, loop);
                float h = heights[i];
                float s = loop ? 0.5f : along / total;
                vertices.Add(bottom[i]);
                vertices.Add(bottom[i] + Vector3.up * h);
                normals.Add(normal);
                normals.Add(normal);
                // Alto normalizado contra el mas alto de la tira: en una reja con arco las puntas bajas terminan antes, sin estirar las runas.
                uvs.Add(new Vector4(along, 0f, 0f, s));
                uvs.Add(new Vector4(along, h, h / maxH, s));
            }

            var triangles = new List<int>((cols - 1) * 6);
            for (int c = 0; c < cols - 1; c++)
            {
                int a = c * 2, b = a + 1, d = a + 2, e = a + 3;
                triangles.Add(a); triangles.Add(b); triangles.Add(e);
                triangles.Add(a); triangles.Add(e); triangles.Add(d);
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>Normal horizontal en el punto i: perpendicular a la direccion media de la linea ahi.</summary>
        private static Vector3 Normal(IReadOnlyList<Vector3> p, int i, bool loop)
        {
            int n = p.Count;
            Vector3 prev = loop ? p[(i - 1 + n) % n] : p[Mathf.Max(0, i - 1)];
            Vector3 next = loop ? p[(i + 1) % n] : p[Mathf.Min(n - 1, i + 1)];
            Vector3 tangent = Flat(next - prev);
            if (tangent.sqrMagnitude < 1e-8f) return Vector3.forward;
            return Vector3.Cross(Vector3.up, tangent.normalized).normalized;
        }
    }
}

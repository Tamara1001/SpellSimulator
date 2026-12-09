using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Mallas low-poly del cinturón de VR (cinturon21), armadas en código: la correa curva (un arco de banda con canto) y un toro
    /// (aros de bronce). Se arman una vez (la correa, de nuevo solo si cambia el radio). Las cuentas de vértices son puras y se
    /// testean en EditMode.
    /// </summary>
    public static class VrBeltMeshes
    {
        /// <summary>Vértices de un arco de <paramref name="segments"/> tramos: 4 caras de banda (2 por anillo cada una) y 2 tapas de 4.</summary>
        public static int ArcVertexCount(int segments) => (segments + 1) * 8 + 8;

        /// <summary>Vértices de un toro.</summary>
        public static int TorusVertexCount(int segments, int sides) => (segments + 1) * (sides + 1);

        /// <summary>
        /// Arco de banda alrededor del eje Y: radio interior <paramref name="radius"/>, alto <paramref name="height"/> (centrado en
        /// y = 0), espesor <paramref name="thickness"/> hacia afuera, de <paramref name="fromDeg"/> a <paramref name="toDeg"/> (0° = +Z,
        /// + hacia +X, como <see cref="VrBeltMath.SlotOffset"/>). Caras planas por lado (normales duras: se ve low-poly).
        /// </summary>
        public static void FillArc(Mesh mesh, float radius, float height, float thickness, float fromDeg, float toDeg, int segments)
        {
            segments = Mathf.Max(1, segments);
            int count = ArcVertexCount(segments);
            var v = new Vector3[count];
            var n = new Vector3[count];
            var uv = new Vector2[count];
            var tris = new int[segments * 4 * 6 + 2 * 6];
            float h = height * 0.5f, outer = radius + thickness;
            int vi = 0, ti = 0;
            // 4 bandas: afuera, adentro, arriba, abajo. Cada una: (segments + 1) pares de vértices.
            // Triángulos en sentido horario visto desde la normal (cara de frente en Unity).
            for (int band = 0; band < 4; band++)
            {
                int start = vi;
                for (int i = 0; i <= segments; i++)
                {
                    float t = (float)i / segments;
                    float a = Mathf.Lerp(fromDeg, toDeg, t) * Mathf.Deg2Rad;
                    var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                    Vector3 p0, p1, normal;
                    switch (band)
                    {
                        case 0: p0 = dir * outer + Vector3.down * h; p1 = dir * outer + Vector3.up * h; normal = dir; break;
                        case 1: p0 = dir * radius + Vector3.up * h; p1 = dir * radius + Vector3.down * h; normal = -dir; break;
                        case 2: p0 = dir * outer + Vector3.up * h; p1 = dir * radius + Vector3.up * h; normal = Vector3.up; break;
                        default: p0 = dir * radius + Vector3.down * h; p1 = dir * outer + Vector3.down * h; normal = Vector3.down; break;
                    }
                    v[vi] = p0; n[vi] = normal; uv[vi] = new Vector2(t, 0f); vi++;
                    v[vi] = p1; n[vi] = normal; uv[vi] = new Vector2(t, 1f); vi++;
                }
                for (int i = 0; i < segments; i++)
                {
                    int a0 = start + i * 2, b0 = a0 + 2;
                    tris[ti++] = a0; tris[ti++] = b0; tris[ti++] = a0 + 1;
                    tris[ti++] = b0; tris[ti++] = b0 + 1; tris[ti++] = a0 + 1;
                }
            }
            // Tapas de los extremos.
            for (int end = 0; end < 2; end++)
            {
                float a = (end == 0 ? fromDeg : toDeg) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                var tangent = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a)); // hacia donde crece el ángulo
                Vector3 normal = end == 0 ? -tangent : tangent;
                int s = vi;
                v[vi++] = dir * radius + Vector3.down * h;
                v[vi++] = dir * radius + Vector3.up * h;
                v[vi++] = dir * outer + Vector3.up * h;
                v[vi++] = dir * outer + Vector3.down * h;
                for (int k = 0; k < 4; k++) { n[s + k] = normal; uv[s + k] = new Vector2(k == 2 || k == 3 ? 1f : 0f, k == 1 || k == 2 ? 1f : 0f); }
                if (end == 0) { tris[ti++] = s; tris[ti++] = s + 2; tris[ti++] = s + 1; tris[ti++] = s; tris[ti++] = s + 3; tris[ti++] = s + 2; }
                else { tris[ti++] = s; tris[ti++] = s + 1; tris[ti++] = s + 2; tris[ti++] = s; tris[ti++] = s + 2; tris[ti++] = s + 3; }
            }
            mesh.Clear();
            mesh.vertices = v;
            mesh.normals = n;
            mesh.uv = uv;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
        }

        /// <summary>Toro en el plano XY (el agujero mira a +Z): radio mayor <paramref name="major"/>, del tubo <paramref name="minor"/>.</summary>
        public static Mesh Torus(float major, float minor, int segments, int sides, string name)
        {
            segments = Mathf.Max(3, segments);
            sides = Mathf.Max(3, sides);
            int count = TorusVertexCount(segments, sides);
            var v = new Vector3[count];
            var n = new Vector3[count];
            var tris = new int[segments * sides * 6];
            int vi = 0;
            for (int i = 0; i <= segments; i++)
            {
                float u = (float)i / segments * Mathf.PI * 2f;
                var ring = new Vector3(Mathf.Cos(u), Mathf.Sin(u), 0f);
                for (int j = 0; j <= sides; j++)
                {
                    float w = (float)j / sides * Mathf.PI * 2f;
                    Vector3 normal = ring * Mathf.Cos(w) + Vector3.forward * Mathf.Sin(w);
                    v[vi] = ring * major + normal * minor;
                    n[vi] = normal;
                    vi++;
                }
            }
            int ti = 0;
            for (int i = 0; i < segments; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a = i * (sides + 1) + j, b = a + sides + 1;
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = a + 1;
                    tris[ti++] = b; tris[ti++] = b + 1; tris[ti++] = a + 1;
                }
            var mesh = new Mesh { name = name };
            mesh.vertices = v;
            mesh.normals = n;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

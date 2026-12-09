using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Mallas low-poly del cinturón de VR (cinturon21), armadas en código: la correa curva (un arco de banda con canto) un toro
    /// (aros de bronce) y, desde cinturon21b, el cuerpo redondeado de las fundas y su tapa curva. Se arman una vez (la correa, de nuevo solo si cambia el radio). Las cuentas de vértices son puras y se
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
        // ---------------------------------------------------------------- fundas (cinturon21b)

        /// <summary>Puntos de cada anillo de la funda: 4 esquinas redondeadas de <paramref name="cornerSegments"/> tramos.</summary>
        public static int PouchLoopCount(int cornerSegments) => 4 * (Mathf.Max(1, cornerSegments) + 1);

        /// <summary>Vértices de la funda: los anillos (rectos + los del fondo redondeado) y los centros de arriba y de abajo.</summary>
        public static int PouchVertexCount(int cornerSegments, int straightRings, int roundRings)
            => PouchLoopCount(cornerSegments) * (Mathf.Max(1, straightRings) + 1 + Mathf.Max(1, roundRings)) + 2;

        /// <summary>
        /// Cuerpo de la funda: rectángulo de esquinas redondeadas (radio <paramref name="corner"/>) que se angosta hacia abajo (a
        /// <paramref name="taper"/> del ancho y la profundidad de arriba) y termina en un fondo redondeado (radio
        /// <paramref name="bottomRadius"/>). Centrada en el origen: de y = -alto/2 a y = alto/2; +Z hacia afuera. Cerrada y convexa,
        /// normales suaves (cuero blando).
        /// </summary>
        public static Mesh Pouch(float width, float height, float depth, float taper, float corner, float bottomRadius,
            int cornerSegments, int straightRings, int roundRings, string name)
        {
            cornerSegments = Mathf.Max(1, cornerSegments);
            straightRings = Mathf.Max(1, straightRings);
            roundRings = Mathf.Max(1, roundRings);
            int loop = PouchLoopCount(cornerSegments), rings = straightRings + 1 + roundRings;
            var v = new Vector3[PouchVertexCount(cornerSegments, straightRings, roundRings)];
            float hwTop = width * 0.5f, hdTop = depth * 0.5f, hwLow = hwTop * taper, hdLow = hdTop * taper;
            bottomRadius = Mathf.Min(bottomRadius, hdLow * 0.9f, height * 0.5f);
            float yLow = -height * 0.5f + bottomRadius;
            int vi = 0;
            for (int r = 0; r < rings; r++)
            {
                float y, hw, hd;
                if (r <= straightRings)
                {
                    float t = (float)r / straightRings;
                    y = Mathf.Lerp(height * 0.5f, yLow, t);
                    hw = Mathf.Lerp(hwTop, hwLow, t);
                    hd = Mathf.Lerp(hdTop, hdLow, t);
                }
                else
                {
                    float a = (float)(r - straightRings) / roundRings * Mathf.PI * 0.5f;
                    float inset = bottomRadius * (1f - Mathf.Cos(a));
                    y = yLow - bottomRadius * Mathf.Sin(a);
                    hw = hwLow - inset;
                    hd = hdLow - inset;
                }
                float c = Mathf.Max(0.0005f, Mathf.Min(corner, hw, hd));
                for (int q = 0; q < 4; q++)
                {
                    // Esquinas en el sentido del ángulo del cinturón (0° = +Z, crece hacia +X).
                    float cx = (q == 0 || q == 1 ? 1f : -1f) * (hw - c), cz = (q == 0 || q == 3 ? 1f : -1f) * (hd - c);
                    for (int s = 0; s <= cornerSegments; s++)
                    {
                        float phi = (q + (float)s / cornerSegments) * Mathf.PI * 0.5f;
                        v[vi++] = new Vector3(cx + c * Mathf.Sin(phi), y, cz + c * Mathf.Cos(phi));
                    }
                }
            }
            int top = vi, bottom = vi + 1;
            v[top] = new Vector3(0f, height * 0.5f, 0f);
            v[bottom] = new Vector3(0f, -height * 0.5f, 0f);

            var tris = new int[(loop * (rings - 1) * 2 + loop * 2) * 3];
            int ti = 0;
            for (int r = 0; r < rings - 1; r++)
                for (int j = 0; j < loop; j++)
                {
                    int j1 = (j + 1) % loop;
                    int up = r * loop, low = (r + 1) * loop;
                    // Horario visto desde afuera (cara de frente en Unity).
                    tris[ti++] = low + j; tris[ti++] = low + j1; tris[ti++] = up + j;
                    tris[ti++] = low + j1; tris[ti++] = up + j1; tris[ti++] = up + j;
                }
            int last = (rings - 1) * loop;
            for (int j = 0; j < loop; j++)
            {
                int j1 = (j + 1) % loop;
                tris[ti++] = top; tris[ti++] = j; tris[ti++] = j1;
                tris[ti++] = bottom; tris[ti++] = last + j1; tris[ti++] = last + j;
            }
            var mesh = new Mesh { name = name };
            mesh.vertices = v;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Puntos del recorrido de la tapa: atrás, la curva del borde y la caída del frente.</summary>
        public static int FlapPathCount(int arcSegments, int frontSegments) => 1 + Mathf.Max(1, arcSegments) + 1 + Mathf.Max(1, frontSegments);

        /// <summary>Vértices de la tapa: 4 caras a lo largo del recorrido (2 por punto cada una) y las 2 puntas de 4.</summary>
        public static int FlapVertexCount(int arcSegments, int frontSegments) => FlapPathCount(arcSegments, frontSegments) * 8 + 8;

        /// <summary>
        /// Tapa de cuero curva: cubre la boca de la funda (a la altura <paramref name="topY"/>, de z = -prof/2 a z = prof/2), dobla
        /// por el borde de afuera con radio <paramref name="bend"/> y cae <paramref name="drop"/> por el frente. Ancho en X
        /// <paramref name="width"/> (centrada), espesor <paramref name="thickness"/>. <paramref name="lift"/> la separa de su recorrido
        /// hacia afuera (para la costura, que va encima). Caras duras entre lados, suaves a lo largo de la curva.
        /// </summary>
        public static Mesh Flap(float width, float depth, float topY, float drop, float bend, float thickness, float lift,
            int arcSegments, int frontSegments, string name)
        {
            arcSegments = Mathf.Max(1, arcSegments);
            frontSegments = Mathf.Max(1, frontSegments);
            int m = FlapPathCount(arcSegments, frontSegments);
            var path = new Vector2[m]; // (y, z)
            var normal = new Vector2[m];
            float front = depth * 0.5f;
            bend = Mathf.Clamp(bend, 0.001f, Mathf.Min(depth, drop) * 0.9f);
            var center = new Vector2(topY - bend, front - bend);
            int p = 0;
            path[p] = new Vector2(topY, -front); normal[p++] = Vector2.right;
            for (int s = 0; s <= arcSegments; s++)
            {
                float a = (float)s / arcSegments * Mathf.PI * 0.5f;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                path[p] = center + dir * bend; normal[p++] = dir;
            }
            float startY = topY - bend, endY = topY - drop;
            for (int s = 1; s <= frontSegments; s++)
            {
                path[p] = new Vector2(Mathf.Lerp(startY, endY, (float)s / frontSegments), front); normal[p++] = Vector2.up;
            }
            for (int i = 0; i < m; i++) path[i] += normal[i] * lift;

            float hw = width * 0.5f, ht = thickness * 0.5f;
            Vector3 Corner(int i, float side, float face)
            {
                Vector2 q = path[i] + normal[i] * (ht * face);
                return new Vector3(hw * side, q.x, q.y);
            }
            var v = new Vector3[FlapVertexCount(arcSegments, frontSegments)];
            var tris = new int[((m - 1) * 4 * 2 + 4) * 3];
            int vi = 0, ti = 0;
            // Bandas: 0 afuera (+normal), 1 adentro, 2 lado +X, 3 lado -X. Cada una: (a, b) por punto.
            for (int band = 0; band < 4; band++)
            {
                int start = vi;
                for (int i = 0; i < m; i++)
                {
                    switch (band)
                    {
                        case 0: v[vi++] = Corner(i, -1f, 1f); v[vi++] = Corner(i, 1f, 1f); break;
                        case 1: v[vi++] = Corner(i, -1f, -1f); v[vi++] = Corner(i, 1f, -1f); break;
                        case 2: v[vi++] = Corner(i, 1f, -1f); v[vi++] = Corner(i, 1f, 1f); break;
                        default: v[vi++] = Corner(i, -1f, -1f); v[vi++] = Corner(i, -1f, 1f); break;
                    }
                }
                for (int i = 0; i < m - 1; i++)
                {
                    int a0 = start + i * 2, a1 = a0 + 1, b0 = a0 + 2, b1 = a0 + 3;
                    switch (band)
                    {
                        case 0: tris[ti++] = a0; tris[ti++] = b0; tris[ti++] = a1; tris[ti++] = a1; tris[ti++] = b0; tris[ti++] = b1; break;
                        case 1: tris[ti++] = a0; tris[ti++] = a1; tris[ti++] = b0; tris[ti++] = a1; tris[ti++] = b1; tris[ti++] = b0; break;
                        case 2: tris[ti++] = a0; tris[ti++] = a1; tris[ti++] = b0; tris[ti++] = a1; tris[ti++] = b1; tris[ti++] = b0; break;
                        default: tris[ti++] = a0; tris[ti++] = b0; tris[ti++] = a1; tris[ti++] = a1; tris[ti++] = b0; tris[ti++] = b1; break;
                    }
                }
            }
            // Puntas: atrás (mira a -recorrido) y abajo (mira a +recorrido).
            for (int end = 0; end < 2; end++)
            {
                int i = end == 0 ? 0 : m - 1, s = vi;
                v[vi++] = Corner(i, -1f, 1f); v[vi++] = Corner(i, 1f, 1f); v[vi++] = Corner(i, -1f, -1f); v[vi++] = Corner(i, 1f, -1f);
                if (end == 0) { tris[ti++] = s; tris[ti++] = s + 1; tris[ti++] = s + 2; tris[ti++] = s + 1; tris[ti++] = s + 3; tris[ti++] = s + 2; }
                else { tris[ti++] = s; tris[ti++] = s + 2; tris[ti++] = s + 1; tris[ti++] = s + 1; tris[ti++] = s + 2; tris[ti++] = s + 3; }
            }
            var mesh = new Mesh { name = name };
            mesh.vertices = v;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using SpellSimulator.Rendering;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Constructor de mallas low-poly: cada triangulo tiene sus propios vertices (normal plana) y un color. Las
    /// primitivas (prisma, cono, caja, anillo) se agregan con una matriz para ubicarlas.
    /// </summary>
    public class LowPolyMesh
    {
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Color> colors = new List<Color>();
        private readonly List<int> detailIds = new List<int>();
        private readonly List<int> triangles = new List<int>();
        private readonly List<int> submeshStarts = new List<int> { 0 };
        private readonly List<int> glassTriangles = new List<int>();
        private bool glass;

        private readonly List<Vector4> data = new List<Vector4>();
        private readonly List<Vector3> grains = new List<Vector3>();
        private int forcedDetail = -1;
        private Vector3 forcedGrain = Vector3.zero;
        private static readonly Dictionary<Vector3Int, Vector3> smoothNormals = new Dictionary<Vector3Int, Vector3>();

        /// <summary>Marca en tangent.w de "normal suavizada del contorno" (las mallas sin ella traen 0 o 1).</summary>
        public const float InkNormalMarker = 2f;
        private const float PositionQuantum = 1e4f;

        public int TriangleCount => (triangles.Count + glassTriangles.Count) / 3;

        /// <summary>
        /// Marca en UV0.w de los vertices de vidrio (luz24): asi LanternGlassSetup reconoce la submalla de vidrio de los faroles y le
        /// pone el material transparente, aunque la malla se haya armado junto con otras piezas.
        /// </summary>
        public const float GlassMarker = -7.25f;

        /// <summary>
        /// Lo que se agregue hasta <see cref="EndGlass"/> va a la submalla de vidrio, siempre la ultima de la malla (luz24: vidrio de los
        /// faroles). Quien arma el renderer pone un solo material; el Build le suma el del vidrio (LanternGlassSetup).
        /// </summary>
        public void BeginGlass() => glass = true;

        /// <summary>Vuelve a la submalla normal.</summary>
        public void EndGlass() => glass = false;

        /// <summary>
        /// Todas las normales hacia arriba (vegetacion baja: pastitos y flores se iluminan igual que el piso del que salen,
        /// en vez de como hojas verticales). El contorno de tinta no se usa en esas mallas.
        /// </summary>
        public bool UpNormals;

        /// <summary>Lo que se agregue desde aca va en una submalla nueva (p. ej. la copa de un arbol, aparte del tronco).</summary>
        public void NextSubmesh()
        {
            if (submeshStarts[submeshStarts.Count - 1] != triangles.Count) submeshStarts.Add(triangles.Count);
        }

        /// <summary>Fuerza un id de detalle de DetailClassifier para los triangulos agregados hasta llamar a ClearDetail.</summary>
        public void SetDetail(int id) => forcedDetail = id;

        /// <summary>Vuelve a la clasificacion automatica de detalle por color de vertice.</summary>
        public void ClearDetail() => forcedDetail = -1;

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            int i = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            colors.Add(color); colors.Add(color); colors.Add(color);
            detailIds.Add(forcedDetail); detailIds.Add(forcedDetail); detailIds.Add(forcedDetail);
            grains.Add(forcedGrain); grains.Add(forcedGrain); grains.Add(forcedGrain);
            List<int> target = glass ? glassTriangles : triangles;
            target.Add(i); target.Add(i + 1); target.Add(i + 2);
            if (glass)
            {
                while (data.Count < i) data.Add(Vector4.zero);
                var mark = new Vector4(0f, 0f, 0f, GlassMarker);
                data.Add(mark); data.Add(mark); data.Add(mark);
            }
        }

        /// <summary>Triangulo con un color por vertice (p. ej. pasto oscuro en la base y claro en la punta).</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc)
        {
            Tri(a, b, c, ca);
            colors[colors.Count - 2] = cb;
            colors[colors.Count - 1] = cc;
        }

        /// <summary>Triangulo con un dato extra por cara (va al canal UV0 como Vector4; p. ej. pesos de superficie).</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color color, Vector4 extra)
        {
            while (data.Count < vertices.Count) data.Add(Vector4.zero);
            Tri(a, b, c, color);
            data.Add(extra); data.Add(extra); data.Add(extra);
        }

        /// <summary>Triangulo con un UV0 por vertice (caras con textura: xy = uv, z = 1).</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color color, Vector4 uvA, Vector4 uvB, Vector4 uvC)
        {
            Tri(a, b, c, color, uvA);
            data[data.Count - 2] = uvB;
            data[data.Count - 1] = uvC;
        }

        /// <summary>Cuadrilatero a-b-c-d en sentido horario visto desde afuera.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            Tri(a, b, c, color);
            Tri(a, c, d, color);
        }

        /// <summary>Caja centrada en el origen local con tamaño size, transformada por m.</summary>
        public void Box(Matrix4x4 m, Vector3 size, Color color, Color? top = null)
        {
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => m.MultiplyPoint3x4(new Vector3(x * h.x, y * h.y, z * h.z));
            Color t = top ?? color;
            Vector3 prevGrain = forcedGrain;
            Vector3 axis = size.x >= size.y && size.x >= size.z ? Vector3.right : (size.z >= size.y ? Vector3.forward : Vector3.up);
            forcedGrain = m.MultiplyVector(axis).normalized;
            Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), t);       // arriba
            Quad(P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), color); // abajo
            Quad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), color); // -z
            Quad(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), color);    // +z
            Quad(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), color); // -x
            Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), color);    // +x
            forcedGrain = prevGrain;
        }

        /// <summary>Tronco de cono (prisma si r0 == r1) sobre el eje Y, de y0 a y1, con n lados.</summary>
        public void Frustum(Matrix4x4 m, float r0, float r1, float y0, float y1, int sides, Color color, bool capTop = true, bool capBottom = false)
        {
            Vector3 prevGrain = forcedGrain;
            forcedGrain = m.MultiplyVector(Vector3.up).normalized;
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 b0 = m.MultiplyPoint3x4(new Vector3(Mathf.Cos(a0) * r0, y0, Mathf.Sin(a0) * r0));
                Vector3 b1 = m.MultiplyPoint3x4(new Vector3(Mathf.Cos(a1) * r0, y0, Mathf.Sin(a1) * r0));
                Vector3 t0 = m.MultiplyPoint3x4(new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1));
                Vector3 t1 = m.MultiplyPoint3x4(new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1));
                if (r1 > 1e-4f) Quad(b0, t0, t1, b1, color);
                else Tri(b0, t0, b1, color);
                if (capTop && r1 > 1e-4f) Tri(m.MultiplyPoint3x4(new Vector3(0, y1, 0)), t1, t0, color);
                if (capBottom) Tri(m.MultiplyPoint3x4(new Vector3(0, y0, 0)), b0, b1, color);
            }
            forcedGrain = prevGrain;
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            for (int i = 0; i < colors.Count; i++)
            {
                int id = detailIds[i];
                colors[i] = id >= 0 ? DetailClassifier.TagWith(colors[i], id) : DetailClassifier.Tag(colors[i]);
            }
            mesh.SetColors(colors);
            if (data.Count > 0)
            {
                while (data.Count < vertices.Count) data.Add(Vector4.zero);
                mesh.SetUVs(0, data);
            }
            mesh.SetUVs(2, DetailGrain.ComputeUVs(vertices, grains, GrainFallback()));
            mesh.subMeshCount = submeshStarts.Count + (glassTriangles.Count > 0 ? 1 : 0);
            for (int s = 0; s < submeshStarts.Count; s++)
            {
                int start = submeshStarts[s], end = s + 1 < submeshStarts.Count ? submeshStarts[s + 1] : triangles.Count;
                mesh.SetTriangles(triangles.GetRange(start, end - start), s);
            }
            if (glassTriangles.Count > 0) mesh.SetTriangles(glassTriangles, submeshStarts.Count);
            mesh.RecalculateNormals();
            if (UpNormals)
            {
                var up = new Vector3[vertices.Count];
                for (int i = 0; i < up.Length; i++) up[i] = Vector3.up;
                mesh.normals = up;
            }
            mesh.SetTangents(InkNormals(mesh.normals));
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Normal suavizada para el contorno de tinta (casco invertido de StylizedLit): promedio de las normales de cara de los
        /// vertices que comparten posicion. Va en el canal tangent (w = InkNormalMarker) porque el static batching lo rota
        /// junto con la malla; un canal UV quedaria en el espacio de la malla y apuntaria mal en muebles girados.
        /// </summary>
        private List<Vector4> InkNormals(Vector3[] normals)
        {
            smoothNormals.Clear();
            for (int i = 0; i < vertices.Count; i++)
            {
                var key = Quantize(vertices[i]);
                smoothNormals.TryGetValue(key, out var sum);
                smoothNormals[key] = sum + normals[i];
            }
            var tangents = new List<Vector4>(vertices.Count);
            for (int i = 0; i < vertices.Count; i++)
            {
                Vector3 n = smoothNormals[Quantize(vertices[i])];
                n = n.sqrMagnitude > 1e-8f ? n.normalized : normals[i];
                tangents.Add(new Vector4(n.x, n.y, n.z, InkNormalMarker));
            }
            return tangents;
        }

        private static Vector3Int Quantize(Vector3 p) =>
            new Vector3Int(Mathf.RoundToInt(p.x * PositionQuantum), Mathf.RoundToInt(p.y * PositionQuantum), Mathf.RoundToInt(p.z * PositionQuantum));

        /// <summary>Eje de veta para las caras horizontales sin pieza propia: el lado horizontal mas largo de la malla.</summary>
        private Vector3 GrainFallback()
        {
            if (vertices.Count == 0) return Vector3.right;
            var b = new Bounds(vertices[0], Vector3.zero);
            for (int i = 1; i < vertices.Count; i++) b.Encapsulate(vertices[i]);
            return b.size.x >= b.size.z ? Vector3.right : Vector3.forward;
        }

        /// <summary>Variacion de color determinista (para que cada cara no sea identica).</summary>
        public static Color Jitter(Color c, float amount, int seed)
        {
            float k = 1f + (Mathf.PerlinNoise(seed * 0.173f, seed * 0.311f) - 0.5f) * 2f * amount;
            return new Color(c.r * k, c.g * k, c.b * k, c.a);
        }
    }
}

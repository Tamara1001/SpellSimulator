using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// [VR] Malla de una hoja que se pasa y se dobla mientras se la arrastra (hojear18). Una grilla de <see cref="Columns"/> x
    /// <see cref="Rows"/> en el espacio del lomo: x desde el lomo hacia el borde libre, y centrada, la cara de adelante mira a -Z
    /// cuando la hoja esta apoyada (angulo 0) y gira hacia -Z al levantarse. Dos submallas: 0 = frente, 1 = dorso (cada una con su
    /// material). Todo pre-alocado: <see cref="Pose"/> no aloca y se puede llamar cada cuadro.
    /// </summary>
    public sealed class PageLeafMesh
    {
        public const int Columns = 14, Rows = 6;
        private const float Gap = 0.0004f; // separacion frente / dorso (sin parpadeo entre las dos caras)

        private readonly Mesh mesh;
        private readonly Vector3[] vertices, normals;
        private readonly float width, height;
        private float lastTip = -1f, lastGrab, lastSpread;
        private bool lastForward;

        public Mesh Mesh => mesh;

        public PageLeafMesh(string name, float width, float height)
        {
            this.width = width;
            this.height = height;
            int perSide = (Columns + 1) * (Rows + 1);
            vertices = new Vector3[perSide * 2];
            normals = new Vector3[perSide * 2];
            var uv = new Vector2[perSide * 2];
            for (int j = 0; j <= Rows; j++)
                for (int i = 0; i <= Columns; i++)
                {
                    int k = Index(i, j);
                    float u = i / (float)Columns, v = j / (float)Rows;
                    uv[k] = new Vector2(u, v);
                    uv[k + perSide] = new Vector2(1f - u, v); // el dorso visto desde atras: el lomo queda a la derecha
                }
            var front = new int[Columns * Rows * 6];
            var back = new int[Columns * Rows * 6];
            int t = 0;
            for (int j = 0; j < Rows; j++)
                for (int i = 0; i < Columns; i++)
                {
                    int a = Index(i, j), b = Index(i + 1, j), c = Index(i, j + 1), d = Index(i + 1, j + 1);
                    // Frente (mira a -Z apoyada): horario visto desde -Z.
                    front[t] = a; front[t + 1] = c; front[t + 2] = b;
                    front[t + 3] = b; front[t + 4] = c; front[t + 5] = d;
                    back[t] = a + perSide; back[t + 1] = b + perSide; back[t + 2] = c + perSide;
                    back[t + 3] = b + perSide; back[t + 4] = d + perSide; back[t + 5] = c + perSide;
                    t += 6;
                }
            mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            Pose(0f, 0f, true, 0f);
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(front, 0);
            mesh.SetTriangles(back, 1);
            mesh.RecalculateBounds();
        }

        private static int Index(int i, int j) => j * (Columns + 1) + i;

        /// <summary>
        /// Dobla la hoja: el borde llevado a <paramref name="tip"/> grados (0 apoyada, 180 pasada) desde la altura <paramref name="grab"/>
        /// (-1 abajo .. 1 arriba), yendo hacia 180 si <paramref name="forward"/>. <paramref name="spread"/> = inclinacion de las paginas
        /// (libro en V); 0 en un cuaderno plano.
        /// </summary>
        public void Pose(float tip, float grab, bool forward, float spread)
        {
            if (tip == lastTip && grab == lastGrab && forward == lastForward && spread == lastSpread) return;
            lastTip = tip; lastGrab = grab; lastForward = forward; lastSpread = spread;
            int perSide = (Columns + 1) * (Rows + 1);
            float segment = width / Columns;
            for (int j = 0; j <= Rows; j++)
            {
                float v = -1f + 2f * j / Rows;
                float y = v * height * 0.5f;
                float x = 0f, z = 0f;
                for (int i = 0; i <= Columns; i++)
                {
                    if (i > 0)
                    {
                        // Cada tramo sigue el angulo de su mitad: la hoja se curva sin quebrarse.
                        float mid = PageFlipMath.DisplayAngle(PageFlipMath.SegmentAngle(tip, (i - 0.5f) / Columns, v, grab, forward), spread) * Mathf.Deg2Rad;
                        x += segment * Mathf.Cos(mid);
                        z -= segment * Mathf.Sin(mid);
                    }
                    float at = PageFlipMath.DisplayAngle(PageFlipMath.SegmentAngle(tip, i / (float)Columns, v, grab, forward), spread) * Mathf.Deg2Rad;
                    var n = new Vector3(-Mathf.Sin(at), 0f, -Mathf.Cos(at));
                    int k = Index(i, j);
                    var p = new Vector3(x, y, z);
                    vertices[k] = p + n * (Gap * 0.5f);
                    normals[k] = n;
                    vertices[k + perSide] = p - n * (Gap * 0.5f);
                    normals[k + perSide] = -n;
                }
            }
            if (mesh == null) return; // primera pose, desde el constructor
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.RecalculateBounds();
        }

        public void Destroy()
        {
            if (mesh != null) Object.Destroy(mesh);
        }
    }
}

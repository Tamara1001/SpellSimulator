using UnityEngine;
using SpellSimulator.World.Map;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Lógica pura del suelo blando (destrucción estilo C, Tamara 2026-12-08: «que se sienta el impacto … perforar el piso con un hechizo»):
    /// la forma del cráter, el tope de profundidad, dónde se puede hundir el suelo, la grilla de trozos y la malla fina de cada trozo.
    /// La usa <see cref="SoftGround"/>. Debe coincidir con la malla de MapBuilder.BuildTerrain (celdas de 2,5 m desde -HalfSize).
    /// </summary>
    public static class SoftGroundMath
    {
        /// <summary>Celda de la malla del suelo (m): MapBuilder.BuildTerrain.</summary>
        public const float Cell = 2.5f;
        /// <summary>Celdas por lado de un trozo: 4 × 2,5 = 10 m.</summary>
        public const int CellsPerChunk = 4;
        public const float ChunkSize = Cell * CellsPerChunk;
        /// <summary>Cuadrados finos por celda (paso 0,5 m) y por lado del trozo (20: 800 triángulos).</summary>
        public const int FinePerCell = 5;
        public const int FinePerChunk = FinePerCell * CellsPerChunk;
        public const float FineStep = Cell / FinePerCell;
        /// <summary>Vértices por lado de la grilla fina de un trozo.</summary>
        public const int FineVerts = FinePerChunk + 1;

        /// <summary>Lo más hondo que llega el suelo (m, D7: nunca un hueco de más de 1 m) y lo más alto que sube un montículo.</summary>
        public const float MaxDepth = 1f, MaxRaise = 0.6f;
        /// <summary>El borde levantado del cráter: alto relativo a la hondura y dónde cae (en radios).</summary>
        public const float RimHeight = 0.18f, RimAt = 1.05f, RimWidth = 0.22f;
        /// <summary>Hasta dónde llega lo que toca un cráter (en radios): el borde termina antes.</summary>
        public const float Reach = 1.6f;

        /// <summary>Celdas por lado de la malla del suelo (84 con 104 m de medio lado).</summary>
        public static int CellsPerSide => Mathf.CeilToInt(ValleyShape.HalfSize * 2f / Cell);
        /// <summary>Trozos por lado (21).</summary>
        public static int ChunksPerSide => (CellsPerSide + CellsPerChunk - 1) / CellsPerChunk;

        /// <summary>
        /// Cuánto sube (+) o baja (−) el suelo a <paramref name="r"/> m del centro de un cráter de radio <paramref name="radius"/> y hondura
        /// <paramref name="depth"/> (negativa = montículo): cuenco redondeado (1 − t²)² y un borde levantado apenas afuera. 0 desde
        /// <see cref="Reach"/> radios.
        /// </summary>
        public static float CraterOffset(float r, float radius, float depth)
        {
            if (radius <= 0f || depth == 0f) return 0f;
            float t = r / radius;
            if (t >= Reach) return 0f;
            float bowl = t < 1f ? (1f - t * t) * (1f - t * t) : 0f;
            if (depth < 0f) return -depth * bowl;   // montículo: domo sin borde
            float rim = Mathf.Exp(-((t - RimAt) / RimWidth) * ((t - RimAt) / RimWidth)) * RimHeight;
            // El borde se apaga suave hacia Reach para que no quede un escalón.
            rim *= 1f - Smooth01((t - 1.25f) / (Reach - 1.25f));
            return depth * (rim - bowl);
        }

        /// <summary>Suma un cambio al corrimiento de un vértice, con los topes de hondura y de montículo.</summary>
        public static float Accumulate(float current, float delta) => Mathf.Clamp(current + delta, -MaxDepth, MaxRaise);

        /// <summary>Acerca el corrimiento a 0 (el suelo se rellena), como mucho <paramref name="step"/> m.</summary>
        public static float Relax(float current, float step) => Mathf.MoveTowards(current, 0f, Mathf.Max(0f, step));

        /// <summary>
        /// ¿Se puede hundir el suelo en (x, z)? No en caminos, agua y su orilla, la colina de la torre, el campo del centro, la montaña ni
        /// fuera del valle. Lo que tenga objetos fijos cerca lo filtra <see cref="SoftGround"/> con la física.
        /// </summary>
        public static bool Allowed(float x, float z, float radius)
        {
            var p = new Vector2(x, z);
            if (p.magnitude > ValleyShape.PlayableRadius - 6f - radius) return false;           // montaña y lomas del pie
            if (Vector2.Distance(p, ValleyShape.TowerCenter) < ValleyShape.HillRadius + radius) return false;   // torre y su colina
            if (ValleyShape.LakeFactor(x, z) < 1.45f) return false;                               // lago y playa
            if (ValleyShape.RiverDistance(x, z) < ValleyShape.RiverHalfWidth + 4f + radius) return false;      // arroyo y cascada
            if (ValleyShape.PathDistance(x, z) < ValleyShape.PathWidth + radius) return false;    // caminos (piso duro)
            return true;
        }

        /// <summary>Trozo (columna, fila) que contiene el punto (x, z).</summary>
        public static Vector2Int ChunkOf(float x, float z)
        {
            int n = ChunksPerSide;
            int cx = Mathf.Clamp(Mathf.FloorToInt((x + ValleyShape.HalfSize) / ChunkSize), 0, n - 1);
            int cz = Mathf.Clamp(Mathf.FloorToInt((z + ValleyShape.HalfSize) / ChunkSize), 0, n - 1);
            return new Vector2Int(cx, cz);
        }

        /// <summary>Esquina (x, z) mínima de un trozo.</summary>
        public static Vector2 ChunkOrigin(int cx, int cz) => new Vector2(cx * ChunkSize - ValleyShape.HalfSize, cz * ChunkSize - ValleyShape.HalfSize);

        /// <summary>Índice de celda (i, j) del suelo que contiene (x, z); i a lo largo de x.</summary>
        public static Vector2Int CellOf(float x, float z)
        {
            int n = CellsPerSide;
            return new Vector2Int(Mathf.Clamp(Mathf.FloorToInt((x + ValleyShape.HalfSize) / Cell), 0, n - 1),
                                  Mathf.Clamp(Mathf.FloorToInt((z + ValleyShape.HalfSize) / Cell), 0, n - 1));
        }

        /// <summary>
        /// Diagonal de la celda (i, j) como en MapBuilder.BuildTerrain: true = de (x0, z0) a (x1, z1); false = de (x0, z1) a (x1, z0).
        /// La malla fina parte cada cuadrado con la misma diagonal que su celda, así ningún triángulo fino cruza la diagonal gruesa.
        /// </summary>
        public static bool MainDiagonal(int i, int j) => ((i + j) & 1) == 0;

        /// <summary>
        /// Coordenadas baricéntricas de p en el triángulo (a, b, c) del plano xz. Devuelve false si el triángulo es degenerado.
        /// </summary>
        public static bool Barycentric(Vector2 p, Vector2 a, Vector2 b, Vector2 c, out Vector3 w)
        {
            Vector2 v0 = b - a, v1 = c - a, v2 = p - a;
            float den = v0.x * v1.y - v1.x * v0.y;
            if (Mathf.Abs(den) < 1e-8f) { w = new Vector3(1f, 0f, 0f); return false; }
            float wb = (v2.x * v1.y - v1.x * v2.y) / den;
            float wc = (v0.x * v2.y - v2.x * v0.y) / den;
            w = new Vector3(1f - wb - wc, wb, wc);
            return true;
        }

        /// <summary>¿Las baricéntricas caen dentro del triángulo (con tolerancia)?</summary>
        public static bool Inside(Vector3 w, float eps = 1e-4f) => w.x >= -eps && w.y >= -eps && w.z >= -eps;

        /// <summary>Cuánto de tierra lleva una cara hundida (o levantada) <paramref name="offset"/> m: 0 casi sin tocar, 1 desde 0,35 m.</summary>
        public static float DirtAmount(float offset) => Smooth01((Mathf.Abs(offset) - 0.04f) / 0.31f);

        // ---------------------------------------------------------------- tamaños de cada golpe (fisica-suelo2)

        /// <summary>Impulso (kg·m/s) desde el que una roca que cae o pega en el suelo hunde un cráter (como el corte del puente).</summary>
        public const float MinImpactImpulse = 600f;

        /// <summary>Cráter de una roca: radio 0,8-1,6 m y hondura 0,15-0,5 m, crecen con el impulso del golpe.</summary>
        public static void ImpactCrater(float impulse, out float radius, out float depth)
        {
            radius = Mathf.Clamp(0.5f + impulse / 1500f, 0.8f, 1.6f);
            depth = Mathf.Clamp(impulse / 2500f, 0.15f, 0.5f);
        }

        /// <summary>Cráter del signo crush con tierra hacia el piso: más ancho y hondo que un golpe. <paramref name="area"/> = radio de la esfera del crush.</summary>
        public static void CrushCrater(float area, float strength, out float radius, out float depth)
        {
            radius = Mathf.Clamp(area * 0.6f, 1f, 2.2f);
            depth = Mathf.Clamp(0.45f + 0.15f * Mathf.Min(strength, 3f), 0.5f, 0.9f);
        }

        /// <summary>Montículo del crush invertido (re-forma) con tierra hacia el piso: radio 0,9-1,8 m, alto 0,3-0,6 m.</summary>
        public static void Mound(float area, float strength, out float radius, out float height)
        {
            radius = Mathf.Clamp(area * 0.5f, 0.9f, 1.8f);
            height = Mathf.Clamp(0.3f + 0.1f * Mathf.Min(strength, 3f), 0.3f, 0.6f);
        }

        /// <summary>
        /// Cuánto se corre el pasto sobre un suelo corrido <paramref name="offset"/> m (copia de StylizedLit.shader, ApplyAmbientSway): lo
        /// sigue y, donde ya es tierra, se entierra medio metro.
        /// </summary>
        public static float GrassShift(float offset) => offset - 0.5f * Mathf.Clamp01((Mathf.Abs(offset) - 0.04f) / 0.15f);

        /// <summary>Texels por lado de la textura del suelo corrido (uno por vértice fino: 421).</summary>
        public static int SoftTexSize => ChunksPerSide * FinePerChunk + 1;

        /// <summary>Rectángulo de esa textura para el shader (minX, minZ, 1/lado, 1/lado): el centro del texel i cae en el vértice fino i.</summary>
        public static Vector4 SoftTexRect()
        {
            float min = -ValleyShape.HalfSize - FineStep * 0.5f, size = SoftTexSize * FineStep;
            return new Vector4(min, min, 1f / size, 1f / size);
        }

        private static float Smooth01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}

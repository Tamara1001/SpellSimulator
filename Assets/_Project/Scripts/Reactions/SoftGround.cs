using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using SpellSimulator.World;
using SpellSimulator.World.Map;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Suelo blando (destrucción estilo C, Tamara 2026-12-08: «que se sienta el impacto … perforar el piso con un hechizo»): un golpe de
    /// tierra hunde un cráter redondeado en el pasto del valle, con borde levantado, escombros y polvo. Reemplaza las zonas de bloques
    /// de F3. No en caminos, agua, montaña, la torre ni cerca de objetos fijos (casas, árboles, carteles, tutoriales): ahí queda la marca.
    /// <para>Cómo, sin regenerar el mapa (sin Build): al cargar la escena el collider del suelo se parte en trozos de 10 m y el suelo se
    /// dibuja con una copia de su malla. El trozo que recibe un golpe pasa a una malla fina de 0,5 m (800 triángulos, mismos colores y
    /// pesos de textura que la gruesa), se deforma y recalcula solo su collider (como mucho <see cref="MaxBakesPerFrame"/> por frame).
    /// Nunca más hondo que 1 m (D7). Se rellena solo despacio (<see cref="Regrowth"/>, nunca con el jugador adentro) y de golpe con
    /// <see cref="MagicWorld.WorldReset"/>; cuando un trozo queda plano vuelve a la malla gruesa. Tope de <see cref="MaxFineChunks"/>
    /// trozos finos: con más, el golpe deja la marca de siempre. Por red viaja el evento «cráter» (NetEffectsSync, D2).</para>
    /// </summary>
    public sealed class SoftGround : MonoBehaviour
    {
        public const int MaxFineChunks = 12;
        /// <summary>Colliders de trozo fino que se recocinan por cuadro (fase B: 1, antes 2; el trozo grueso sigue hasta que el fino está).</summary>
        public const int MaxBakesPerFrame = 1;
        /// <summary>
        /// Velocidad del relleno (m/s) y cada cuánto se revisa. Fase B: cada 0,5 s (antes 0,25): la misma velocidad en pasos del doble,
        /// así los 12 trozos se recocinan la mitad de veces mientras se rellenan.
        /// </summary>
        public const float RefillSpeed = 0.25f, RegrowTick = 0.5f;
        /// <summary>Escombros de tierra que suelta un cráter como mucho (el tope común es del DebrisPool).</summary>
        public const int MaxDebrisPerCrater = 4;
        /// <summary>Cráteres que se recuerdan para quien entra tarde a la partida.</summary>
        public const int MaxLog = 32;

        public static SoftGround Instance { get; private set; }

        /// <summary>(punto, radio, hondura) de cada cráter que hizo esta máquina por su cuenta: la red lo reparte.</summary>
        public static event System.Action<Vector3, float, float> Cratered;

        public readonly struct Record
        {
            public readonly Vector3 Point;
            public readonly float Radius, Depth;
            public Record(Vector3 p, float r, float d) { Point = p; Radius = r; Depth = d; }
        }

        private static readonly List<Record> log = new List<Record>(MaxLog);
        /// <summary>Cráteres vivos (para mandarle a quien entra tarde).</summary>
        public static IReadOnlyList<Record> Log => log;

        private sealed class Fine
        {
            public int Index, Cx, Cz;
            public Vector2 Origin;
            public GameObject Go;
            public Mesh Mesh, ColMesh;
            public MeshCollider Col;
            public float[] BaseH, Off;
            public Vector3[] BaseN;
            public Color[] FaceC;
            public Vector4[] FaceUv;
            public Vector3[] V, N, ColV;
            public Color[] C;
            public Vector4[] Uv;
            public bool Baked, TrisSet;
        }

        private static int Grid => SoftGroundMath.FineVerts;
        private static int G(int a, int b) => a * SoftGroundMath.FineVerts + b;
        private static int[] fineTris, colTris;

        private Vector3[] srcV, srcN;
        private Color[] srcC;
        private Vector4[] srcUv;
        private int[] srcT;
        private int[] cellTri;           // por celda: el primer índice (en srcT) de sus 2 triángulos
        private int[] ordered, chunkStart, chunkCount;
        private bool[] holed;
        private readonly List<int> renderTris = new List<int>(1 << 16);
        private Mesh renderMesh;
        private MeshCollider[] chunkCols;
        private Fine[] fine;
        private readonly List<Fine> active = new List<Fine>(MaxFineChunks);
        private readonly List<Fine> pendingBake = new List<Fine>(MaxFineChunks);
        private readonly Collider[] overlap = new Collider[32];
        private Material material;
        private ShadowCastingMode shadows;
        private bool receiveShadows;
        private float lastDig = float.NegativeInfinity, nextTick;
        // fisica-suelo2: el corrimiento del suelo en una textura (un texel por vértice fino) para que el pasto siga el cráter y se entierre
        // (StylizedLit.shader, ApplyAmbientSway). Se sube a la GPU como mucho una vez por frame y solo si cambió.
        private static readonly int SoftTexId = Shader.PropertyToID("_SoftGroundTex"), SoftRectId = Shader.PropertyToID("_SoftGroundRect"),
            SoftOnId = Shader.PropertyToID("_SoftGroundOn");
        private Texture2D softTex;
        private ushort[] softData;
        private bool softDirty;

        public int FineChunks => active.Count;
        /// <summary>optim27a (C1): los colliders de los trozos vinieron hechos del Build (no se cocinaron al cargar).</summary>
        public bool PrebuiltColliders { get; private set; }

        // ------------------------------------------------------------------ armado

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Setup();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Setup();

        /// <summary>Prepara el suelo del mapa si la escena lo tiene y todavía no está.</summary>
        public static void Setup()
        {
            if (Instance != null) return;
            var terrain = GameObject.Find(BlockTerrainZone.TerrainName);
            if (terrain == null || terrain.GetComponent<GroundSurface>() == null) return;
            var col = terrain.GetComponent<MeshCollider>();
            var rend = terrain.GetComponent<MeshRenderer>();
            if (col == null || col.sharedMesh == null || rend == null || !col.enabled || !rend.enabled) return;   // otra cosa ya lo tocó
            if (!col.sharedMesh.isReadable) { Debug.LogWarning("[Suelo] la malla del suelo no se puede leer: sin suelo blando."); return; }
            var ground = terrain.AddComponent<SoftGround>();
            ground.Build(col, rend);
        }

        private void Build(MeshCollider col, MeshRenderer rend)
        {
            Instance = this;
            log.Clear();   // sin recarga de dominio, lo estatico sobrevive entre corridas
            material = rend.sharedMaterial;
            shadows = rend.shadowCastingMode;
            receiveShadows = rend.receiveShadows;
            Mesh src = col.sharedMesh;
            srcV = src.vertices;
            srcN = src.normals;
            srcC = src.colors;
            var uvs = new List<Vector4>(srcV.Length);
            src.GetUVs(0, uvs);
            srcUv = uvs.Count == srcV.Length ? uvs.ToArray() : new Vector4[srcV.Length];
            if (srcN.Length != srcV.Length) { srcN = new Vector3[srcV.Length]; for (int i = 0; i < srcN.Length; i++) srcN[i] = Vector3.up; }
            if (srcC.Length != srcV.Length) { srcC = new Color[srcV.Length]; for (int i = 0; i < srcC.Length; i++) srcC[i] = Color.white; }
            srcT = src.triangles;

            int cells = SoftGroundMath.CellsPerSide;
            cellTri = new int[cells * cells * 2];
            for (int i = 0; i < cellTri.Length; i++) cellTri[i] = -1;
            for (int t = 0; t + 2 < srcT.Length; t += 3)
            {
                Vector3 c = (srcV[srcT[t]] + srcV[srcT[t + 1]] + srcV[srcT[t + 2]]) / 3f;
                Vector2Int cell = SoftGroundMath.CellOf(c.x, c.z);
                int ci = (cell.y * cells + cell.x) * 2;
                if (cellTri[ci] < 0) cellTri[ci] = t; else if (cellTri[ci + 1] < 0) cellTri[ci + 1] = t;
            }
            // optim27a: el reparto en trozos es el mismo que usa el Build para dejar los colliders hechos (SoftGroundSplit).
            SoftGroundSplit.Split(srcV, srcT, out ordered, out chunkStart, out chunkCount);
            int nChunks = chunkCount.Length;
            holed = new bool[nChunks];
            fine = new Fine[nChunks];

            // Copia para dibujar (la original puede estar en un lote estático): se le sacan los trozos finos.
            renderMesh = new Mesh { name = "TerrainSoft", indexFormat = srcV.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            renderMesh.vertices = srcV;
            renderMesh.normals = srcN;
            renderMesh.colors = srcC;
            renderMesh.SetUVs(0, srcUv);
            renderMesh.triangles = ordered;
            renderMesh.RecalculateBounds();
            var copy = new GameObject("TerrainSoft");
            copy.layer = gameObject.layer;
            copy.transform.SetParent(transform, false);
            copy.AddComponent<MeshFilter>().sharedMesh = renderMesh;
            var copyRend = copy.AddComponent<MeshRenderer>();
            copyRend.sharedMaterial = material;
            copyRend.shadowCastingMode = shadows;
            copyRend.receiveShadows = receiveShadows;

            // Collider partido en trozos: así un cráter recalcula 10 m y no los 208 m del valle. optim27a (C1): si el Build ya los dejó
            // hechos (SoftGroundColliders, apagados en la escena) se prenden; si no, se arman acá como antes (escena sin el Build nuevo).
            var prebuilt = GetComponent<SoftGroundColliders>();
            MeshCollider[] ready = prebuilt != null ? prebuilt.Match(src, chunkCount) : null;
            PrebuiltColliders = ready != null;
            if (ready != null)
            {
                chunkCols = ready;
                for (int k = 0; k < nChunks; k++) if (chunkCols[k] != null) chunkCols[k].enabled = chunkCount[k] > 0;
            }
            else
            {
                if (prebuilt != null)
                {
                    prebuilt.DisableAll();
                    Debug.LogWarning("[Suelo] los trozos del suelo hechos en el Build no coinciden con el suelo: se arman al cargar (correr el Build del mapa).");
                }
                chunkCols = new MeshCollider[nChunks];
                var verts = new List<Vector3>(256);
                var idx = new List<int>(256);
                var remap = new Dictionary<int, int>(256);
                for (int k = 0; k < nChunks; k++)
                {
                    if (chunkCount[k] == 0) continue;
                    SoftGroundSplit.ChunkMesh(srcV, ordered, chunkStart[k], chunkCount[k], verts, idx, remap);
                    var m = new Mesh { name = "TerrainCol_" + k };
                    m.SetVertices(verts);
                    m.SetTriangles(idx, 0);
                    var go = new GameObject(SoftGroundSplit.ColliderName(k));
                    go.layer = gameObject.layer;
                    go.transform.SetParent(transform, false);
                    var mc = go.AddComponent<MeshCollider>();
                    mc.sharedMaterial = col.sharedMaterial;
                    mc.sharedMesh = m;
                    chunkCols[k] = mc;
                }
            }
            rend.enabled = false;
            col.enabled = false;

            int texSize = SoftGroundMath.SoftTexSize;
            softData = new ushort[texSize * texSize];   // 0 en half = 0 m
            softTex = new Texture2D(texSize, texSize, TextureFormat.RHalf, false, true)
            {
                name = "SoftGround", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            softTex.SetPixelData(softData, 0);
            softTex.Apply(false, false);
            Shader.SetGlobalTexture(SoftTexId, softTex);
            Shader.SetGlobalVector(SoftRectId, SoftGroundMath.SoftTexRect());
            Shader.SetGlobalFloat(SoftOnId, 1f);
        }

        private static void EnsureTopology()
        {
            if (fineTris != null) return;
            int n = SoftGroundMath.FinePerChunk;
            fineTris = new int[n * n * 6];
            colTris = new int[n * n * 6];
            for (int i = 0; i < fineTris.Length; i++) fineTris[i] = i;
            int t = 0;
            for (int a = 0; a < n; a++)
            for (int b = 0; b < n; b++)
            {
                // Los trozos empiezan en celdas múltiplo de 4: la paridad de la diagonal es la misma en todos.
                bool main = SoftGroundMath.MainDiagonal(a / SoftGroundMath.FinePerCell, b / SoftGroundMath.FinePerCell);
                int p00 = G(a, b), p01 = G(a, b + 1), p11 = G(a + 1, b + 1), p10 = G(a + 1, b);
                if (main) { Put(colTris, ref t, p00, p01, p11); Put(colTris, ref t, p00, p11, p10); }
                else { Put(colTris, ref t, p00, p01, p10); Put(colTris, ref t, p01, p11, p10); }
            }
        }

        private static void Put(int[] into, ref int t, int a, int b, int c) { into[t++] = a; into[t++] = b; into[t++] = c; }

        /// <summary>Muestra la malla gruesa en (x, z): alto, normal, color y pesos del triángulo que lo contiene (o el más cercano).</summary>
        private int Sample(float x, float z, out float y, out Vector3 n)
        {
            Vector2Int cell = SoftGroundMath.CellOf(x, z);
            int ci = (cell.y * SoftGroundMath.CellsPerSide + cell.x) * 2;
            var p = new Vector2(x, z);
            int best = -1; float bestMin = float.NegativeInfinity; Vector3 bestW = Vector3.zero;
            for (int k = 0; k < 2; k++)
            {
                int t = cellTri[ci + k];
                if (t < 0) continue;
                Vector3 a = srcV[srcT[t]], b = srcV[srcT[t + 1]], c = srcV[srcT[t + 2]];
                if (!SoftGroundMath.Barycentric(p, new Vector2(a.x, a.z), new Vector2(b.x, b.z), new Vector2(c.x, c.z), out Vector3 w)) continue;
                float min = Mathf.Min(w.x, Mathf.Min(w.y, w.z));
                if (min > bestMin) { bestMin = min; best = t; bestW = w; }
            }
            if (best < 0) { y = ValleyShape.Height(x, z); n = Vector3.up; return -1; }
            int i0 = srcT[best], i1 = srcT[best + 1], i2 = srcT[best + 2];
            y = srcV[i0].y * bestW.x + srcV[i1].y * bestW.y + srcV[i2].y * bestW.z;
            n = (srcN[i0] * bestW.x + srcN[i1] * bestW.y + srcN[i2] * bestW.z).normalized;
            return best;
        }

        private Fine Refine(int cx, int cz)
        {
            EnsureTopology();
            int chunks = SoftGroundMath.ChunksPerSide, k = cz * chunks + cx;
            int verts = Grid * Grid, faces = fineTris.Length / 3;
            var f = new Fine
            {
                Index = k, Cx = cx, Cz = cz, Origin = SoftGroundMath.ChunkOrigin(cx, cz),
                BaseH = new float[verts], Off = new float[verts], BaseN = new Vector3[verts], ColV = new Vector3[verts],
                FaceC = new Color[faces], FaceUv = new Vector4[faces],
                V = new Vector3[fineTris.Length], N = new Vector3[fineTris.Length], C = new Color[fineTris.Length], Uv = new Vector4[fineTris.Length],
            };
            float s = SoftGroundMath.FineStep;
            for (int a = 0; a < Grid; a++)
            for (int b = 0; b < Grid; b++)
            {
                Sample(f.Origin.x + a * s, f.Origin.y + b * s, out float y, out Vector3 n);
                f.BaseH[G(a, b)] = y;
                f.BaseN[G(a, b)] = n;
            }
            // Color y pesos por cara: los del triángulo grueso que contiene a la cara fina (la grilla fina nunca cruza su diagonal).
            for (int t = 0; t < faces; t++)
            {
                int g0 = colTris[t * 3], g1 = colTris[t * 3 + 1], g2 = colTris[t * 3 + 2];
                float x = f.Origin.x + (g0 / Grid + g1 / Grid + g2 / Grid) * s / 3f;
                float z = f.Origin.y + (g0 % Grid + g1 % Grid + g2 % Grid) * s / 3f;
                int src = Sample(x, z, out _, out _);
                if (src >= 0) { f.FaceC[t] = srcC[srcT[src]]; f.FaceUv[t] = srcUv[srcT[src]]; }
                else { f.FaceC[t] = ValleyShape.Grass; f.FaceUv[t] = Vector4.zero; }
            }

            f.Go = new GameObject("SoftChunk_" + cx + "_" + cz);
            f.Go.layer = gameObject.layer;
            f.Go.transform.SetParent(transform, false);
            f.Go.AddComponent<GroundSurface>();
            f.Mesh = new Mesh { name = "SoftChunk" };
            f.Mesh.MarkDynamic();
            f.ColMesh = new Mesh { name = "SoftChunkCol" };
            f.ColMesh.MarkDynamic();
            f.Go.AddComponent<MeshFilter>().sharedMesh = f.Mesh;
            var r = f.Go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = shadows;
            r.receiveShadows = receiveShadows;
            f.Col = f.Go.AddComponent<MeshCollider>();
            if (chunkCols[k] != null) f.Col.sharedMaterial = chunkCols[k].sharedMaterial;
            f.Baked = false;
            fine[k] = f;
            active.Add(f);
            holed[k] = true;
            RebuildRender();
            return f;
        }

        private void Unrefine(Fine f)
        {
            fine[f.Index] = null;
            active.Remove(f);
            pendingBake.Remove(f);
            if (chunkCols[f.Index] != null) chunkCols[f.Index].enabled = true;
            holed[f.Index] = false;
            if (f.Go != null) Destroy(f.Go);
            if (f.Mesh != null) Destroy(f.Mesh);
            if (f.ColMesh != null) Destroy(f.ColMesh);
            WriteSoft(f, true);
        }

        private void RebuildRender()
        {
            renderTris.Clear();
            for (int k = 0; k < holed.Length; k++)
            {
                if (holed[k]) continue;
                int start = chunkStart[k], end = start + chunkCount[k];
                for (int i = start; i < end; i++) renderTris.Add(ordered[i]);
            }
            renderMesh.SetTriangles(renderTris, 0, false);
        }

        /// <summary>Vuelve a armar la malla fina del trozo con sus corrimientos y pide recalcular su collider.</summary>
        private void Refresh(Fine f)
        {
            float s = SoftGroundMath.FineStep;
            int last = Grid - 1;
            for (int a = 0; a < Grid; a++)
            for (int b = 0; b < Grid; b++)
            {
                int g = G(a, b);
                f.ColV[g] = new Vector3(f.Origin.x + a * s, f.BaseH[g] + f.Off[g], f.Origin.y + b * s);
            }
            int faces = fineTris.Length / 3;
            for (int t = 0; t < faces; t++)
            {
                float off = 0f;
                for (int v = 0; v < 3; v++)
                {
                    int g = colTris[t * 3 + v], at = t * 3 + v;
                    off += f.Off[g];
                    f.V[at] = f.ColV[g];
                    int a = g / Grid, b = g % Grid;
                    bool moved = f.Off[g] != 0f || f.Off[G(Mathf.Max(a - 1, 0), b)] != 0f || f.Off[G(Mathf.Min(a + 1, last), b)] != 0f
                                 || f.Off[G(a, Mathf.Max(b - 1, 0))] != 0f || f.Off[G(a, Mathf.Min(b + 1, last))] != 0f;
                    if (!moved) { f.N[at] = f.BaseN[g]; continue; }
                    // Normal por diferencias de la grilla (adentro del trozo).
                    int a0 = Mathf.Max(a - 1, 0), a1 = Mathf.Min(a + 1, last), b0 = Mathf.Max(b - 1, 0), b1 = Mathf.Min(b + 1, last);
                    float dx = (f.ColV[G(a1, b)].y - f.ColV[G(a0, b)].y) / ((a1 - a0) * s);
                    float dz = (f.ColV[G(a, b1)].y - f.ColV[G(a, b0)].y) / ((b1 - b0) * s);
                    f.N[at] = new Vector3(-dx, 1f, -dz).normalized;
                }
                off /= 3f;
                float dirt = SoftGroundMath.DirtAmount(off);
                Color c = f.FaceC[t];
                Vector4 w = f.FaceUv[t];
                if (dirt > 0f)
                {
                    c = Color.Lerp(c, ValleyShape.Dirt, dirt);
                    w = new Vector4(w.x * (1f - dirt), Mathf.Lerp(w.y, 1f, dirt), w.z * (1f - dirt), w.w);
                }
                for (int v = 0; v < 3; v++) { f.C[t * 3 + v] = c; f.Uv[t * 3 + v] = w; }
            }
            f.Mesh.vertices = f.V;
            f.Mesh.normals = f.N;
            f.Mesh.colors = f.C;
            f.Mesh.SetUVs(0, f.Uv);
            f.Mesh.RecalculateBounds();
            f.ColMesh.vertices = f.ColV;
            if (!f.TrisSet) { f.Mesh.triangles = fineTris; f.ColMesh.triangles = colTris; f.TrisSet = true; f.Mesh.RecalculateBounds(); }
            f.ColMesh.RecalculateBounds();
            if (!pendingBake.Contains(f)) pendingBake.Add(f);
            WriteSoft(f, false);
        }

        private void ProcessBakes(int max)
        {
            for (int i = 0; i < max && pendingBake.Count > 0; i++)
            {
                Fine f = pendingBake[0];
                pendingBake.RemoveAt(0);
                long probe = PhysicsProbe.Begin();
                f.Col.sharedMesh = null;
                f.Col.sharedMesh = f.ColMesh;
                PhysicsProbe.End(PhysicsProbe.Kind.ColliderAssign, probe, DebrisPool.ActiveCount);
                // El trozo grueso se apaga recien cuando el fino ya tiene collider: nunca queda un frame sin piso.
                if (!f.Baked && chunkCols[f.Index] != null) chunkCols[f.Index].enabled = false;
                f.Baked = true;
            }
        }

        // ------------------------------------------------------------------ cráteres

        /// <summary>
        /// Hunde un cráter (hondura &gt; 0) o levanta un montículo (&lt; 0) en el punto. Devuelve false donde el suelo no es blando
        /// (el que llama deja su marca de siempre). En red, un cliente no hunde por su cuenta: espera el aviso del anfitrión.
        /// </summary>
        public static bool Crater(Vector3 point, float radius, float depth) => Instance != null && Instance.Dig(point, radius, depth, true);

        /// <summary>¿Acá el suelo se puede hundir? (zonas permitidas, sin objetos fijos cerca y lugar en el tope de trozos finos).</summary>
        public bool CanDig(Vector3 world, float radius)
        {
            Vector3 p = transform.InverseTransformPoint(world);
            if (!SoftGroundMath.Allowed(p.x, p.z, radius)) return false;
            int n = Physics.OverlapSphereNonAlloc(world, radius * 1.15f, overlap, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = overlap[i];
                if (c == null || c.transform.IsChildOf(transform)) continue;
                if (c.attachedRigidbody != null || c is CharacterController) continue;   // lo que se mueve cae al cráter
                return false;   // casa, árbol, cartel, mesa de tutorial...: el suelo de abajo no se toca
            }
            float reach = radius * SoftGroundMath.Reach;
            Vector2Int lo = SoftGroundMath.ChunkOf(p.x - reach, p.z - reach), hi = SoftGroundMath.ChunkOf(p.x + reach, p.z + reach);
            int need = 0, chunks = SoftGroundMath.ChunksPerSide;
            for (int cx = lo.x; cx <= hi.x; cx++)
            for (int cz = lo.y; cz <= hi.y; cz++)
                if (fine[cz * chunks + cx] == null) need++;
            return active.Count + need <= MaxFineChunks;
        }

        public bool Dig(Vector3 world, float radius, float depth, bool announce)
        {
            if (radius <= 0f || depth == 0f || float.IsNaN(world.x + world.y + world.z)) return false;
            bool applying = Net.NetEffectsSync.Applying;
            if (Net.NetCast.IsClientOnly && !applying) return CanDig(world, radius);
            if (!applying && !CanDig(world, radius)) return false;
            long probe = PhysicsProbe.Begin();
            Vector3 p = transform.InverseTransformPoint(world);
            float reach = radius * SoftGroundMath.Reach, s = SoftGroundMath.FineStep;
            Vector2Int lo = SoftGroundMath.ChunkOf(p.x - reach, p.z - reach), hi = SoftGroundMath.ChunkOf(p.x + reach, p.z + reach);
            Vector2Int center = SoftGroundMath.ChunkOf(p.x, p.z);
            int chunks = SoftGroundMath.ChunksPerSide;
            for (int cx = lo.x; cx <= hi.x; cx++)
            for (int cz = lo.y; cz <= hi.y; cz++)
            {
                Fine f = fine[cz * chunks + cx];
                if (f == null)
                {
                    if (active.Count >= MaxFineChunks) continue;
                    f = Refine(cx, cz);
                }
                for (int a = 0; a < Grid; a++)
                for (int b = 0; b < Grid; b++)
                {
                    float dx = f.Origin.x + a * s - p.x, dz = f.Origin.y + b * s - p.z;
                    float r = Mathf.Sqrt(dx * dx + dz * dz);
                    if (r >= reach) continue;
                    int g = G(a, b);
                    f.Off[g] = SoftGroundMath.Accumulate(f.Off[g], SoftGroundMath.CraterOffset(r, radius, depth));
                }
                Refresh(f);
                // El trozo del centro recalcula primero (lo que se apoya justo ahí cae enseguida).
                if (cx == center.x && cz == center.y && pendingBake.Remove(f)) pendingBake.Insert(0, f);
            }
            ProcessBakes(MaxBakesPerFrame);
            lastDig = Time.time;
            PhysicsProbe.End(PhysicsProbe.Kind.BlockDig, probe, DebrisPool.ActiveCount);
            WakeBodies(world, reach);
            Effects(world, radius, depth);
            if (log.Count >= MaxLog) log.RemoveAt(0);
            log.Add(new Record(world, radius, depth));
            if (announce && !applying) Cratered?.Invoke(world, radius, depth);
            return true;
        }

        private static readonly RaycastHit[] groundHits = new RaycastHit[8];

        /// <summary>
        /// Suelo del mapa (con <see cref="GroundSurface"/>) debajo de <paramref name="from"/>, a lo sumo <paramref name="down"/> m. Ignora lo que se
        /// mueve encima (escombros, el jugador). Lo usan el crush y la re-forma con tierra para saber si su esfera toca el piso.
        /// </summary>
        public static bool FindGround(Vector3 from, float down, out Vector3 point, out Vector3 normal)
        {
            point = from; normal = Vector3.up;
            int n = Physics.RaycastNonAlloc(from, Vector3.down, groundHits, down, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                RaycastHit h = groundHits[i];
                if (h.distance >= best || h.collider.attachedRigidbody != null || h.collider.GetComponentInParent<GroundSurface>() == null) continue;
                best = h.distance; point = h.point; normal = h.normal;
            }
            return best < float.MaxValue;
        }

        /// <summary>Corrimiento del suelo (m) en el punto: negativo en un cráter, 0 si no se tocó.</summary>
        public float OffsetAt(Vector3 world)
        {
            Vector3 p = transform.InverseTransformPoint(world);
            Vector2Int ch = SoftGroundMath.ChunkOf(p.x, p.z);
            Fine f = fine[ch.y * SoftGroundMath.ChunksPerSide + ch.x];
            if (f == null) return 0f;
            int a = Mathf.Clamp(Mathf.RoundToInt((p.x - f.Origin.x) / SoftGroundMath.FineStep), 0, Grid - 1);
            int b = Mathf.Clamp(Mathf.RoundToInt((p.z - f.Origin.y) / SoftGroundMath.FineStep), 0, Grid - 1);
            return f.Off[G(a, b)];
        }

        private void WakeBodies(Vector3 world, float reach)
        {
            int n = Physics.OverlapSphereNonAlloc(world, reach + 0.5f, overlap, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Rigidbody rb = overlap[i] != null ? overlap[i].attachedRigidbody : null;
                if (rb != null && !rb.isKinematic) rb.WakeUp();
            }
        }

        private static void Effects(Vector3 world, float radius, float depth)
        {
            Puffs.Emit(Puffs.Kind.Dust, world + Vector3.up * 0.2f, Mathf.Clamp(radius * 0.7f, 0.5f, 1.2f), 4);
            if (depth <= 0f) return;
            int count = Mathf.Clamp(Mathf.RoundToInt(radius * 3f), 2, MaxDebrisPerCrater);
            for (int i = 0; i < count; i++)
            {
                Vector2 ring = Random.insideUnitCircle * radius * 0.6f;
                var rot = Quaternion.Euler(Random.value * 360f, Random.value * 360f, Random.value * 360f);
                var rb = DebrisPool.Spawn(world + new Vector3(ring.x, 0.3f, ring.y), rot, Vector3.one * (0.18f + Random.value * 0.17f), null, ValleyShape.Dirt, 4f);
                if (rb == null) break;
                rb.AddForce(new Vector3(ring.x, 2.2f + Random.value, ring.y) * 2.2f, ForceMode.VelocityChange);
            }
        }

        // ------------------------------------------------------------------ rellenar

        /// <summary>Todo plano otra vez (reinicio del mundo).</summary>
        public void RestoreAll()
        {
            for (int i = active.Count - 1; i >= 0; i--) Unrefine(active[i]);
            pendingBake.Clear();
            log.Clear();
            lastDig = float.NegativeInfinity;
            if (renderMesh != null) RebuildRender();
        }

        private void OnEnable() => MagicWorld.WorldReset += RestoreAll;
        private void OnDisable() => MagicWorld.WorldReset -= RestoreAll;

        /// <summary>Copia los corrimientos del trozo a la textura del pasto (o ceros si <paramref name="clear"/>).</summary>
        private void WriteSoft(Fine f, bool clear)
        {
            if (softData == null) return;
            int size = SoftGroundMath.SoftTexSize, a0 = f.Cx * SoftGroundMath.FinePerChunk, b0 = f.Cz * SoftGroundMath.FinePerChunk;
            for (int a = 0; a < Grid; a++)
            for (int b = 0; b < Grid; b++)
            {
                int x = a0 + a, z = b0 + b;
                if (x >= size || z >= size) continue;
                softData[z * size + x] = clear ? (ushort)0 : Mathf.FloatToHalf(f.Off[G(a, b)]);
            }
            softDirty = true;
        }

        private void LateUpdate()
        {
            if (!softDirty || softTex == null) return;
            softDirty = false;
            softTex.SetPixelData(softData, 0);
            softTex.Apply(false, false);
        }

        private void Update()
        {
            if (pendingBake.Count > 0) ProcessBakes(MaxBakesPerFrame);
            if (active.Count == 0 || Time.time < nextTick) return;
            nextTick = Time.time + RegrowTick;
            if (!Regrowth.Active || Time.time - lastDig < Regrowth.DefaultDelay) return;
            // Todos los trozos se rellenan juntos y al mismo paso: los bordes compartidos nunca se separan.
            Camera cam = Camera.main;
            if (cam != null && PlayerInCrater(cam.transform.position)) return;
            float step = RefillSpeed * RegrowTick;
            bool removed = false;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                Fine f = active[i];
                bool flat = true;
                for (int g = 0; g < f.Off.Length; g++)
                {
                    if (f.Off[g] == 0f) continue;
                    f.Off[g] = SoftGroundMath.Relax(f.Off[g], step);
                    if (f.Off[g] != 0f) flat = false;
                }
                if (flat) { Unrefine(f); removed = true; }
                else Refresh(f);
            }
            if (removed) RebuildRender();
            if (active.Count == 0) log.Clear();
        }

        /// <summary>¿Hay suelo corrido cerca de los pies del jugador? Entonces no se rellena (no lo empuja ni lo atraviesa).</summary>
        private bool PlayerInCrater(Vector3 head)
        {
            float c = Regrowth.PlayerClearance;
            for (int i = 0; i < 5; i++)
            {
                Vector3 at = head + (i == 0 ? Vector3.zero : new Vector3(i == 1 ? c : i == 2 ? -c : 0f, 0f, i == 3 ? c : i == 4 ? -c : 0f));
                if (Mathf.Abs(OffsetAt(at)) > 0.02f) return true;
            }
            return false;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            for (int i = active.Count - 1; i >= 0; i--) Unrefine(active[i]);
            if (renderMesh != null) Destroy(renderMesh);
            Shader.SetGlobalFloat(SoftOnId, 0f);
            if (softTex != null) Destroy(softTex);
            // Las mallas de los trozos hechos en el Build son assets: no se destruyen.
            if (chunkCols != null && !PrebuiltColliders)
                foreach (var c in chunkCols) if (c != null && c.sharedMesh != null) Destroy(c.sharedMesh);
        }
    }
}

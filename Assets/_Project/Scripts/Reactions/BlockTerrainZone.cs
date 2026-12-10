using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using SpellSimulator.World;
using SpellSimulator.World.Map;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Terreno por bloques en zonas elegidas (FISICAS_PLAN F3): la tierra abre huecos de verdad sin re-bakear colliders grandes.
    /// La zona reemplaza un rectangulo de la malla del suelo por bloques de 1,25 x 0,5 m en dos capas sobre una losa indestructible
    /// (el hueco nunca pasa de 1 m, D7). Cada trozo de 4x4 columnas es una sola malla; cada bloque, un BoxCollider que se apaga.
    /// Un golpe de tierra (<see cref="GroundMarks.Mark"/>) saca bloques y suelta escombros del <see cref="DebrisPool"/>; vuelven de
    /// abajo hacia arriba con <see cref="Regrowth"/> (nunca con el jugador encima) y todos con <see cref="MagicWorld.WorldReset"/>.
    /// Las zonas salen de <see cref="Sites"/> al cargar la escena del mapa: no hace falta regenerar el mapa (sin Build).
    /// </summary>
    public sealed class BlockTerrainZone : MonoBehaviour
    {
        /// <summary>Zona elegida: centro (x, z) y tamano en metros (se ajusta a celdas enteras del suelo).</summary>
        public readonly struct Site
        {
            public readonly string Name;
            public readonly Vector2 Center, Size;
            public Site(string name, Vector2 center, Vector2 size) { Name = name; Center = center; Size = size; }
        }

        /// <summary>
        /// Zonas del mapa. Por ahora una de prueba a 12 m del taller de tierra, en pasto plano sin nada encima y lejos de los caminos
        /// (buscada en Play el 2026-12-07: desnivel 0,34 m, camino a 6,9 m). Agregar zonas aca; el lugar definitivo lo decide MAPA.
        /// </summary>
        /// fisica-suelo1 (Tamara 2026-12-08, destrucción C): los bloques rectangulares se descartan; el suelo blando (<see cref="SoftGround"/>)
        /// hunde cráteres redondeados en todo el valle. Sin zonas, esta clase no arma nada (queda para volver a probar bloques).
        public static readonly Site[] Sites = System.Array.Empty<Site>();

        /// <summary>
        /// ¿El punto (x, z) cae en alguna zona (con <paramref name="margin"/> m de borde)? Lo usa el armado del mapa para no poner
        /// pasto ni detalles encima: quedarían flotando sobre el hueco.
        /// </summary>
        public static bool Covers(float x, float z, float margin = 0.3f)
        {
            for (int i = 0; i < Sites.Length; i++)
            {
                BlockGrid g = BlockGridMath.Snap(Sites[i].Center, Sites[i].Size, ValleyShape.HalfSize);
                Vector2 d = new Vector2(x, z) - g.Origin;
                if (d.x >= -margin && d.y >= -margin && d.x <= g.Size.x + margin && d.y <= g.Size.y + margin) return true;
            }
            return false;
        }

        /// <summary>Nombre del objeto del suelo que arma MapBuilder.BuildTerrain.</summary>
        public const string TerrainName = "Terrain";
        /// <summary>Escombros que suelta un golpe como mucho (el tope comun es del DebrisPool).</summary>
        public const int MaxDebrisPerDig = 6;
        /// <summary>Bloques que vuelven por revision de la regeneracion.</summary>
        public const int RegrowPerCheck = 2;
        private const float RegrowCheck = 0.5f;

        private static readonly List<BlockTerrainZone> all = new List<BlockTerrainZone>();
        public static IReadOnlyList<BlockTerrainZone> All => all;

        private static readonly List<int> removed = new List<int>(64);
        private static readonly List<int> tris = new List<int>(32 * 6);
        private static readonly List<int> dirtTris = new List<int>(32 * 30);
        private static Material dirtMaterial;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private BlockGrid grid;
        private bool[] alive;
        private BoxCollider[] colliders;
        private Vector3[] centers;
        private Mesh[] chunkMeshes;
        private int[][] chunkBlocks;
        // Dos submallas por trozo: 0 = cara de pasto de arriba (material del suelo), 1 = tierra (costados y fondo, color por vertice).
        private int[] surfStart, dirtStart;
        private int[][] chunkSurf, chunkDirt;
        private bool[] dirty;
        private float lastDig = float.NegativeInfinity;
        private float nextCheck;

        /// <summary>Cambió qué bloques están (cavar, rehacer, reinicio): la red manda el estado de la zona (D2).</summary>
        public static event System.Action<BlockTerrainZone> Changed;

        /// <summary>Lugar de la zona en <see cref="Sites"/> (igual en todas las máquinas: identifica la zona por red).</summary>
        public int SiteIndex { get; private set; }

        private bool[] incoming;

        /// <summary>Bytes del estado empaquetado de esta zona.</summary>
        public int PackedBytes => alive == null ? 0 : BlockGridMath.PackedBytes(alive.Length);

        /// <summary>Escribe el estado de la zona en bits (1 = bloque vivo) en <paramref name="into"/> (de <see cref="PackedBytes"/>), para la red.</summary>
        public void PackState(byte[] into)
        {
            if (alive != null && into != null && into.Length >= PackedBytes) BlockGridMath.Pack(alive, into);
        }

        /// <summary>
        /// Aplica el estado que mandó el anfitrión: saca o devuelve los bloques que difieren (sin escombros: son cosméticos y cada
        /// máquina suelta los suyos al cavar) y rearma solo los trozos tocados.
        /// </summary>
        public bool ApplyState(byte[] packed)
        {
            if (alive == null) return false;
            if (incoming == null || incoming.Length != alive.Length) incoming = new bool[alive.Length];
            if (!BlockGridMath.Unpack(packed, alive.Length, incoming)) return false;
            bool any = false;
            for (int i = 0; i < alive.Length; i++)
            {
                if (alive[i] == incoming[i]) continue;
                alive[i] = incoming[i];
                colliders[i].enabled = incoming[i];
                dirty[BlockGridMath.ChunkOf(grid, grid.ColOf(i), grid.RowOf(i))] = true;
                any = true;
            }
            if (any) { RebuildDirty(); lastDig = Time.time; }
            return true;
        }

        /// <summary>Zona por su lugar en <see cref="Sites"/> (null si no está armada).</summary>
        public static BlockTerrainZone BySite(int siteIndex)
        {
            for (int i = 0; i < all.Count; i++) if (all[i] != null && all[i].SiteIndex == siteIndex) return all[i];
            return null;
        }

        public BlockGrid Grid => grid;
        public int DeadBlocks => alive == null ? 0 : BlockGridMath.DeadCount(alive);
        public bool IsAlive(int index) => alive[index];
        public Vector3 BlockCenter(int index) => centers[index];

        // ------------------------------------------------------------------ armado

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Setup();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Setup();

        /// <summary>Arma las zonas de <see cref="Sites"/> si la escena tiene el suelo del mapa y todavia no estan.</summary>
        public static void Setup()
        {
            all.RemoveAll(z => z == null);
            if (all.Count > 0 || Sites.Length == 0) return;
            var terrain = GameObject.Find(TerrainName);
            if (terrain == null || terrain.GetComponent<GroundSurface>() == null) return;
            var col = terrain.GetComponent<MeshCollider>();
            var rend = terrain.GetComponent<MeshRenderer>();
            if (col == null || col.sharedMesh == null || rend == null) return;

            var grids = new BlockGrid[Sites.Length];
            for (int i = 0; i < Sites.Length; i++) grids[i] = BlockGridMath.Snap(Sites[i].Center, Sites[i].Size, ValleyShape.HalfSize);
            CutTerrain(terrain, col, rend, grids);
            for (int i = 0; i < grids.Length; i++)
            {
                var go = new GameObject("BlockZone_" + Sites[i].Name);
                go.transform.SetParent(terrain.transform.parent, false);
                go.AddComponent<GroundSurface>();
                var zone = go.AddComponent<BlockTerrainZone>();
                zone.SiteIndex = i;
                zone.Build(grids[i], rend.sharedMaterial);
            }
        }

        /// <summary>
        /// Saca de la malla del suelo los triangulos que caen en las zonas: la malla vieja queda apagada (puede estar en un lote
        /// estatico) y se dibuja una copia recortada; el collider pasa a la copia. Una sola vez al cargar.
        /// </summary>
        private static void CutTerrain(GameObject terrain, MeshCollider col, MeshRenderer rend, BlockGrid[] grids)
        {
            Mesh src = col.sharedMesh;
            var verts = new List<Vector3>(src.vertexCount);
            var normals = new List<Vector3>(src.vertexCount);
            var colors = new List<Color>(src.vertexCount);
            var uv0 = new List<Vector4>(src.vertexCount);
            src.GetVertices(verts);
            src.GetNormals(normals);
            src.GetColors(colors);
            src.GetUVs(0, uv0);
            int[] old = src.triangles;
            var kept = new List<int>(old.Length);
            for (int t = 0; t < old.Length; t += 3)
            {
                Vector3 c = (verts[old[t]] + verts[old[t + 1]] + verts[old[t + 2]]) / 3f;
                bool inside = false;
                for (int g = 0; g < grids.Length && !inside; g++)
                    inside = grids[g].Contains(new Vector2(c.x, c.z)) && BlockGridMath.CellInside(grids[g],
                        Mathf.Floor((c.x + ValleyShape.HalfSize) / BlockGridMath.TerrainCell) * BlockGridMath.TerrainCell - ValleyShape.HalfSize,
                        Mathf.Floor((c.z + ValleyShape.HalfSize) / BlockGridMath.TerrainCell) * BlockGridMath.TerrainCell - ValleyShape.HalfSize);
                if (inside) continue;
                kept.Add(old[t]); kept.Add(old[t + 1]); kept.Add(old[t + 2]);
            }

            var cut = new Mesh { name = "TerrainCut", indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            cut.SetVertices(verts);
            if (normals.Count == verts.Count) cut.SetNormals(normals);
            if (colors.Count == verts.Count) cut.SetColors(colors);
            if (uv0.Count == verts.Count) cut.SetUVs(0, uv0);
            cut.SetTriangles(kept, 0);
            cut.RecalculateBounds();

            var copy = new GameObject("TerrainCut");
            copy.transform.SetParent(terrain.transform, false);
            copy.AddComponent<MeshFilter>().sharedMesh = cut;
            var copyRend = copy.AddComponent<MeshRenderer>();
            copyRend.sharedMaterial = rend.sharedMaterial;
            copyRend.shadowCastingMode = rend.shadowCastingMode;
            copyRend.receiveShadows = rend.receiveShadows;
            rend.enabled = false;
            col.sharedMesh = cut;
        }

        private void Build(BlockGrid g, Material material)
        {
            grid = g;
            alive = new bool[g.Count];
            colliders = new BoxCollider[g.Count];
            centers = new Vector3[g.Count];
            surfStart = new int[g.Count];
            dirtStart = new int[g.Count];
            for (int i = 0; i < alive.Length; i++) alive[i] = true;
            Material dirt = DirtMaterial(material);

            // Alturas de las esquinas, iguales a la malla del suelo (sin rendijas en el borde).
            int cw = g.Cols + 1;
            var top = new float[cw * (g.Rows + 1)];
            for (int z = 0; z <= g.Rows; z++)
            for (int x = 0; x <= g.Cols; x++)
            {
                Vector2 p = g.Corner(x, z);
                top[z * cw + x] = BlockGridMath.MeshHeight(p.x, p.y, ValleyShape.HalfSize, ValleyShape.Height);
            }

            int chunks = BlockGridMath.ChunkCount(g);
            chunkMeshes = new Mesh[chunks];
            chunkSurf = new int[chunks][];
            chunkDirt = new int[chunks][];
            chunkBlocks = new int[chunks][];
            dirty = new bool[chunks];
            var perChunk = new List<int>[chunks];
            for (int k = 0; k < chunks; k++) perChunk[k] = new List<int>();
            for (int i = 0; i < g.Count; i++) perChunk[BlockGridMath.ChunkOf(g, g.ColOf(i), g.RowOf(i))].Add(i);

            var mv = new List<Vector3>();
            var mn = new List<Vector3>();
            var mc = new List<Color>();
            var mu = new List<Vector4>();
            for (int k = 0; k < chunks; k++)
            {
                var go = new GameObject("Trozo_" + k);
                go.transform.SetParent(transform, false);
                mv.Clear(); mn.Clear(); mc.Clear(); mu.Clear(); tris.Clear(); dirtTris.Clear();
                chunkBlocks[k] = perChunk[k].ToArray();
                foreach (int i in chunkBlocks[k])
                {
                    int c = g.ColOf(i), r = g.RowOf(i), layer = g.LayerOf(i);
                    float t00 = top[r * cw + c], t01 = top[(r + 1) * cw + c], t11 = top[(r + 1) * cw + c + 1], t10 = top[r * cw + c + 1];
                    float drop = (BlockGrid.Layers - 1 - layer) * BlockGrid.LayerDepth;
                    Vector2 a = g.Corner(c, r), b = g.Corner(c + 1, r + 1);
                    surfStart[i] = tris.Count;
                    dirtStart[i] = dirtTris.Count;
                    AddBlock(mv, mn, mc, mu, a, b, t00 - drop, t01 - drop, t11 - drop, t10 - drop, layer == BlockGrid.Top);

                    float avg = (t00 + t01 + t11 + t10) * 0.25f - drop - BlockGrid.LayerDepth * 0.5f;
                    Vector2 cc = g.ColumnCenter(c, r);
                    centers[i] = new Vector3(cc.x, avg, cc.y);
                    var box = go.AddComponent<BoxCollider>();
                    box.center = centers[i];
                    box.size = new Vector3(BlockGrid.BlockSize, BlockGrid.LayerDepth, BlockGrid.BlockSize);
                    colliders[i] = box;
                }
                var mesh = new Mesh { name = "BloquesTrozo_" + k };
                mesh.MarkDynamic();
                mesh.SetVertices(mv);
                mesh.SetNormals(mn);
                mesh.SetColors(mc);
                mesh.SetUVs(0, mu);
                mesh.subMeshCount = 2;
                mesh.SetTriangles(tris, 0);
                mesh.SetTriangles(dirtTris, 1);
                chunkSurf[k] = tris.ToArray();
                chunkDirt[k] = dirtTris.ToArray();
                mesh.RecalculateBounds();
                chunkMeshes[k] = mesh;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var rend = go.AddComponent<MeshRenderer>();
                rend.sharedMaterials = new[] { material, dirt };
            }
            BuildSlab(g, top, dirt);
        }

        /// <summary>Losa indestructible (fondo del hueco) y paredes del borde mirando hacia adentro. Collider horneado una vez.</summary>
        private void BuildSlab(BlockGrid g, float[] top, Material material)
        {
            int cw = g.Cols + 1;
            float depth = BlockGrid.Layers * BlockGrid.LayerDepth;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var u = new List<Vector4>();
            dirtTris.Clear();
            for (int r = 0; r < g.Rows; r++)
            for (int x = 0; x < g.Cols; x++)
            {
                Vector2 a = g.Corner(x, r), b = g.Corner(x + 1, r + 1);
                Quad(v, n, c, u, new Vector3(a.x, top[r * cw + x] - depth, a.y), new Vector3(a.x, top[(r + 1) * cw + x] - depth, b.y),
                    new Vector3(b.x, top[(r + 1) * cw + x + 1] - depth, b.y), new Vector3(b.x, top[r * cw + x + 1] - depth, a.y), false);
            }
            // Bordes: oeste (normal +x), este (-x), sur (+z), norte (-z).
            for (int r = 0; r < g.Rows; r++)
            {
                Vector2 a = g.Corner(0, r), b = g.Corner(0, r + 1);
                float h0 = top[r * cw], h1 = top[(r + 1) * cw];
                Quad(v, n, c, u, new Vector3(a.x, h0 - depth, a.y), new Vector3(a.x, h0, a.y), new Vector3(b.x, h1, b.y), new Vector3(b.x, h1 - depth, b.y), false);
                a = g.Corner(g.Cols, r + 1); b = g.Corner(g.Cols, r);
                h0 = top[(r + 1) * cw + g.Cols]; h1 = top[r * cw + g.Cols];
                Quad(v, n, c, u, new Vector3(a.x, h0 - depth, a.y), new Vector3(a.x, h0, a.y), new Vector3(b.x, h1, b.y), new Vector3(b.x, h1 - depth, b.y), false);
            }
            for (int x = 0; x < g.Cols; x++)
            {
                Vector2 a = g.Corner(x + 1, 0), b = g.Corner(x, 0);
                float h0 = top[x + 1], h1 = top[x];
                Quad(v, n, c, u, new Vector3(a.x, h0 - depth, a.y), new Vector3(a.x, h0, a.y), new Vector3(b.x, h1, b.y), new Vector3(b.x, h1 - depth, b.y), false);
                a = g.Corner(x, g.Rows); b = g.Corner(x + 1, g.Rows);
                h0 = top[g.Rows * cw + x]; h1 = top[g.Rows * cw + x + 1];
                Quad(v, n, c, u, new Vector3(a.x, h0 - depth, a.y), new Vector3(a.x, h0, a.y), new Vector3(b.x, h1, b.y), new Vector3(b.x, h1 - depth, b.y), false);
            }
            var mesh = new Mesh { name = "LosaBloques" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetUVs(0, u);
            mesh.SetTriangles(dirtTris, 0);
            mesh.RecalculateBounds();
            var go = new GameObject("Losa");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        /// <summary>Un bloque: cara de arriba (siguiendo la altura de sus esquinas) y cuatro costados de tierra. 20 vertices, 30 indices.</summary>
        private static void AddBlock(List<Vector3> v, List<Vector3> n, List<Color> c, List<Vector4> u, Vector2 a, Vector2 b,
            float t00, float t01, float t11, float t10, bool surface)
        {
            float d = BlockGrid.LayerDepth;
            var p00 = new Vector3(a.x, t00, a.y); var p01 = new Vector3(a.x, t01, b.y);
            var p11 = new Vector3(b.x, t11, b.y); var p10 = new Vector3(b.x, t10, a.y);
            var q00 = p00 - Vector3.up * d; var q01 = p01 - Vector3.up * d; var q11 = p11 - Vector3.up * d; var q10 = p10 - Vector3.up * d;
            Quad(v, n, c, u, p00, p01, p11, p10, surface);   // arriba
            Quad(v, n, c, u, q10, p10, p11, q11, false);     // +x
            Quad(v, n, c, u, q01, p01, p00, q00, false);     // -x
            Quad(v, n, c, u, q11, p11, p01, q01, false);     // +z
            Quad(v, n, c, u, q00, p00, p10, q10, false);     // -z
        }

        /// <summary>Cuadrilatero en sentido horario visto de frente. surface = pasto como el suelo de alrededor; si no, tierra.</summary>
        private static void Quad(List<Vector3> v, List<Vector3> n, List<Color> c, List<Vector4> u,
            Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, bool surface)
        {
            int start = v.Count;
            Vector3 normal = Vector3.Cross(p1 - p0, p2 - p0).normalized;
            Vector3 mid = (p0 + p1 + p2 + p3) * 0.25f;
            // Tierra: los costados un poco mas oscuros que el fondo (se lee la forma del hueco sin textura).
            Color col = surface ? ValleyShape.GroundColor(mid.x, mid.z, mid.y, 0f) : ValleyShape.Dirt * (0.72f + 0.28f * Mathf.Abs(normal.y));
            col.a = 1f;
            Vector4 w = surface ? ValleyShape.GroundWeights(mid.x, mid.z, mid.y, 0f) : new Vector4(0f, 1f, 0f, 0.5f);
            v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
            for (int k = 0; k < 4; k++) { n.Add(normal); c.Add(col); u.Add(w); }
            List<int> dst = surface ? tris : dirtTris;
            dst.Add(start); dst.Add(start + 1); dst.Add(start + 2);
            dst.Add(start); dst.Add(start + 2); dst.Add(start + 3);
        }

        /// <summary>Copia del material del suelo sin texturas pintadas: el albedo sale del color por vertice (tierra lisa).</summary>
        private static Material DirtMaterial(Material ground)
        {
            if (dirtMaterial != null) return dirtMaterial;
            dirtMaterial = new Material(ground) { name = "TierraBloques" };
            dirtMaterial.DisableKeyword("_GROUND_TEX");
            dirtMaterial.DisableKeyword("_USESPLAT_ON");
            if (dirtMaterial.HasProperty("_UseSplat")) dirtMaterial.SetFloat("_UseSplat", 0f);
            return dirtMaterial;
        }

        // ------------------------------------------------------------------ romper y rehacer

        /// <summary>Si el punto cae en alguna zona, la cava. Lo llama <see cref="GroundMarks.Mark"/> con los golpes de tierra.</summary>
        public static bool DigAnyAt(Vector3 point)
        {
            for (int i = 0; i < all.Count; i++)
            {
                var z = all[i];
                if (z == null || !z.grid.Contains(new Vector2(point.x, point.z))) continue;
                z.Dig(point, BlockGridMath.DigRadius);
                return true;
            }
            return false;
        }

        /// <summary>Saca los bloques del radio, suelta escombros y rearma solo los trozos tocados. Devuelve cuantos saco.</summary>
        public int Dig(Vector3 point, float radius)
        {
            long probe = PhysicsProbe.Begin();
            removed.Clear();
            int n = BlockGridMath.Dig(grid, alive, new Vector2(point.x, point.z), radius, removed);
            if (n == 0) return 0;
            for (int k = 0; k < removed.Count; k++)
            {
                int i = removed[k];
                colliders[i].enabled = false;
                dirty[BlockGridMath.ChunkOf(grid, grid.ColOf(i), grid.RowOf(i))] = true;
                if (k < MaxDebrisPerDig) SpawnDebris(centers[i]);
            }
            RebuildDirty();
            lastDig = Time.time;
            PhysicsProbe.End(PhysicsProbe.Kind.BlockDig, probe, DebrisPool.ActiveCount);
            Puffs.Emit(Puffs.Kind.Dust, point + Vector3.up * 0.2f, 0.8f, 4);
            Changed?.Invoke(this);
            return n;
        }

        private static void SpawnDebris(Vector3 at)
        {
            var rot = Quaternion.Euler(Random.value * 360f, Random.value * 360f, Random.value * 360f);
            var rb = DebrisPool.Spawn(at + Vector3.up * 0.4f, rot, Vector3.one * (0.25f + Random.value * 0.2f), null, ValleyShape.Dirt, 6f);
            if (rb == null) return;
            rb.AddForce(new Vector3(Random.value - 0.5f, 1.2f + Random.value, Random.value - 0.5f) * 3.5f, ForceMode.VelocityChange);
        }

        private void RebuildDirty()
        {
            for (int k = 0; k < dirty.Length; k++)
            {
                if (!dirty[k]) continue;
                dirty[k] = false;
                tris.Clear();
                dirtTris.Clear();
                int[] blocks = chunkBlocks[k], surf = chunkSurf[k], soil = chunkDirt[k];
                for (int b = 0; b < blocks.Length; b++)
                {
                    int i = blocks[b];
                    if (!alive[i]) continue;
                    // Arriba: 1 cara de pasto + 4 costados; abajo: 5 caras de tierra.
                    bool top = grid.LayerOf(i) == BlockGrid.Top;
                    if (top) for (int t = 0; t < 6; t++) tris.Add(surf[surfStart[i] + t]);
                    int count = top ? 24 : 30;
                    for (int t = 0; t < count; t++) dirtTris.Add(soil[dirtStart[i] + t]);
                }
                chunkMeshes[k].SetTriangles(tris, 0, false);
                chunkMeshes[k].SetTriangles(dirtTris, 1, false);
            }
        }

        private void Restore(int i)
        {
            alive[i] = true;
            colliders[i].enabled = true;
            dirty[BlockGridMath.ChunkOf(grid, grid.ColOf(i), grid.RowOf(i))] = true;
        }

        /// <summary>Vuelve todo a su lugar (reinicio del mundo).</summary>
        public void RestoreAll()
        {
            if (alive == null) return;
            bool any = false;
            for (int i = 0; i < alive.Length; i++) if (!alive[i]) { Restore(i); any = true; }
            RebuildDirty();
            lastDig = float.NegativeInfinity;
            if (any) Changed?.Invoke(this);
        }

        private void OnEnable()
        {
            all.Add(this);
            MagicWorld.WorldReset += RestoreAll;
        }

        private void OnDisable()
        {
            all.Remove(this);
            MagicWorld.WorldReset -= RestoreAll;
        }

        private void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + RegrowCheck;
            if (!Regrowth.Active || Time.time - lastDig < Regrowth.DefaultDelay) return;
            Camera cam = Camera.main;
            Vector2 player = cam != null ? new Vector2(cam.transform.position.x, cam.transform.position.z) : new Vector2(1e6f, 1e6f);
            bool any = false;
            for (int k = 0; k < RegrowPerCheck; k++)
            {
                int i = BlockGridMath.NextToRegrow(grid, alive, player, Regrowth.PlayerClearance);
                if (i < 0) break;
                Restore(i);
                any = true;
            }
            if (any) { RebuildDirty(); Changed?.Invoke(this); }
        }

        private void OnDestroy()
        {
            if (chunkMeshes == null) return;
            foreach (var m in chunkMeshes) if (m != null) Destroy(m);
        }
    }
}

using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Reactions;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Genera el mapa del modo Libre en la escena Pradera (M5): terreno low-poly con montañas, lago, pinos, rocas,
    /// la torre (biblioteca, estudio, terraza con rampas en espiral), luz y niebla; y reubica los objetos de juego
    /// (jugador, papel, herramientas, blancos, muñecos). Determinista: regenerar da el mismo mapa.
    /// Menu: SpellSimulator > Map > Build Pradera. Las mallas se guardan en Art/Generated.
    /// </summary>
    public static class MapBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Pradera.unity";
        public const string LabScenePath = "Assets/_Project/Scenes/Escena.unity";
        public const string GeneratedFolder = "Assets/_Project/Art/Generated";
        private const int Seed = 1234;

        private static Material lit;
        private static System.Random rng;

        [MenuItem("SpellSimulator/Map/Build Pradera")]
        public static void BuildFromMenu() => Build();

        public static string Build()
        {
            if (!File.Exists(ScenePath)) AssetDatabase.CopyAsset(LabScenePath, ScenePath);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(GeneratedFolder);
            MeshReadability.RestoreAll();   // opt-mapa A8: todo legible mientras se arma (el Build relee mallas ya guardadas)
            EnsureCanvasTemplate();
            rng = new System.Random(Seed);
            lit = StylizedMaterial();
            Debug.Log("[SimpleLit] " + SimpleLitMaterials.ApplyAll());   // auditoría #7 y M3: papel mate y materiales tintados sin PBR
            MeshSmoothing.ResetCount();

            int manual = MapLayout.CaptureManualEdits(scene);   // lo que se movio a mano desde el ultimo Build se conserva
            DropLegacyTrainingOverrides();
            var old = GameObject.Find("Map");
            if (old != null) Object.DestroyImmediate(old);
            var map = new GameObject("Map").transform;

            int tris = 0;
            tris += BuildTerrain(map);
            BuildLake(map);
            tris += BuildTrees(map);
            tris += BuildRocks(map);
            tris += BuildMountainPines(map);   // despues de las rocas y con rng propio: el resto del mapa no se mueve
            tris += BuildFarRange(map);
            tris += TowerBuilder.Build(map, lit, TowerOrigin());
            tris += TowerTerrace.Build(map.Find("Tower"), lit);   // arte-mapa4: cristal rompible, faroles, araña, banderines y baranda torneada
            var output = Object.FindFirstObjectByType<Output.SpellOutputController>();
            MapDetails.BuildWaterfall(map, output);
            Debug.Log("[Audio] " + MapAmbience.Build(map));   // audio21: viento en las arboledas y arroyo (despues de arboles y rio)
            WaterShore.Bake();
            tris += MapDetails.BuildGrass(map, lit, rng);
            MapDetails.AmbientLeaves(map);
            MapDetails.TowerAmbience(GameObject.Find("Tower").transform, lit, output);
            MapDetails.LibraryBooks(GameObject.Find("Tower").transform, lit);
            SetupLighting();
            RelocateGameplay();
            MapDetails.Papers(TowerOrigin(), lit, map);
            Vector3 stampSpot = Ground(ValleyShape.ArchiveCenter.x, ValleyShape.ArchiveCenter.y) + new Vector3(0f, -6f, 0f);   // plantillas de sellos: bajo el piso hasta que el puesto las clona
            MapDetails.Stamps(map, lit, stampSpot);
            MapContraptions.Build(map, lit, MapRestocker.RuneDemoPosition, MapRestocker.RuneDemoRotation);
            // Laboratorio v2 en su sitio de MapStructures (pradera sureste), de cara a la pista.
            if (MapStructures.TryGetSite("Laboratory", out Vector2 labSite, out Vector2 labFront)) MapLab.Build(map, lit, labSite, labFront);
            else Debug.LogWarning("[Mapa] falta el sitio «Laboratory» en MapStructures: no se genera el laboratorio.");
            MapDetails.PostProcess();
            ToolModels.Apply(lit);
            PlaceTierTemplates();
            FieldPortableInkwell();
            TowerProps.Build(map, lit, TowerOrigin());
            MapLab.ToolTableTools(lit);                   // lab30: lápices y herramientas de la mesita del laboratorio
            MapTowerMap.Build(map, FarMaterial(), TowerOrigin());   // entrega: sin contorno de tinta en cada piecita del dibujo
            MapTutorial.Build(map, lit, TowerOrigin());   // torre-tutorial: barrera, palanca de salteo, faroles y terraza
            TowerDecor.Build(lit);                        // arte-mapa2: ambientación del interior de la torre
            MapBelt.Build(map, lit, WorkshopGround(WorkshopLayout.ToolTable) + WorkshopLayout.Offset(new Vector3(-0.45f, 0.822f, -0.24f)));   // cinturon en la mesa del taller del bazar
            CanvasDesigns.Build(map, lit, TowerOrigin(), stampSpot);
            MapStructures.Build(map, lit);   // torre de vigia, cabanas, cueva, peñascos, circulo, santuario, puesto y portales
            MapRopes.Build(map, lit);        // puente colgante sobre el arroyo (KI-205, FISICAS): las tablas se arman en Play
            MapToys.Build(map, lit);         // juguetes de fisica: rampa de troncos (tierra) y fogata con farolitos (fuego)
            MapBoats.Build(map, lit);        // barquitos de madera con vela frente al laboratorio del lago (flotan, se empujan, se enderezan)
            MapWindToys.Build(map, lit);     // campo de viento: el aro cuenta las pasadas y un molino sube un balde con el viento
            MapWindGarden.Build(map, lit);   // jardín de viento: pone WindCatcher a esos juguetes y suma los suyos (KI-204)
            MapTowerJoints.Build(map, lit, TowerOrigin());   // torre: faroles colgados que se hamacan y una campana con badajo
            MapSignposts.Build(map, lit);    // postes con flechas del Nexo y del Archivo (despues de MapStructures: usan el piso real)
            MapWhaTiles.Build(map, lit);     // baldosas WHA en el camino Nexo -> laboratorio (ARTE A2; enganche WhaTilePath)
            MapGlowTiles.Attach(map);        // esas baldosas se iluminan al pisarlas (GlowTile, PORTALES)
            MapBeacons.FieldBanners(map, lit);
            MapArchivePapers.Build(map, lit);   // papeles que flotan en el Archivo: se agarran y se los lleva el viento (ambiente 6)   // estandartes de los campos que se encienden al leer su libro (paso 11, D27)
            MovablesSetup.Apply(map, lit);
            MapTutorialStations.Build(map, lit);   // atriles de practica del Archivo y de las zonas (Docs/TUTORIALES_PLAN.md); despues de Movables: cajas livianas
            MapSwingGrab.Apply(map);   // colgantes30: dummies, banderines, molinetes... con joint se agarran del punto tocado
            Debug.Log("[Follaje] " + MapFoliage.Build(map));
            Debug.Log($"[Follaje] {FoliageAllTrees.LooseWithoutShadows(map)} LeafLoose sin sombra (opt-mapa A7)");
            Debug.Log($"[Suavizado] {MeshSmoothing.Count} mallas con normales suavizadas (MeshSmoothing.Rules)");   // suavizado13   // follaje de Lucio (tarjetas): despues de todo lo que tiene colision, antes de FlammableSetup
            InteractionSetup.Apply();
            FlammableSetup.Apply();
            UISetup.Apply();

            int kept = MapLayout.ApplyAndRecord(scene);
            Debug.Log($"[MapLayout] ajustes manuales detectados: {manual}; reaplicados: {kept}");
            Debug.Log($"[Faroles] vidrio transparente en {LanternGlassSetup.Apply()} mallas (luz24)");
            Debug.Log("[Espejo] " + WhaMirror.BakeReflections());   // espejo18: cuarto reflejado (con todo ya en su lugar y las mallas legibles)
            Debug.Log("[Luz] " + LightingBakeSetup.Prepare());
            Debug.Log("[Lejanía] " + FarLightingBake.Apply());   // luz26b: luz horneada en vértices + StylizedFar (antes de sacar Read/Write)   // bake25: sin GI horneado, luces Realtime, nada que se mueva estatico, oclusores sanos
            Debug.Log("[Impostores] " + ImpostorSetup.Apply(map));   // impostores (KI-253): árboles y rocas lejanos como fotos con su tinta (atlas de ImpostorBaker, PC1)
            Debug.Log("[Suelo] " + SoftGroundBake.Apply(GameObject.Find(Reactions.BlockTerrainZone.TerrainName)));   // optim27a (C1): trozos del suelo hechos, no se cocinan al cargar
            Debug.Log("[Legibles] " + MeshReadability.Apply(scene, false));   // opt-mapa A8: lo ultimo antes de guardar
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return $"Pradera generada: {tris} triangulos.";
        }

        /// <summary>La plantilla PaperCanvas desaparecio de la escena guardada: se rehace desde un papel existente para que los lienzos, zonas y cuadernos se regeneren.</summary>
        private static void EnsureCanvasTemplate()
        {
            if (GameObject.Find("PaperCanvas") != null) return;
            var src = GameObject.Find("Paper_S");
            if (src == null) return;
            var copy = Object.Instantiate(src);
            copy.name = "PaperCanvas";
            copy.transform.SetParent(null);
            var rb = copy.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;
            copy.transform.SetPositionAndRotation(new Vector3(0f, 2.5f, 2f), Quaternion.identity);
            copy.transform.localScale = new Vector3(1f, 1f, src.transform.localScale.z);
        }

        public static Vector3 Ground(float x, float z) => new Vector3(x, ValleyShape.Height(x, z), z);

        /// <summary>Punto sobre el terreno tal como se dibuja (triángulos de 2,5 m), no sobre la curva: para apoyar el pasto (suavizado13).</summary>
        public static Vector3 Surface(float x, float z) => new Vector3(x, TerrainSurface.Height(x, z, ValleyShape.HalfSize, ValleyShape.Height), z);

        public static Vector3 TowerOrigin() => Ground(ValleyShape.TowerCenter.x, ValleyShape.TowerCenter.y);

        /// <summary>Punto sobre el terreno del entrenamiento base: desplazamiento local (derecha, adelante) desde el atril (<see cref="TrainingLayout"/>).</summary>
        public static Vector3 TrainingGround(Vector2 local)
        {
            Vector2 w = TrainingLayout.ToWorld(local);
            return Ground(w.x, w.y);
        }

        /// <summary>Punto sobre el terreno del taller del bazar del Archivo: desplazamiento local (derecha, adelante) desde el origen (<see cref="WorkshopLayout"/>).</summary>
        public static Vector3 WorkshopGround(Vector2 local)
        {
            Vector2 w = WorkshopLayout.ToWorld(local);
            return Ground(w.x, w.y);
        }

        /// <summary>
        /// El entrenamiento se mudo (Docs/LABORATORIO_V3_PLAN.md, d): la pose guardada del papel gigante del campo viejo se
        /// descarta una sola vez (solo si sigue cerca del campo viejo: si despues se lo acomoda a mano en otro lado, se respeta).
        /// La entrada «Canvas» (la UI de pantalla) no es del entrenamiento y no se toca.
        /// </summary>
        private static void DropLegacyTrainingOverrides()
        {
            MapLayout.DropEntries(e => Vector2.Distance(new Vector2(e.position.x, e.position.z), ValleyShape.FieldCenter) < 40f,
                "reubicacion del entrenamiento", "GiantPaper_Field");
        }

        public static float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);

        // ---------------------------------------------------------------- materiales

        private static Material StylizedMaterial()
        {
            const string path = "Assets/_Project/Materials/Stylized.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("SpellSimulator/StylizedLit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.enableInstancing = true;
            m.SetColor("_ShadowTint", new Color(0.78f, 0.74f, 0.92f));   // sombras violetas (estilo taller)
            DetailTextures.Apply(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>
        /// Color de vertice en 4 bytes en vez de 16 (KI-166). El alfa (id de detalle, 16 valores) entra de sobra en 8 bits.
        /// Las mallas con colores mayores que 1 (brillo) quedan en float. Se llama al guardar, despues de que los builders
        /// terminaron de leer y comparar los colores exactos.
        /// </summary>
        public static void PackColors(Mesh mesh)
        {
            var colors = mesh.colors;
            if (colors.Length == 0) return;
            foreach (var c in colors)
                if (c.maxColorComponent > 1f) return;
            var packed = new Color32[colors.Length];
            for (int i = 0; i < colors.Length; i++) packed[i] = colors[i];
            mesh.SetColors(packed);
        }

        public static Mesh SaveMesh(Mesh mesh)
        {
            MeshSmoothing.Apply(mesh);   // suavizado13: piedras, peñascos y menhires con normales suaves (solo los nombres de MeshSmoothing.Rules)
            PackColors(mesh);
            string path = $"{GeneratedFolder}/{mesh.name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                // Se reescribe con la API de Mesh (no CopySerialized): con CopySerialized el editor seguia dibujando la malla
                // vieja en la misma sesion (cache de GPU), aunque el asset ya tuviera la nueva.
                existing.Clear();
                existing.indexFormat = mesh.indexFormat;
                existing.SetVertices(mesh.vertices);
                if (mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color))
                {
                    if (mesh.GetVertexAttributeFormat(UnityEngine.Rendering.VertexAttribute.Color) == UnityEngine.Rendering.VertexAttributeFormat.UNorm8)
                        existing.SetColors(mesh.colors32);
                    else existing.SetColors(mesh.colors);
                }
                var uv0 = new System.Collections.Generic.List<Vector4>();
                mesh.GetUVs(0, uv0);   // Vector4: el terreno guarda ahi los pesos de superficie
                if (uv0.Count > 0) existing.SetUVs(0, uv0);
                for (int ch = 2; ch <= 3; ch++)   // UV2: veta de detalle (DetailGrain); UV3: normales suavizadas del contorno
                {
                    var uvn = new System.Collections.Generic.List<Vector4>();
                    mesh.GetUVs(ch, uvn);
                    if (uvn.Count > 0) existing.SetUVs(ch, uvn);
                }
                existing.subMeshCount = mesh.subMeshCount;
                for (int i = 0; i < mesh.subMeshCount; i++) existing.SetTriangles(mesh.GetTriangles(i), i);
                existing.SetNormals(mesh.normals);
                if (mesh.tangents.Length > 0) existing.SetTangents(mesh.tangents);   // normal suavizada del contorno de tinta
                existing.RecalculateBounds();
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        public static GameObject Place(string name, Transform parent, Mesh mesh, Material material, Vector3 position, Quaternion rotation, float scale = 1f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        // ---------------------------------------------------------------- terreno

        private static int BuildTerrain(Transform map)
        {
            const float cell = TerrainSurface.Cell;   // la misma grilla que usa MapBuilder.Surface para apoyar el pasto
            float half = ValleyShape.HalfSize;
            int n = Mathf.CeilToInt(half * 2f / cell);
            var b = new LowPolyMesh();
            for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
            {
                float x0 = -half + i * cell, x1 = x0 + cell, z0 = -half + j * cell, z1 = z0 + cell;
                Vector3 a = Ground(x0, z0), bb = Ground(x0, z1), c = Ground(x1, z1), d = Ground(x1, z0);
                // Diagonal alternada: menos patron visible.
                if (((i + j) & 1) == 0)
                {
                    Tri(b, a, bb, c);
                    Tri(b, a, c, d);
                }
                else
                {
                    Tri(b, a, bb, d);
                    Tri(b, bb, c, d);
                }
            }
            var built = b.Build("Terrain");
            ApplyCavityTone(built, cell);
            SmoothNormals(built);   // sin facetas: la luz pasa de un triangulo al otro sin escalones (pedido de arte)
            var mesh = SaveMesh(built);
            var go = Place("Terrain", map, mesh, GroundMaterial(), Vector3.zero, Quaternion.identity);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.AddComponent<GroundSurface>();
            go.isStatic = true;
            return b.TriangleCount;
        }

        /// <summary>
        /// En la montaña el tono del UV0.w pasa a llevar la concavidad del relieve (0 = arista, 1 = canaleta), por vertice,
        /// para que el shader del suelo la pinte (spec_torre_entorno §1.2). Dentro del area jugable no cambia nada.
        /// </summary>
        private static void ApplyCavityTone(Mesh mesh, float cell)
        {
            const int step = 2, blurPasses = 2;   // laplaciano con paso de 2 celdas (5 m)
            const float gain = 0.30f;
            float half = ValleyShape.HalfSize;
            int size = Mathf.CeilToInt(half * 2f / cell) + 1;
            var h = new float[size, size];
            for (int i = 0; i < size; i++)
            for (int j = 0; j < size; j++)
                h[i, j] = ValleyShape.Height(-half + i * cell, -half + j * cell);

            int At(int i) => Mathf.Clamp(i, 0, size - 1);   // bordes replicados
            var lap = new float[size, size];
            for (int i = 0; i < size; i++)
            for (int j = 0; j < size; j++)
                lap[i, j] = (h[At(i - step), j] + h[At(i + step), j] + h[i, At(j - step)] + h[i, At(j + step)]) / 4f - h[i, j];

            for (int pass = 0; pass < blurPasses; pass++)
            {
                var blurred = new float[size, size];
                for (int i = 0; i < size; i++)
                for (int j = 0; j < size; j++)
                {
                    float sum = 0f;
                    for (int di = -1; di <= 1; di++)
                    for (int dj = -1; dj <= 1; dj++)
                        sum += lap[At(i + di), At(j + dj)];
                    blurred[i, j] = sum / 9f;
                }
                lap = blurred;
            }

            var vertices = mesh.vertices;
            var uv = new System.Collections.Generic.List<Vector4>(vertices.Length);
            mesh.GetUVs(0, uv);
            for (int v = 0; v < uv.Count; v++)
            {
                Vector3 p = vertices[v];
                int i = At(Mathf.RoundToInt((p.x + half) / cell)), j = At(Mathf.RoundToInt((p.z + half) / cell));
                float cavity = Mathf.Clamp01(0.5f + lap[i, j] * gain);
                float k = ValleyShape.Smooth(ValleyShape.PlayableRadius, ValleyShape.PlayableRadius + 6f, new Vector2(p.x, p.z).magnitude);
                Vector4 data = uv[v];
                data.w = Mathf.Lerp(data.w, cavity, k);
                uv[v] = data;
            }
            mesh.SetUVs(0, uv);
        }

        /// <summary>
        /// Normales suaves en una malla de vertices sin compartir (low-poly): suma las normales de las caras (pesadas por
        /// area) de todos los vertices que estan en el mismo lugar. La forma no cambia; cambia la luz. Los datos por cara
        /// (color, UV0) siguen intactos.
        /// </summary>
        public static void SmoothNormals(Mesh mesh)
        {
            var v = mesh.vertices;
            var tris = mesh.triangles;
            var sum = new System.Collections.Generic.Dictionary<Vector3Int, Vector3>(v.Length / 3);
            Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 100f), Mathf.RoundToInt(p.y * 100f), Mathf.RoundToInt(p.z * 100f));
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = v[tris[i]], b = v[tris[i + 1]], c = v[tris[i + 2]];
                Vector3 face = Vector3.Cross(b - a, c - a);
                for (int k = 0; k < 3; k++)
                {
                    var key = Key(v[tris[i + k]]);
                    sum.TryGetValue(key, out Vector3 acc);
                    sum[key] = acc + face;
                }
            }
            var normals = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) normals[i] = sum[Key(v[i])].normalized;
            mesh.normals = normals;
        }

        private static void Tri(LowPolyMesh b, Vector3 a, Vector3 c1, Vector3 c2)
        {
            Vector3 n = Vector3.Cross(c1 - a, c2 - a).normalized;
            Vector3 center = (a + c1 + c2) / 3f;
            float slope = Mathf.Sqrt(Mathf.Max(0f, 1f - n.y * n.y)) / Mathf.Max(n.y, 0.05f);
            b.Tri(a, c1, c2, ValleyShape.GroundColor(center.x, center.z, center.y, slope),
                ValleyShape.GroundWeights(center.x, center.z, center.y, slope));
        }

        /// <summary>
        /// Material del terreno: el mismo shader con el suelo pintado (texturas del equipo en Art/Textures/Ground) y los
        /// pesos de superficie del UV0. Si no existe, se usa el estilizado comun.
        /// </summary>
        private static Material GroundMaterial()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(GroundMaterialPath);
            if (m == null) return lit;
            ApplyMountainLook(m);
            return m;
        }

        /// <summary>Tinte marron de la piedra (rocas sueltas y manchas de roca pintadas en el valle).</summary>
        internal static readonly Color RockBrown = new Color(0.74f, 0.6f, 0.47f);

        private static void ApplyMountainLook(Material m)
        {
            m.SetFloat("_Mountain", 1f);
            m.SetColor("_RockTint", RockBrown);   // revision-pc1: solo tiñe la roca pintada del valle (SplatValley)
            EditorUtility.SetDirty(m);
        }

        public const string GroundMaterialPath = "Assets/_Project/Materials/StylizedGround.mat";
        public const string RockMaterialPath = "Assets/_Project/Materials/StylizedRock.mat";

        /// <summary>
        /// Material de las rocas y estructuras de piedra: el mismo shader con _ROCK_TEX (piedra en las caras grises, musgo
        /// en las verdes; madera y tela quedan con su color). Si no existe, se usa el estilizado comun.
        /// </summary>
        public static Material RockMaterial()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(RockMaterialPath);
            return m != null ? m : lit;
        }

        // ---------------------------------------------------------------- lago

        private static void BuildLake(Transform map)
        {
            var root = new GameObject("Lake").transform;
            root.SetParent(map, false);
            Vector3 center = new Vector3(ValleyShape.LakeCenter.x, ValleyShape.WaterLevel, ValleyShape.LakeCenter.y);
            root.position = center;

            // Superficie: elipse un poco mas grande que la orilla (el terreno la tapa en los bordes).
            var surface = new GameObject("WaterSurface");
            surface.transform.SetParent(root, false);
            var mesh = new Mesh { name = "LakeSurface" };
            const int rings = 8, sides = 40;
            var verts = new System.Collections.Generic.List<Vector3> { Vector3.zero };
            var tris = new System.Collections.Generic.List<int>();
            for (int r = 1; r <= rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    float a = s * Mathf.PI * 2f / sides, k = r / (float)rings * 1.35f;
                    verts.Add(new Vector3(Mathf.Cos(a) * ValleyShape.LakeRadii.x * k, 0f, Mathf.Sin(a) * ValleyShape.LakeRadii.y * k));
                }
            for (int s = 0; s < sides; s++) { tris.Add(0); tris.Add(1 + (s + 1) % sides); tris.Add(1 + s); }
            for (int r = 1; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int a0 = 1 + (r - 1) * sides + s, a1 = 1 + (r - 1) * sides + (s + 1) % sides;
                    int b0 = a0 + sides, b1 = a1 + sides;
                    tris.Add(a0); tris.Add(a1); tris.Add(b1);
                    tris.Add(a0); tris.Add(b1); tris.Add(b0);
                }
            mesh.SetVertices(verts);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh = SaveMesh(mesh);
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r0 = surface.AddComponent<MeshRenderer>();
            r0.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Water.mat");
            r0.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var volume = new GameObject("WaterVolume");
            volume.transform.SetParent(root, false);
            var box = volume.AddComponent<BoxCollider>();
            box.isTrigger = true;
            float depth = ValleyShape.LakeDepth + 1f;
            box.center = new Vector3(0f, -depth / 2f, 0f);
            box.size = new Vector3(ValleyShape.LakeRadii.x * 2.2f, depth, ValleyShape.LakeRadii.y * 2.2f);
            var water = volume.AddComponent<WaterVolume>();
            var so = new SerializedObject(water);
            so.FindProperty("surface").objectReferenceValue = r0;
            so.FindProperty("output").objectReferenceValue = Object.FindFirstObjectByType<Output.SpellOutputController>();
            so.ApplyModifiedProperties();
        }

        // ---------------------------------------------------------------- pinos

        private static Mesh TreeMesh(TreeBuilder.Species s, int variant) =>
            SaveMesh(TreeBuilder.Build(s, variant).Build($"{TreeBuilder.Name(s)}_{variant}"));

        private static int BuildTrees(Transform map)
        {
            var root = new GameObject("Trees").transform;
            root.SetParent(map, false);
            int speciesCount = System.Enum.GetValues(typeof(TreeBuilder.Species)).Length;
            var meshes = new Mesh[speciesCount, TreeBuilder.Variants];
            for (int s = 0; s < speciesCount; s++)
                for (int v = 0; v < TreeBuilder.Variants; v++) meshes[s, v] = TreeMesh((TreeBuilder.Species)s, v);
            // Variedad (arte-mapa5): algunos robles y abedules son arboles del pack CC0, con tope por los tris de Quest.
            var cc0 = new Mesh[TreeBuilder.Cc0Variants];
            for (int v = 0; v < cc0.Length; v++) cc0[v] = SaveMesh(TreeBuilder.BuildCc0(v).Build($"Cc0Tree_{v}"));
            int cc0Common = 0, cc0Twisted = 0;
            var perSpecies = new int[speciesCount];
            int count = 0, tris = 0;
            const float spacing = 5.5f;
            for (float x = -90f; x <= 90f; x += spacing)
            for (float z = -90f; z <= 90f; z += spacing)
            {
                float px = x + Range(-2f, 2f), pz = z + Range(-2f, 2f);
                if (!ValleyShape.CanPlantTree(px, pz)) continue;
                // Mas bosque hacia las montañas y en manchones; claros en el centro.
                float r = new Vector2(px, pz).magnitude;
                float density = Mathf.Lerp(0.12f, 0.75f, ValleyShape.Smooth(30f, 70f, r)) * (0.4f + ValleyShape.Fbm(px * 0.05f, pz * 0.05f, 2));
                if (rng.NextDouble() > density) continue;
                rng.Next(3);   // el pino de antes elegia malla aca: se consume igual para no mover lo que viene despues (rocas)
                var species = TreeBuilder.SpeciesAt(px, pz);
                var mesh = meshes[(int)species, TreeBuilder.VariantAt(px, pz)];
                int extra = TreeBuilder.Cc0At(px, pz, species);   // los pinos dan -1: no se tocan
                if (extra >= 0 && (TreeBuilder.Cc0IsTwisted(extra) ? cc0Twisted < MaxCc0Twisted : cc0Common < MaxCc0Common))
                {
                    mesh = cc0[extra];
                    if (TreeBuilder.Cc0IsTwisted(extra)) cc0Twisted++; else cc0Common++;
                }
                else extra = -1;
                var go = Place(TreeBuilder.Name(species), root, mesh, lit, Ground(px, pz) + Vector3.down * 0.1f, Quaternion.Euler(0f, Range(0f, 360f), 0f), Range(0.8f, 1.35f));
                go.GetComponent<MeshRenderer>().sharedMaterials = new[] { lit, lit };   // tronco y copa (submallas)
                var col = go.AddComponent<CapsuleCollider>();
                Vector2 capsule = extra >= 0 ? TreeBuilder.Cc0Capsule(extra) : TreeBuilder.TrunkCapsule(species);
                col.radius = capsule.x;
                col.height = capsule.y;
                col.center = new Vector3(0f, capsule.y * 0.5f, 0f);
                perSpecies[(int)species]++;
                go.isStatic = true;
                count++;
                tris += mesh.triangles.Length / 3;
            }
            Debug.Log($"[Mapa] {count} arboles (pinos {perSpecies[0]}, robles {perSpecies[1]}, abedules {perSpecies[2]}; del pack CC0 {cc0Common} comunes y {cc0Twisted} retorcidos), {tris} tris.");
            return tris;
        }

        /// <summary>Tope de arboles CC0 entre robles y abedules (comunes ~270 tris, retorcidos ~480; el roble que reemplazan, ~150).</summary>
        private const int MaxCc0Common = 18, MaxCc0Twisted = 3;

        // ---------------------------------------------------------------- rocas

        private static Mesh RockMesh(int variant) => SaveMesh(RockShape(variant, 2, Vector3.one).Build($"Rock_{variant}"));

        /// <summary>
        /// Roca: octaedro subdividido <paramref name="subdivisions"/> veces y deformado con ruido, con musgo en lo que mira para arriba.
        /// piedras-flores14: las rocas del mapa van con 2 subdivisiones (128 caras, que con las normales suaves de MeshSmoothing se ven
        /// redondeadas y entran en un collider convexo) en vez de 1 (32 caras), y menos variación de tono por cara (las caras no se
        /// leen como baldosas). <paramref name="scale"/> la estira (las piedras para tirar del jardín de viento).
        /// </summary>
        public static LowPolyMesh RockShape(int variant, int subdivisions, Vector3 scale)
        {
            var b = new LowPolyMesh();
            Vector3[] o = { Vector3.up, Vector3.right, Vector3.forward, Vector3.left, Vector3.back, Vector3.down };
            int[,] faces = { { 0, 2, 1 }, { 0, 3, 2 }, { 0, 4, 3 }, { 0, 1, 4 }, { 5, 1, 2 }, { 5, 2, 3 }, { 5, 3, 4 }, { 5, 4, 1 } };
            Vector3 Deform(Vector3 v)
            {
                v = v.normalized;
                float k = 0.75f + 0.5f * Mathf.PerlinNoise(v.x * 2.1f + variant * 3.3f, v.z * 2.1f + v.y * 1.7f);
                return Vector3.Scale(new Vector3(v.x * 1.2f, v.y * 0.75f, v.z) * k, scale);
            }
            var stone = new Color(0.58f, 0.55f, 0.52f);
            var moss = new Color(0.33f, 0.55f, 0.25f);
            int face = 0;
            void Emit(Vector3 p, Vector3 q, Vector3 r, int depth)
            {
                if (depth > 0)
                {
                    Vector3 pq = (p + q) / 2f, qr = (q + r) / 2f, rp = (r + p) / 2f;
                    Emit(p, pq, rp, depth - 1);
                    Emit(pq, q, qr, depth - 1);
                    Emit(rp, qr, r, depth - 1);
                    Emit(pq, qr, rp, depth - 1);
                    return;
                }
                Vector3 p0 = Deform(p), p1 = Deform(q), p2 = Deform(r);
                Vector3 n = Vector3.Cross(p1 - p0, p2 - p0).normalized;
                Color c = n.y > 0.65f ? moss : LowPolyMesh.Jitter(stone, 0.05f, face + variant * 31);
                face++;
                b.Tri(p0, p1, p2, c);
            }
            for (int f = 0; f < 8; f++) Emit(o[faces[f, 0]], o[faces[f, 1]], o[faces[f, 2]], subdivisions);
            return b;
        }

        private static int BuildRocks(Transform map)
        {
            var root = new GameObject("Rocks").transform;
            root.SetParent(map, false);
            var meshes = new[] { RockMesh(0), RockMesh(1), RockMesh(2), RockMesh(3) };
            int placed = 0, tries = 0, tris = 0;
            while (placed < 45 && tries++ < 800)
            {
                float px = Range(-75f, 75f), pz = Range(-75f, 75f);
                bool shore = ValleyShape.LakeFactor(px, pz) is float lake && lake > 1.05f && lake < 1.5f;
                if (!shore && !ValleyShape.CanPlantTree(px, pz)) continue;
                float r = new Vector2(px, pz).magnitude;
                float size = r > 55f ? Range(1.5f, 3.5f) : Range(0.5f, 1.6f);
                var mesh = meshes[rng.Next(meshes.Length)];
                var go = Place("Rock", root, mesh, RockMaterial(), Ground(px, pz) + Vector3.down * size * 0.25f,
                    Quaternion.Euler(Range(-8f, 8f), Range(0f, 360f), Range(-8f, 8f)), size);
                var col = go.AddComponent<MeshCollider>();
                col.sharedMesh = mesh;
                col.convex = true;
                go.isStatic = true;
                placed++;
                tris += mesh.triangles.Length / 3;
            }
            return tris;
        }

        // ---------------------------------------------------------------- montañas: bosque del pie y cordon lejano

        /// <summary>
        /// Pinos en la ladera, fuera del area jugable: sin collider y combinados en una malla por cuadrante
        /// (spec_torre_entorno §1.4; place_mountain_pines de torre_entorno.py). rng propio: no mueve arboles ni rocas.
        /// </summary>
        /// <summary>
        /// Lugares de los pinos de la ladera de este Build (cuadrante, variante, matriz): con ellos <see cref="FoliageAllTrees.MountainCrowns"/>
        /// recombina el tronco sin la copa y arma las copas de tarjetas (follaje-todos).
        /// </summary>
        public static readonly System.Collections.Generic.List<(int Sector, int Variant, Matrix4x4 Matrix)> MountainPineInstances =
            new System.Collections.Generic.List<(int, int, Matrix4x4)>();

        /// <summary>Sectores (por ángulo) de los pinos de la ladera: piezas de ~20 m, para que la cámara descarte las de atrás (opt-mapa A7).</summary>
        public const int MountainPineSectors = 24;

        /// <summary>Sector de un pino de la ladera en (x, z): 0..MountainPineSectors-1 por el ángulo alrededor del centro del valle.</summary>
        public static int MountainPineSector(float x, float z)
        {
            float t = Mathf.Atan2(z, x) / (2f * Mathf.PI) + 0.5f;
            return Mathf.Clamp(Mathf.FloorToInt(t * MountainPineSectors), 0, MountainPineSectors - 1);
        }

        /// <summary>Copia de Stylized.mat sin el pase de tinta (InkOutline, LightMode SRPDefaultUnlit): para lo que siempre queda a más de
        /// 40 m, donde el ancho del contorno ya es 0 (_OutlineFadeDist) pero el pase igual se dibujaba (auditoría de render, n.º 2).</summary>
        public const string FarMaterialPath = "Assets/_Project/Materials/Stylized_SinTinta.mat";

        private static Material FarMaterial()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(FarMaterialPath);
            if (m == null)
            {
                m = new Material(lit);
                AssetDatabase.CreateAsset(m, FarMaterialPath);
            }
            else
            {
                m.shader = lit.shader;
                m.CopyPropertiesFromMaterial(lit);
            }
            m.SetShaderPassEnabled("SRPDefaultUnlit", false);
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Lejos y fuera del alcance de la sombra (20-60 m): ni proyecta ni recibe.</summary>
        internal static void NoShadows(GameObject go)
        {
            var r = go.GetComponent<MeshRenderer>();
            if (r == null) return;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private static int BuildMountainPines(Transform map)
        {
            MountainPineInstances.Clear();
            var root = new GameObject("MountainPines").transform;
            root.SetParent(map, false);
            var random = new System.Random(23);
            float Next(float min, float max) => min + (float)random.NextDouble() * (max - min);

            // El pino del valle en versión liviana (TreeBuilder.BuildMountainPine, 4 variantes), con tronco y copa en una sola submalla
            // para combinarlos (mismo material).
            var protos = new Mesh[TreeBuilder.PineVariants];
            for (int v = 0; v < protos.Length; v++)
            {
                protos[v] = TreeBuilder.BuildMountainPine(v).Build($"MountainPine_{v}");
                int[] all = protos[v].triangles;
                protos[v].subMeshCount = 1;
                protos[v].SetTriangles(all, 0);
            }
            var sectors = new System.Collections.Generic.List<CombineInstance>[MountainPineSectors];
            for (int s = 0; s < sectors.Length; s++) sectors[s] = new System.Collections.Generic.List<CombineInstance>();

            const float spacing = 3.5f, jitter = 1.4f, maxHeight = 42f, maxSlope = 1.8f;
            int count = 0, steps = Mathf.FloorToInt(200f / spacing);
            for (int i = 0; i <= steps; i++)
            for (int j = 0; j <= steps; j++)
            {
                float px = -100f + i * spacing + Next(-jitter, jitter), pz = -100f + j * spacing + Next(-jitter, jitter);
                float r = new Vector2(px, pz).magnitude;
                if (r < ValleyShape.PlayableRadius + 1f || r > ValleyShape.MountainEnd - 4f) continue;
                if (ValleyShape.RiverDistance(px, pz) < ValleyShape.RiverHalfWidth + 6f) continue;
                float h = ValleyShape.Height(px, pz);
                if (h > maxHeight) continue;
                float gx = (ValleyShape.Height(px + 1f, pz) - ValleyShape.Height(px - 1f, pz)) / 2f;
                float gz = (ValleyShape.Height(px, pz + 1f) - ValleyShape.Height(px, pz - 1f)) / 2f;
                if (Mathf.Sqrt(gx * gx + gz * gz) > maxSlope) continue;

                // Abajo en manchones y junto a las lomas; arriba solo por el fondo de las canaletas.
                float clump = ValleyShape.Fbm(px * 0.06f + 40f, pz * 0.06f - 9f, 2);
                float footDistance = (r - ValleyShape.FootRadius) / (ValleyShape.FootWidth * 1.4f);
                float nearFoot = Mathf.Exp(-footDistance * footDistance);
                float low = Mathf.Max(ValleyShape.Smooth(0.3f, 0.5f, clump), nearFoot) * (1f - ValleyShape.Smooth(28f, 38f, h));
                float high = ValleyShape.Smooth(0.55f, 0.25f, ValleyShape.Gully(px, pz)) * (1f - ValleyShape.Smooth(28f, 40f, h)) * 0.8f;
                if (random.NextDouble() > Mathf.Max(low, high)) continue;

                int protoIndex = random.Next(protos.Length);
                var proto = protos[protoIndex];
                var matrix = Matrix4x4.TRS(new Vector3(px, h - 0.3f, pz), Quaternion.Euler(0f, Next(0f, 360f), 0f), Vector3.one * Next(1.3f, 2f));
                int sector = MountainPineSector(px, pz);
                sectors[sector].Add(new CombineInstance { mesh = proto, transform = matrix });
                MountainPineInstances.Add((sector, protoIndex, matrix));
                count++;
            }

            int tris = 0;
            var far = FarMaterial();
            for (int s = 0; s < sectors.Length; s++)
            {
                if (sectors[s].Count == 0) continue;
                int vertexCount = 0;
                foreach (var instance in sectors[s]) vertexCount += instance.mesh.vertexCount;
                var combined = new Mesh { name = $"MountainPines_{s}" };
                if (vertexCount > 65535) combined.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                combined.CombineMeshes(sectors[s].ToArray(), true, true);
                tris += combined.triangles.Length / 3;
                var mesh = SaveMesh(combined);
                var go = Place($"MountainPines_{s}", root, mesh, far, Vector3.zero, Quaternion.identity);
                NoShadows(go);   // opt-mapa A7: a más de 66 m, la sombra (20 m en Quest, 60 en PC) no llega
                go.isStatic = true;
            }
            foreach (var proto in protos) Object.DestroyImmediate(proto);
            Debug.Log($"[Mapa] {count} pinos de montaña, {tris} triangulos.");
            return tris;
        }

        /// <summary>
        /// Anillo de cerros azulados a 165-245 m (SM_CordonLejano, spec_torre_entorno §1.5), en las coordenadas del FBX
        /// (centrado en el valle). Colores en gamma como en torre_entorno.py (far_range) y sin textura de detalle.
        /// </summary>
        private static int BuildFarRange(Transform map)
        {
            var b = new LowPolyMesh();
            b.SetDetail(SpellSimulator.Rendering.DetailClassifier.None);
            foreach (var part in WhaProps.Load("Entorno/SM_CordonLejano"))
            {
                Color color = part.Material switch
                {
                    "CordonPie" => new Color(0.47f, 0.56f, 0.70f),
                    "CordonRoca" => new Color(0.56f, 0.64f, 0.78f),
                    "CordonAlto" => new Color(0.66f, 0.72f, 0.84f),
                    "CordonNieve" => new Color(0.90f, 0.93f, 0.98f),
                    _ => part.Color,
                };
                var v = part.Vertices;
                var t = part.Triangles;
                for (int i = 0; i < t.Length; i += 3)
                    b.Tri(v[t[i]], v[t[i + 1]], v[t[i + 2]], color);
            }
            var mesh = SaveMesh(b.Build("FarRange"));
            var go = Place("FarRange", map, mesh, FarMaterial(), Vector3.zero, Quaternion.identity);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.isStatic = true;
            return b.TriangleCount;
        }

        // ---------------------------------------------------------------- luz

        /// <summary>Horizonte del cielo: la niebla usa el mismo color para que el fondo se funda con el cielo.</summary>
        private static readonly Color SkyHorizon = new Color(0.66f, 0.86f, 0.94f);   // #A8DBF0, el celeste de abajo

        /// <summary>Niebla lineal del mapa, en metros (luz26a: empieza antes para tapar el corte cerca/lejos).</summary>
        public const float FogStart = 40f, FogEnd = 240f;

        /// <summary>
        /// Sol, cielo anime (AnimeSky con las nubes del equipo), ambiente y niebla; y el look cel (Genshin) de los
        /// materiales del mapa. Publico para rehacer solo la luz sin regenerar el mapa (menu Map > Apply Lighting).
        /// </summary>
        [MenuItem("SpellSimulator/Map/Apply Lighting")]
        public static void SetupLighting()
        {
            var sun = GameObject.Find("Directional Light");
            if (sun != null)
            {
                sun.transform.rotation = MapSky.SunRotation;   // ambiente 4: pega hacia el Archivo (antes Euler(42, -35, 0))
                var light = sun.GetComponent<Light>();
                light.color = new Color(1f, 0.86f, 0.66f);   // sol calido del estilo "taller" (ARTE_REWORK_PLAN A0, v3)
                light.intensity = 1.35f;
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.85f;
            }

            const string skyPath = "Assets/_Project/Materials/Sky.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (sky == null)
            {
                sky = new Material(Shader.Find("SpellSimulator/AnimeSky"));
                AssetDatabase.CreateAsset(sky, skyPath);
            }
            sky.shader = Shader.Find("SpellSimulator/AnimeSky");
            sky.SetColor("_HorizonColor", SkyHorizon);
            sky.SetColor("_ZenithColor", new Color(0.212f, 0.573f, 0.722f));   // #3692B8 (referencia anime del equipo)
            sky.SetTexture("_CloudTex", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Textures/Sky/tex_sky_clouds_02.png"));
            sky.SetVector("_CloudRepeat", new Vector4(6f, 9f, 0f, 0f));
            // Franjas por encima de las crestas que se ven desde el valle, medidas en la escena (antes fijas en 0,12-0,62 / 0,06-0,36,
            // y las montañas las tapaban). Si cambian las montañas, volver a correr Map > Apply Lighting.
            sky.SetVector("_CloudBand", MapSky.CloudBand());
            sky.SetFloat("_SkyExposure", 0.8f);
            // Sky.mat venia de Skybox/Procedural, con su propio _SunSize (0,04): se pisa para que el sol sea un disco chico.
            sky.SetFloat("_SunSize", 0.9985f);
            sky.SetFloat("_SunGlow", 0.55f);
            sky.SetColor("_GroundColor", new Color(0.62f, 0.72f, 0.8f));
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            // La camara de PC dibujaba un color liso (marron): el cielo solo se ve con Skybox.
            foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                cam.clearFlags = CameraClearFlags.Skybox;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.68f, 0.68f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.72f, 0.68f, 0.66f);
            RenderSettings.ambientGroundColor = new Color(0.4f, 0.36f, 0.3f);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = SkyHorizon;
            // luz26a: la niebla empieza a 40 m (antes 60) para fundir de a poco la lejanía horneada (StylizedFar) y los pinos lejanos
            // combinados. El final queda en 240 m: el cordón lejano está a 165-245 m y sigue asomando igual que antes.
            RenderSettings.fogStartDistance = FogStart;
            RenderSettings.fogEndDistance = FogEnd;

            foreach (string path in new[] { "Assets/_Project/Materials/Stylized.mat", GroundMaterialPath, RockMaterialPath, FarMaterialPath, TowerBuilder.RoofMaterialPath,
                "Assets/_Project/Materials/StylizedGrass.mat" })   // pasto y techo: copia del mundo y material propio (sin-celshading)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m != null) ApplyCelLook(m);
            }
        }

        /// <summary>
        /// sin-celshading (tanda 18): exponente de N·L de los materiales que tenian 2 bandas. Con el sol de Pradera (42 grados) deja el
        /// suelo plano a +2 % y las paredes a -2 % del brillo que tenian con las bandas (con 1, Lambert puro, el suelo subia ~11 %).
        /// </summary>
        public const float SoftLightCurve = 1.6f;

        /// <summary>
        /// Look del shader StylizedLit en el mundo: luz suave (sin bandas toon desde sin-celshading), sombra fria y saturada y
        /// un borde de luz ancho solo del lado del sol. El nombre queda por los llamados de siempre.
        /// </summary>
        public static void ApplyCelLook(Material m)
        {
            m.SetFloat("_LightCurve", SoftLightCurve);
            m.SetColor("_ShadowTint", new Color(0.86f, 0.86f, 0.97f));
            m.SetFloat("_ShadowSaturation", 1.2f);
            m.SetFloat("_RimStrength", 0.28f);
            m.SetFloat("_RimSharpness", 1f);
            m.SetFloat("_RimCut", 0.66f);
            if (AssetDatabase.GetAssetPath(m) == GroundMaterialPath) ApplyMountainLook(m);
            if (AssetDatabase.GetAssetPath(m) == RockMaterialPath)
            {
                ApplyRockLook(m);
                ApplySpellRockLook(AssetDatabase.LoadAssetAtPath<Material>(SpellRockMaterialPath), m);   // torre17
            }
            EditorUtility.SetDirty(m);
        }

        /// <summary>
        /// Piedra marrón y mate (piedras-flores14, pedido de Tamara: «se ven muy brillantes»). StylizedLit no tiene specular ni
        /// smoothness: el brillo de la roca era el borde de luz recortado (rim) y la textura gris clara a pleno sol. La misma
        /// textura con su mapa de normales, teñida de marrón y un poco más oscura; rim bajo y suave y
        /// las grietas del mapa de normales un poco más marcadas (con las normales suaves las caras ya no hacen el relieve).
        /// </summary>
        private static void ApplyRockLook(Material m)
        {
            m.SetColor("_RockTint", RockBrown);
            m.SetFloat("_RimStrength", 0.1f);
            m.SetFloat("_RimSharpness", 0.35f);
            m.SetFloat("_RockNormalStrength", 0.9f);
        }

        /// <summary>Material compartido de las rocas y piezas de los hechizos de tierra (lo usan RockSpell y EarthShapes via ElementLook).</summary>
        public const string SpellRockMaterialPath = "Assets/_Project/Materials/SpellRock.mat";
        /// <summary>Filo de luz de las rocas de los hechizos: casi nada (de cerca y en la mano brillaban, torre17).</summary>
        public const float SpellRockRim = 0.05f;

        /// <summary>
        /// Rocas de los hechizos de tierra (torre17, Tamara: «feas, muy brillantes y poco piedrosas»): el mismo aspecto que las piedras
        /// del mapa (<paramref name="rock"/> = StylizedRock: textura de piedra con su mapa de normales, teñida de marrón), con la textura
        /// pegada al objeto (_RockObjectSpace: la roca se mueve y gira) y casi sin filo de luz. Sigue siendo UN material compartido por
        /// todos los casts (opt-vfx, opt-romper): esto solo reescribe el asset. Las particulas de tierra que lo usan tienen color
        /// saturado y el shader no les pone piedra (solo a las caras grises), asi que quedan igual.
        /// </summary>
        public static void ApplySpellRockLook(Material spell, Material rock)
        {
            if (spell == null || rock == null) return;
            spell.shader = rock.shader;
            spell.CopyPropertiesFromMaterial(rock);
            spell.SetFloat("_RockTexOn", 1f);
            spell.EnableKeyword("_ROCK_TEX");
            spell.SetFloat("_RockObjectSpace", 1f);
            spell.SetFloat("_RimStrength", SpellRockRim);
            EditorUtility.SetDirty(spell);
        }

        // ---------------------------------------------------------------- objetos de juego

        private static void RelocateGameplay()
        {
            // Lo que era del laboratorio y no va en el mapa; los blancos y munecos del entrenamiento viejo se quitaron (2026-12-06).
            foreach (var name in new[] { "Floor", "Pond", "LooseStone", "TestProps", "Dummy_A", "Dummy_B", "Props_Field" })
            {
                var go = GameObject.Find(name);
                if (go != null) Object.DestroyImmediate(go);
            }

            // Papel de plantilla en el taller del bazar del Archivo: acostado en el piso junto a la mesa de herramientas (antes flotaba
            // a 2 m, KI-180). Sigue kinematico hasta que se lo agarra.
            var paperTemplate = GameObject.Find("PaperCanvas");
            if (paperTemplate != null)
            {
                Vector3 p = WorkshopGround(WorkshopLayout.PaperCanvas);
                paperTemplate.transform.SetPositionAndRotation(new Vector3(p.x, p.y + PaperTemplateLift, p.z),
                    Quaternion.Euler(0f, WorkshopLayout.YawDegrees, 0f) * Quaternion.Euler(90f, 0f, 0f));
            }

            // Mesa de herramientas del taller del bazar, con lapiz, pincel, goma, trapo y tintero FIJO encima (kinematico: se
            // apoya a ras de la cubierta, 0.82 m; lo demas cae desde un poco mas arriba).
            var mapRoot = GameObject.Find("Map").transform;
            Vector3 tableAt = WorkshopGround(WorkshopLayout.ToolTable);
            fieldToolTable = tableAt;
            TowerBuilder.Table(mapRoot, lit, "ToolTable", tableAt - mapRoot.position, WorkshopLayout.YawDegrees, 1.6f, 0.7f);
            float x = -0.6f;
            foreach (var name in new[] { "Pen", "Brush", "Eraser", "Rag", "Inkwell" })
            {
                var go = GameObject.Find(name);
                if (go == null) continue;
                go.transform.position = tableAt + WorkshopLayout.Offset(new Vector3(x, name == "Inkwell" ? 0.82f : 0.95f, 0f));
                x += 0.3f;
            }

            var player = GameObject.Find("Player");
            if (player != null)
            {
                // Nace dentro de la torre, un paso despues de la puerta, mirando el atril con el libro de los cuatro elementos.
                player.transform.position = TowerOrigin() + new Vector3(0f, 1.7f, -3.6f);
                player.transform.rotation = Quaternion.Euler(0f, -52f, 0f);
                // Tutorial / nexo / reaparicion (Docs/MAPA_FLUJO_PLAN.md, paso N): quien lo ubica en juego es PlayerSpawn.
                if (player.GetComponent<Player.PlayerSpawn>() == null) player.AddComponent<Player.PlayerSpawn>();
                // Vida en Libre (paso V): daño de hechizos, regeneracion, reaparecer en el nexo al morir e interruptor «sin daño».
                if (player.GetComponent<Player.PlayerVitality>() == null) player.AddComponent<Player.PlayerVitality>();
                // PlayerSpawn reemplaza al Respawnable del jugador (que lo devolvia a su pose inicial en la torre).
                var playerRespawnable = player.GetComponent<World.Respawnable>();
                if (playerRespawnable != null) Object.DestroyImmediate(playerRespawnable);
            }

            // Escritorio de la biblioteca: un papel horizontal que emite por la cara con tinta (hacia arriba).
            var desk = GameObject.Find("LibraryDesk");
            var paper = GameObject.Find("PaperCanvas");
            if (desk != null && paper != null && GameObject.Find("DeskPaper") == null)
            {
                var deskPaper = Object.Instantiate(paper, desk.transform.position + Vector3.up * 0.86f, Quaternion.Euler(90f, 0f, 0f));
                deskPaper.name = "DeskPaper";
                deskPaper.transform.localScale = new Vector3(0.7f, 0.7f, deskPaper.transform.localScale.z);
                var rb = deskPaper.GetComponent<Rigidbody>();
                if (rb != null) rb.isKinematic = true;
                var canvas = deskPaper.GetComponent<DrawingCanvas>();
                var so = new SerializedObject(canvas);
                so.FindProperty("emissionSide").enumValueIndex = (int)EmissionSide.InkSide;
                so.ApplyModifiedProperties();
            }
            // El papel del escritorio vive fuera de Map (no se regenera): se lo vuelve a apoyar si el escritorio se movio.
            var existingDeskPaper = GameObject.Find("DeskPaper");
            if (desk != null && existingDeskPaper != null)
                existingDeskPaper.transform.SetPositionAndRotation(desk.transform.position + Vector3.up * 0.86f, Quaternion.Euler(90f, 0f, 0f));
        }

        private static Vector3 fieldToolTable;

        /// <summary>Lapiz, pincel plano y brocha de plantilla: en una segunda fila de la mesa del taller del bazar (los clones salen de ahi).</summary>
        private static void PlaceTierTemplates()
        {
            var pen = GameObject.Find("Pen");
            if (pen == null) return;
            float x = -0.6f;
            foreach (var name in new[] { "Pencil", "FlatBrush", "BigBrush" })
            {
                var go = GameObject.Find(name);
                if (go == null) continue;
                go.transform.SetPositionAndRotation(fieldToolTable + WorkshopLayout.Offset(new Vector3(x, 0.95f, 0.22f)), pen.transform.rotation);
                x += 0.3f;
            }
        }

        /// <summary>
        /// Tintero PORTATIL normal suelto en la mesa del taller del bazar, delante del FIJO (x 0.6). Vive en la raiz
        /// como los clones de TowerProps.Tools y se rehace por nombre (idempotente).
        /// </summary>
        private static void FieldPortableInkwell()
        {
            const string name = "InkwellPortable_Field";
            var old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
            var source = GameObject.Find("Inkwell");
            if (source == null) return;
            var clone = Object.Instantiate(source);
            clone.name = name;
            clone.transform.SetPositionAndRotation(fieldToolTable + WorkshopLayout.Offset(new Vector3(0.62f, 0.85f, -0.24f)), Quaternion.Euler(0f, 200f + WorkshopLayout.YawDegrees, 0f));
            ToolModels.MakeInkwell(clone, lit, Core.InkKind.Normal, true);
            var respawn = clone.GetComponent<World.Respawnable>();
            if (respawn != null) Object.DestroyImmediate(respawn);
            clone.AddComponent<World.Respawnable>();
            Undo.RegisterCreatedObjectUndo(clone, name);
        }

        /// <summary>Altura (m) del papel de plantilla sobre el piso del taller: apenas por encima para que no se hunda en el terreno.</summary>
        private const float PaperTemplateLift = 0.03f;

        /// <summary>Posiciones originales en el laboratorio (para que regenerar no acumule desplazamientos).</summary>
        private static readonly System.Collections.Generic.Dictionary<string, Vector3> LabPositions = new System.Collections.Generic.Dictionary<string, Vector3>
        {
            { "Pen", new Vector3(0.28f, 1.0f, -1.36f) },
            { "Brush", new Vector3(0.46f, 1.0f, -1.36f) },
            { "Eraser", new Vector3(-0.24f, 0.8f, -1.4f) },
            { "Rag", new Vector3(0.11f, 0.8f, -1.4f) },
            { "Inkwell", new Vector3(-0.6f, 0.9f, -1.4f) }
        };
    }
}

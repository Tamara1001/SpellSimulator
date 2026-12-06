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
            EnsureCanvasTemplate();
            rng = new System.Random(Seed);
            lit = StylizedMaterial();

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
            tris += TowerBuilder.Build(map, lit, TowerOrigin());
            var output = Object.FindFirstObjectByType<Output.SpellOutputController>();
            MapDetails.BuildWaterfall(map, output);
            WaterShore.Bake();
            tris += MapDetails.BuildGrass(map, lit, rng);
            MapDetails.AmbientLeaves(map);
            MapDetails.TowerAmbience(GameObject.Find("Tower").transform, lit, output);
            MapDetails.LibraryBooks(GameObject.Find("Tower").transform, lit);
            SetupLighting();
            RelocateGameplay();
            MapDetails.Papers(TowerOrigin(), lit, map);
            Vector3 stampTable = TrainingGround(TrainingLayout.StampTable);
            MapDetails.Stamps(map, lit, stampTable, TowerOrigin() + new Vector3(0.5f, 0.9f, 0.3f));
            MapContraptions.Build(map, lit, TrainingGround(TrainingLayout.Contraptions));
            // Laboratorio v2 en su sitio de MapStructures (pradera sureste), de cara a la pista.
            if (MapStructures.TryGetSite("Laboratory", out Vector2 labSite, out Vector2 labFront)) MapLab.Build(map, lit, labSite, labFront);
            else Debug.LogWarning("[Mapa] falta el sitio «Laboratory» en MapStructures: no se genera el laboratorio.");
            MapDetails.PostProcess();
            ToolModels.Apply(lit);
            PlaceTierTemplates();
            FieldPortableInkwell();
            TowerProps.Build(map, lit, TowerOrigin());
            FieldExtraToolTable(map);   // lo que se saco de las mesas del piso 1: pincel, trapo, tintero resistente, cinturon
            MapTowerMap.Build(map, lit, TowerOrigin());
            MapTutorial.Build(map, lit, TowerOrigin());   // torre-tutorial: barrera, palanca de salteo, faroles y terraza
            MapBelt.Build(map, lit, ExtraToolTableAt() + TrainingLayout.Offset(new Vector3(0.55f, 0.822f, 0f)));   // cinturon en la segunda mesa del campo
            CanvasDesigns.Build(map, lit, TowerOrigin(), stampTable);
            FieldExtraTableNotebooks(map);   // cuadernos y hojas que estaban en la mesa chica del piso 1
            MapStructures.Build(map, lit);   // torre de vigia, cabanas, cueva, peñascos, circulo, santuario, puesto y portales
            MapSignposts.Build(map, lit);    // postes con flechas del Nexo y del Archivo (despues de MapStructures: usan el piso real)
            MapWhaTiles.Build(map, lit);     // baldosas WHA en el camino Nexo -> laboratorio (ARTE A2; enganche WhaTilePath)
            MapBeacons.FieldBanners(map, lit);   // estandartes de los campos que se encienden al leer su libro (paso 11, D27)
            MovablesSetup.Apply(map, lit);
            InteractionSetup.Apply();
            FlammableSetup.Apply();
            UISetup.Apply();

            int kept = MapLayout.ApplyAndRecord(scene);
            Debug.Log($"[MapLayout] ajustes manuales detectados: {manual}; reaplicados: {kept}");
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

        public static Vector3 TowerOrigin() => Ground(ValleyShape.TowerCenter.x, ValleyShape.TowerCenter.y);

        /// <summary>Punto sobre el terreno del entrenamiento base: desplazamiento local (derecha, adelante) desde el atril (<see cref="TrainingLayout"/>).</summary>
        public static Vector3 TrainingGround(Vector2 local)
        {
            Vector2 w = TrainingLayout.ToWorld(local);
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

        public static Mesh SaveMesh(Mesh mesh)
        {
            string path = $"{GeneratedFolder}/{mesh.name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                // Se reescribe con la API de Mesh (no CopySerialized): con CopySerialized el editor seguia dibujando la malla
                // vieja en la misma sesion (cache de GPU), aunque el asset ya tuviera la nueva.
                existing.Clear();
                existing.indexFormat = mesh.indexFormat;
                existing.SetVertices(mesh.vertices);
                if (mesh.colors.Length > 0) existing.SetColors(mesh.colors);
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
            const float cell = 2.5f;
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
            SmoothNormals(built);   // sin facetas: la luz pasa de un triangulo al otro sin escalones (pedido de arte)
            var mesh = SaveMesh(built);
            var go = Place("Terrain", map, mesh, GroundMaterial(), Vector3.zero, Quaternion.identity);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            go.AddComponent<GroundSurface>();
            go.isStatic = true;
            return b.TriangleCount;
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
            return m != null ? m : lit;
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
                var go = Place(TreeBuilder.Name(species), root, mesh, lit, Ground(px, pz) + Vector3.down * 0.1f, Quaternion.Euler(0f, Range(0f, 360f), 0f), Range(0.8f, 1.35f));
                go.GetComponent<MeshRenderer>().sharedMaterials = new[] { lit, lit };   // tronco y copa (submallas)
                var col = go.AddComponent<CapsuleCollider>();
                Vector2 capsule = TreeBuilder.TrunkCapsule(species);
                col.radius = capsule.x;
                col.height = capsule.y;
                col.center = new Vector3(0f, capsule.y * 0.5f, 0f);
                perSpecies[(int)species]++;
                go.isStatic = true;
                count++;
                tris += mesh.triangles.Length / 3;
            }
            Debug.Log($"[Mapa] {count} arboles (pinos {perSpecies[0]}, robles {perSpecies[1]}, abedules {perSpecies[2]}).");
            return tris;
        }

        // ---------------------------------------------------------------- rocas

        private static Mesh RockMesh(int variant)
        {
            // Octaedro subdividido una vez, deformado con ruido: roca facetada.
            var b = new LowPolyMesh();
            Vector3[] o = { Vector3.up, Vector3.right, Vector3.forward, Vector3.left, Vector3.back, Vector3.down };
            int[,] faces = { { 0, 2, 1 }, { 0, 3, 2 }, { 0, 4, 3 }, { 0, 1, 4 }, { 5, 1, 2 }, { 5, 2, 3 }, { 5, 3, 4 }, { 5, 4, 1 } };
            Vector3 Deform(Vector3 v)
            {
                v = v.normalized;
                float k = 0.75f + 0.5f * Mathf.PerlinNoise(v.x * 2.1f + variant * 3.3f, v.z * 2.1f + v.y * 1.7f);
                return new Vector3(v.x * 1.2f, v.y * 0.75f, v.z) * k;
            }
            var stone = new Color(0.58f, 0.55f, 0.52f);
            var moss = new Color(0.33f, 0.55f, 0.25f);
            for (int f = 0; f < 8; f++)
            {
                Vector3 a = o[faces[f, 0]], c1 = o[faces[f, 1]], c2 = o[faces[f, 2]];
                Vector3 ab = (a + c1) / 2f, bc = (c1 + c2) / 2f, ca = (c2 + a) / 2f;
                Vector3[,] sub = { { a, ab, ca }, { ab, c1, bc }, { ca, bc, c2 }, { ab, bc, ca } };
                for (int s = 0; s < 4; s++)
                {
                    Vector3 p0 = Deform(sub[s, 0]), p1 = Deform(sub[s, 1]), p2 = Deform(sub[s, 2]);
                    Vector3 n = Vector3.Cross(p1 - p0, p2 - p0).normalized;
                    Color c = n.y > 0.65f ? moss : LowPolyMesh.Jitter(stone, 0.12f, f * 4 + s + variant * 31);
                    b.Tri(p0, p1, p2, c);
                }
            }
            return SaveMesh(b.Build($"Rock_{variant}"));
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

        // ---------------------------------------------------------------- luz

        /// <summary>Horizonte del cielo: la niebla usa el mismo color para que el fondo se funda con el cielo.</summary>
        private static readonly Color SkyHorizon = new Color(0.66f, 0.86f, 0.94f);   // #A8DBF0, el celeste de abajo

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
                sun.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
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
            // Franjas por encima de las montañas del valle (tapan el cielo hasta ~0,3 de altura).
            sky.SetVector("_CloudRepeat", new Vector4(6f, 9f, 0f, 0f));
            sky.SetVector("_CloudBand", new Vector4(0.12f, 0.62f, 0.06f, 0.36f));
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
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 240f;

            foreach (string path in new[] { "Assets/_Project/Materials/Stylized.mat", GroundMaterialPath, RockMaterialPath })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m != null) ApplyCelLook(m);
            }
        }

        /// <summary>
        /// Look cel (Genshin) del shader StylizedLit: dos tonos de luz con borde limpio, sombra fria y saturada y un
        /// borde de luz recortado solo del lado del sol.
        /// </summary>
        public static void ApplyCelLook(Material m)
        {
            m.SetFloat("_Bands", 2f);
            m.SetFloat("_Softness", 0.06f);
            m.SetColor("_ShadowTint", new Color(0.86f, 0.86f, 0.97f));
            m.SetFloat("_ShadowSaturation", 1.2f);
            m.SetFloat("_RimStrength", 0.28f);
            m.SetFloat("_RimSharpness", 1f);
            m.SetFloat("_RimCut", 0.66f);
            EditorUtility.SetDirty(m);
        }

        // ---------------------------------------------------------------- objetos de juego

        private static void RelocateGameplay()
        {
            // Lo que era del laboratorio y no va en el mapa.
            foreach (var name in new[] { "Floor", "Pond", "LooseStone" })
            {
                var go = GameObject.Find(name);
                if (go != null) Object.DestroyImmediate(go);
            }

            // Entrenamiento base (TrainingLayout): el papel del laboratorio mira a los blancos y munecos, igual que antes,
            // pero rotado al frente del sitio nuevo. La posicion del laboratorio original es relativa al atril (0, 2).
            Quaternion facing = Quaternion.Euler(0f, TrainingLayout.YawDegrees, 0f);
            foreach (var name in new[] { "TestProps", "PaperCanvas", "Dummy_A", "Dummy_B" })
            {
                var go = GameObject.Find(name);
                if (go == null || !LabPositions.TryGetValue(name, out var lab)) continue;
                Vector2 w = TrainingLayout.ToWorld(new Vector2(lab.x, lab.z - 2f));
                go.transform.SetPositionAndRotation(new Vector3(w.x, lab.y - 0.5f + ValleyShape.Height(w.x, w.y), w.y), facing);
            }

            // Mesa de herramientas al lado del atril, con lapiz, pincel, goma, trapo y tintero FIJO encima (kinematico: se
            // apoya a ras de la cubierta, 0.82 m; lo demas cae desde un poco mas arriba).
            var mapRoot = GameObject.Find("Map").transform;
            Vector3 tableAt = TrainingGround(TrainingLayout.ToolTable);
            fieldToolTable = tableAt;
            TowerBuilder.Table(mapRoot, lit, "ToolTable", tableAt - mapRoot.position, TrainingLayout.YawDegrees, 1.6f, 0.7f);
            float x = -0.6f;
            foreach (var name in new[] { "Pen", "Brush", "Eraser", "Rag", "Inkwell" })
            {
                var go = GameObject.Find(name);
                if (go == null) continue;
                go.transform.position = tableAt + TrainingLayout.Offset(new Vector3(x, name == "Inkwell" ? 0.82f : 0.95f, 0f));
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

        /// <summary>Lapiz, pincel plano y brocha de plantilla: en una segunda fila de la mesa de herramientas del campo (los clones salen de ahi).</summary>
        private static void PlaceTierTemplates()
        {
            var pen = GameObject.Find("Pen");
            if (pen == null) return;
            float x = -0.6f;
            foreach (var name in new[] { "Pencil", "FlatBrush", "BigBrush" })
            {
                var go = GameObject.Find(name);
                if (go == null) continue;
                go.transform.SetPositionAndRotation(fieldToolTable + TrainingLayout.Offset(new Vector3(x, 0.95f, 0.22f)), pen.transform.rotation);
                x += 0.3f;
            }
        }

        private static Vector3 ExtraToolTableAt() => TrainingGround(TrainingLayout.ExtraToolTable);

        /// <summary>
        /// Segunda mesa de herramientas del campo (detras de la primera): recibe lo que se saco de las mesas del piso 1 de la torre
        /// (que ahora tienen solo lo del tutorial de la tierra): pincel, trapo y tintero resistente; el cinturon y los cuadernos se suman despues.
        /// </summary>
        private static void FieldExtraToolTable(Transform map)
        {
            Vector3 at = ExtraToolTableAt();
            TowerBuilder.Table(map, lit, "ToolTable_B", at - map.position, TrainingLayout.YawDegrees, 1.6f, 0.7f);
            TowerProps.ToolsAt(at, TrainingLayout.YawDegrees, 1.6f, 0.7f,
                new[] { "FlatBrush", "Brush", "BigBrush", "Rag", TowerProps.PortableTemplate(Core.InkKind.Resistant) }, 0.3f, 0.15f, lit, 20);
        }

        /// <summary>Los dos cuadernos y las dos hojas de la mesa chica del piso 1, ahora en la segunda mesa del campo.</summary>
        private static void FieldExtraTableNotebooks(Transform map)
        {
            var template = GameObject.Find("PaperCanvas");
            if (template == null) return;
            Vector3 at = ExtraToolTableAt() + Vector3.up * 0.82f;
            float yaw = TrainingLayout.YawDegrees;
            Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
            GameObject[] sheets =
            {
                CanvasDesigns.NotebookAt(template, lit, "Study_Notebook_A", at + TrainingLayout.Offset(new Vector3(-0.62f, 0.012f, 0.1f)), rot * Quaternion.Euler(90f, 10f, 0f), 0.24f, 0.32f),
                CanvasDesigns.NotebookAt(template, lit, "Study_Notebook_B", at + TrainingLayout.Offset(new Vector3(-0.34f, 0.012f, -0.1f)), rot * Quaternion.Euler(90f, -20f, 0f), 0.2f, 0.28f),
                CanvasDesigns.SheetAt(template, "Study_Sheet_A", at + TrainingLayout.Offset(new Vector3(-0.5f, 0.03f, 0.1f)), rot * Quaternion.Euler(90f, 5f, 0f), 0.3f, false),
                CanvasDesigns.SheetAt(template, "Study_Sheet_B", at + TrainingLayout.Offset(new Vector3(-0.45f, 0.05f, 0.14f)), rot * Quaternion.Euler(90f, 40f, 0f), 0.3f, false),
            };
            foreach (var g in sheets) g.transform.SetParent(map, true);
        }

        /// <summary>
        /// Tintero PORTATIL normal suelto en la mesa de herramientas del campo, delante del FIJO (x 0.6). Vive en la raiz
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
            clone.transform.SetPositionAndRotation(fieldToolTable + TrainingLayout.Offset(new Vector3(0.62f, 0.85f, -0.24f)), Quaternion.Euler(0f, 200f + TrainingLayout.YawDegrees, 0f));
            ToolModels.MakeInkwell(clone, lit, Core.InkKind.Normal, true);
            var respawn = clone.GetComponent<World.Respawnable>();
            if (respawn != null) Object.DestroyImmediate(respawn);
            clone.AddComponent<World.Respawnable>();
            Undo.RegisterCreatedObjectUndo(clone, name);
        }

        /// <summary>Posiciones originales en el laboratorio (para que regenerar no acumule desplazamientos).</summary>
        private static readonly System.Collections.Generic.Dictionary<string, Vector3> LabPositions = new System.Collections.Generic.Dictionary<string, Vector3>
        {
            { "TestProps", Vector3.zero },
            { "PaperCanvas", new Vector3(0f, 2.5f, 2f) },
            { "Dummy_A", new Vector3(0f, 0.5f, 11f) },
            { "Dummy_B", new Vector3(-3.5f, 0.5f, 5f) },
            { "Pen", new Vector3(0.28f, 1.0f, -1.36f) },
            { "Brush", new Vector3(0.46f, 1.0f, -1.36f) },
            { "Eraser", new Vector3(-0.24f, 0.8f, -1.4f) },
            { "Rag", new Vector3(0.11f, 0.8f, -1.4f) },
            { "Inkwell", new Vector3(-0.6f, 0.9f, -1.4f) }
        };
    }
}

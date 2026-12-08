using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Prueba del follaje de tarjetas en Pradera (pedido del artista: probar antes de cambiar todo): importa el arte del equipo
    /// (hojas, flores, patron de arbusto y polvo de erosion), arma los materiales StylizedFoliage, cambia la copa de TRES
    /// robles cerca del lago por tres formas de copa distintas (A esparcida, B paraguas, C racimos), planta arbustos (con y
    /// sin flores) y reparte manchones de flores sobre el pasto del mapa, cada uno de un solo grupo de color.
    /// <para>follaje-lucio (2026-12-08): arbustos, flores y cabezas de flor del pasto salen del Build (<see cref="MapFoliage"/> llama a
    /// <see cref="EnsureMaterials"/> y <see cref="BushesAndFlowers"/>); el menú sigue sirviendo para reimportar el arte del equipo
    /// desde la carpeta del artista. Los tres robles de prueba ya no: sus copas quedaron como datos en <see cref="FoliageRollout"/>.</para>
    /// </summary>
    public static class FoliagePrototype
    {
        public const string FoliageFolder = "Assets/_Project/Art/Textures/Foliage";
        public const string OakAtlasPath = FoliageFolder + "/tex_leaves_oak_01.png";
        public const string FlowerAtlasPath = FoliageFolder + "/tex_flowers_01.png";
        public const string BushPatternPath = FoliageFolder + "/tex_bush_oak_pattern_01.png";
        public const string ErodePath = FoliageFolder + "/tex_foliage_erode_01.png";
        public const string OakMaterialPath = "Assets/_Project/Materials/StylizedFoliage_Oak.mat";
        public const string FlowerMaterialPath = "Assets/_Project/Materials/StylizedFoliage_Flowers.mat";
        /// <summary>Las flores (tarjetas de 10-28 cm) se borran de lejos: de 24 m a 34 m de la cámara (revision-pc1).</summary>
        public const float FlowerFadeStart = 24f, FlowerFadeEnd = 34f;
        public const string BushMaterialPath = "Assets/_Project/Materials/StylizedFoliage_Bush.mat";
        public const string OakLooseAtlasPath = FoliageFolder + "/tex_leaves_oak_loose_01.png";
        public const string BushLeafAtlasPath = FoliageFolder + "/tex_leaves_bush_01.png";
        public const string BushLooseAtlasPath = FoliageFolder + "/tex_leaves_bush_loose_01.png";
        public const string OakLooseMaterialPath = "Assets/_Project/Materials/StylizedFoliage_OakLoose.mat";
        public const string BushLeafMaterialPath = "Assets/_Project/Materials/StylizedFoliage_BushLeaves.mat";
        public const string BushLooseMaterialPath = "Assets/_Project/Materials/StylizedFoliage_BushLoose.mat";
        private const string ArtistFolder = "E:/Imagenes --- ---/Spell-Simulator-Capturas";
        public const string PrototypeName = "FoliagePrototype";
        /// <summary>Centro de la primera prueba (al norte del lago): los arbustos de muestra van alrededor.</summary>
        public static readonly Vector3 PrototypeNear = new Vector3(-30.2f, 0f, 10.9f);

        /// <summary>Los seis materiales StylizedFoliage del follaje (creados o actualizados con los mismos parámetros de siempre).</summary>
        public struct FoliageMaterials
        {
            public Material Oak, OakLoose, Flower, Bush, BushLeaf, BushLoose;
        }

        /// <summary>
        /// Crea o actualiza los materiales del follaje con las texturas que ya están en el proyecto (no reimporta el arte).
        /// Idempotente. Devuelve false si falta alguna textura del atlas.
        /// </summary>
        public static bool EnsureMaterials(out FoliageMaterials m)
        {
            m = default;
            foreach (var path in new[] { OakAtlasPath, OakLooseAtlasPath, FlowerAtlasPath, BushPatternPath, BushLeafAtlasPath, BushLooseAtlasPath, ErodePath })
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null) { Debug.LogError($"[Follaje] falta la textura {path}"); return false; }
            var erode = AssetDatabase.LoadAssetAtPath<Texture2D>(ErodePath);
            m.Oak = Material(OakMaterialPath, OakAtlasPath, 0.12f, 5f, 0.03f, erode, 0.6f);
            m.OakLoose = Material(OakLooseMaterialPath, OakLooseAtlasPath, 0.14f, 5f, 0.05f, erode, 0.3f);
            m.Flower = Material(FlowerMaterialPath, FlowerAtlasPath, 0.05f, 0.4f, 0.01f, null, 0f);
            m.Flower.SetFloat("_GroundBurn", 1f);   // piedras-flores14: las flores se queman con el pasto (GrassFire)
            m.Flower.SetVector("_FarFade", new Vector4(FlowerFadeStart, FlowerFadeEnd, 0f, 0f));   // revision-pc1: de lejos se borran
            UnityEditor.EditorUtility.SetDirty(m.Flower);
            m.Bush = Material(BushMaterialPath, BushPatternPath, 0.04f, 1.2f, 0f, null, 0f);
            m.BushLeaf = Material(BushLeafMaterialPath, BushLeafAtlasPath, 0.05f, 1.2f, 0.02f, erode, 0.4f);
            m.BushLoose = Material(BushLooseMaterialPath, BushLooseAtlasPath, 0.06f, 1.2f, 0.04f, erode, 0.25f);
            return true;
        }

        /// <summary>Celdas del atlas de flores (4x4, fila 0 = abajo de la imagen) por grupo de color.</summary>
        public static readonly int[] WhiteFlowers = { 1, 2, 12, 13, 15 };
        public static readonly int[] PinkRedFlowers = { 0, 3, 8, 9, 10, 11, 14 };
        public static readonly int[] BlueFlowers = { 4, 5, 6, 7 };

        /// <summary>Componentes opacos mas chicos que esto (fraccion de la celda del atlas) se borran: son motitas.</summary>
        private const float MinIslandFraction = 0.004f;
        private const int Dilation = 6;

        [MenuItem("SpellSimulator/Map/Foliage Prototype (robles, arbustos y flores)")]
        public static void BuildFromMenu() => Debug.Log(Build());

        public static string Build()
        {
            Directory.CreateDirectory(FoliageFolder);
            string log = ImportAtlas(Path.Combine(ArtistFolder, "hojas_roble1-nuevo.png"), OakAtlasPath, 2, true, TextureWrapMode.Clamp) + "\n"
                + ImportAtlas(Path.Combine(ArtistFolder, "flores1.png"), FlowerAtlasPath, 4, true, TextureWrapMode.Clamp) + "\n"
                + ImportAtlas(Path.Combine(ArtistFolder, "hojas_roble1-patronArusto2.png"), BushPatternPath, 1, false, TextureWrapMode.Repeat) + "\n"
                + ImportAtlas(Path.Combine(ArtistFolder, "hojas_desperdigadas1.png"), OakLooseAtlasPath, 2, true, TextureWrapMode.Clamp) + "\n"
                + ImportAtlas(Path.Combine(ArtistFolder, "hojas_roble2-nuevo.png"), BushLeafAtlasPath, 2, true, TextureWrapMode.Clamp) + "\n"
                + ImportAtlas(Path.Combine(ArtistFolder, "hojas_desperdigadas2.png"), BushLooseAtlasPath, 2, true, TextureWrapMode.Clamp) + "\n"
                + ImportAtlas(Path.Combine(ArtistFolder, "polvo2.png"), ErodePath, 2, false, TextureWrapMode.Clamp) + "\n";
            if (!EnsureMaterials(out FoliageMaterials mats)) return log + "Faltan texturas del follaje";
            var oakMat = mats.Oak;
            var oakLooseMat = mats.OakLoose;

            var map = GameObject.Find("Map");
            if (map == null) return log + "Falta Map en la escena";

            // Tres robles cerca de la primera prueba: cada uno con una forma de copa.
            var near = PrototypeNear;
            var oaks = new List<MeshRenderer>();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                var filter = r.GetComponent<MeshFilter>();
                if (filter != null && filter.sharedMesh != null && filter.sharedMesh.name.StartsWith("Oak_")) oaks.Add(r);
            }
            oaks.Sort((a, b) => Vector3.Distance(Flat(a.transform.position), near).CompareTo(Vector3.Distance(Flat(b.transform.position), near)));
            for (int i = 0; i < Mathf.Min(3, oaks.Count); i++)
            {
                var oak = oaks[i];
                int variant = int.Parse(oak.GetComponent<MeshFilter>().sharedMesh.name.Substring(4));
                Undo.RecordObject(oak, "Foliage prototype");
                oak.sharedMaterials = new[] { oak.sharedMaterials[0] };
                foreach (var child in new[] { "LeafCards", "LeafLoose" })
                {
                    var previous = oak.transform.Find(child);
                    if (previous != null) Object.DestroyImmediate(previous.gameObject);
                }
                var crown = SaveMesh(FusionCrown(i, variant, out Mesh looseMesh));
                var loose = SaveMesh(looseMesh);
                Part(oak.transform, "LeafCards", crown, oakMat, true);
                Part(oak.transform, "LeafLoose", loose, oakLooseMat, true);
                EditorUtility.SetDirty(oak);
                log += $"Roble fusion {i} en {oak.transform.position} ({crown.vertexCount / 4} tarjetas + {loose.vertexCount / 4} sueltas)\n";
            }
            return log + BushesAndFlowers(map.transform, mats);
        }

        /// <summary>
        /// Arbustos de muestra, grupos de arbustos, manchones de flores y cabezas de flor de sprite en los GrassChunks, bajo
        /// Map/FoliagePrototype (lo rehace entero: idempotente). Lo llama el Build (<see cref="MapFoliage"/>) después de armar el
        /// terreno, el pasto y todo lo que tiene colisión (los arbustos esquivan lo que tiene colisionador). Determinista: semillas fijas.
        /// </summary>
        public static string BushesAndFlowers(Transform map, FoliageMaterials mats)
        {
            var old = map.Find(PrototypeName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(PrototypeName);
            root.transform.SetParent(map, false);
            Physics.SyncTransforms();
            var near = PrototypeNear;
            var flowerMat = mats.Flower;
            var bushMat = mats.Bush;
            var bushLeafMat = mats.BushLeaf;
            var bushLooseMat = mats.BushLoose;
            string log = "";
            var terrain = map.Find("Terrain")?.GetComponent<MeshCollider>();
            if (terrain == null) return "Falta Map/Terrain con MeshCollider: sin arbustos ni flores";

            // Arbustos alrededor de los robles de prueba, sobre pasto. La mitad con flores (un grupo de color cada uno).
            var bushRoot = new GameObject("Bushes").transform;
            bushRoot.SetParent(root.transform, false);
            var rng = new System.Random(21);
            int bushes = 0;
            var templates = new List<GameObject>();
            var templateRadius = new List<float>();
            int[][] groups = { null, WhiteFlowers, null, PinkRedFlowers, null, BlueFlowers, null, WhiteFlowers };
            for (int tries = 0; tries < 200 && bushes < groups.Length; tries++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, d = Mathf.Lerp(4f, 11f, (float)rng.NextDouble());
                float x = near.x + Mathf.Cos(a) * d, z = near.z + Mathf.Sin(a) * d;
                if (!MapDetails.GrassAllowed(x, z) || !Ground(terrain, x, z, out Vector3 ground)) continue;
                float radius = Mathf.Lerp(0.6f, 1.05f, (float)rng.NextDouble());
                templates.Add(Bush(bushRoot, ground, radius, 0.72f, bushes, groups[bushes], bushMat, bushLeafMat, bushLooseMat, flowerMat));
                templateRadius.Add(radius);
                bushes++;
            }
            log += $"Arbustos: {bushes}\n";
            log += BushGroups(root.transform, terrain, near, templates, templateRadius, groups);

            // Manchones de flores por el mapa, cada uno de un solo grupo de color, sobre pasto y lejos de caminos.
            var heads = new List<Vector3>();
            var cellsPerHead = new List<int[]>();
            int patches = 0;
            var meadowRng = new System.Random(5);
            int[][] colorGroups = { WhiteFlowers, PinkRedFlowers, BlueFlowers };
            for (int tries = 0; tries < 4000 && patches < 70; tries++)
            {
                float x = ((float)meadowRng.NextDouble() * 2f - 1f) * ValleyShape.PlayableRadius;
                float z = ((float)meadowRng.NextDouble() * 2f - 1f) * ValleyShape.PlayableRadius;
                if (Mathf.PerlinNoise(x * 0.04f + 11f, z * 0.04f - 4f) < 0.45f || !MapDetails.GrassAllowed(x, z)) continue;
                // El grupo de color depende de la zona (manchones vecinos parecidos), con algo de mezcla.
                float zone = Mathf.PerlinNoise(x * 0.02f + 40f, z * 0.02f + 7f);
                int[] group = colorGroups[Mathf.Clamp((int)(zone * 3.2f + ((float)meadowRng.NextDouble() - 0.5f) * 0.6f), 0, 2)];
                int count = meadowRng.Next(10, 28);
                float spread = Mathf.Lerp(1.2f, 2.8f, (float)meadowRng.NextDouble());
                int placed = 0;
                for (int k = 0; k < count * 3 && placed < count; k++)
                {
                    float px = x + ((float)meadowRng.NextDouble() * 2f - 1f) * spread, pz = z + ((float)meadowRng.NextDouble() * 2f - 1f) * spread;
                    if (!MapDetails.GrassAllowed(px, pz) || !Ground(terrain, px, pz, out Vector3 g)) continue;
                    heads.Add(g + Vector3.up * Mathf.Lerp(0.08f, 0.2f, (float)meadowRng.NextDouble()));
                    cellsPerHead.Add(group);
                    placed++;
                }
                if (placed > 0) patches++;
            }
            // Una malla por grupo de color (asi cada grupo usa solo sus celdas).
            var flowerRoot = new GameObject("Flowers").transform;
            flowerRoot.SetParent(root.transform, false);
            for (int gi = 0; gi < colorGroups.Length; gi++)
            {
                var groupHeads = new List<Vector3>();
                for (int h = 0; h < heads.Count; h++) if (cellsPerHead[h] == colorGroups[gi]) groupHeads.Add(heads[h]);
                if (groupHeads.Count == 0) continue;
                var mesh = SaveMesh(FoliageCards.BuildFlowerPatch(groupHeads, 11 + gi, $"FlowerField_{gi}", cells: colorGroups[gi]));
                var go = new GameObject($"Flowers_{gi}");
                go.transform.SetParent(flowerRoot, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var fr = go.AddComponent<MeshRenderer>();
                fr.sharedMaterial = flowerMat;
                fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            log += $"Flores: {heads.Count} en {patches} manchones\n";
            log += GrassChunkFlowers(map, flowerMat);
            return log;
        }

        /// <summary>
        /// Las flores 3D de los GrassChunks (MapDetails.Flower) se quedan con el tallo y cambian la cabeza por un sprite del
        /// atlas de flores, del grupo de color de la flor original (margarita = blancas, amapola = rosas/rojas, campanilla =
        /// azules). Idempotente: un chunk ya convertido usa la malla *_NoHeads y se saltea.
        /// </summary>
        private static string GrassChunkFlowers(Transform map, Material flowerMat)
        {
            int chunks = 0, total = 0;
            foreach (var filter in map.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.name.StartsWith("GrassChunk") || filter.sharedMesh == null || filter.sharedMesh.name.EndsWith("_NoHeads")) continue;
                var source = filter.sharedMesh;
                var heads = GrassFlowerHeads.Split(source.vertices, source.colors, source.triangles, out int[] kept);
                if (heads.Count == 0) continue;
                var stems = Object.Instantiate(source);
                stems.name = $"{source.name}_{chunks}_NoHeads";
                stems.SetTriangles(kept, 0);
                stems.RecalculateBounds();
                Undo.RecordObject(filter, "Foliage prototype");
                filter.sharedMesh = SaveMesh(stems);

                var points = new List<Vector3>(heads.Count);
                var groups = new List<int[]>(heads.Count);
                foreach (var h in heads)
                {
                    points.Add(h.Position + Vector3.up * 0.01f);
                    groups.Add(h.Kind == GrassFlowerHeads.Daisy ? WhiteFlowers : h.Kind == GrassFlowerHeads.Poppy ? PinkRedFlowers : BlueFlowers);
                }
                var old = filter.transform.Find("FlowerHeads");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                Part(filter.transform, "FlowerHeads", SaveMesh(FoliageCards.BuildFlowerPatch(points, 30 + chunks, $"GrassFlowerHeads_{chunks}",
                    minSize: 0.2f, maxSize: 0.26f, maxTiltDegrees: 15f, groups: groups)), flowerMat, false);
                EditorUtility.SetDirty(filter);
                chunks++;
                total += heads.Count;
            }
            return $"GrassChunks: {total} cabezas de flor 3D cambiadas por sprites en {chunks} chunks";
        }

        /// <summary>Racimos de la copa fusion: nucleo denso del roble de siempre + racimos de paraguas pegados por los costados.</summary>
        public static Vector4[] FusionBlobs(int oakIndex, int variant, out int coreCount, int seedOffset = 0)
        {
            var core = CoverBranchTips(TreeBuilder.OakCrown(variant), variant);
            coreCount = core.Length;
            float coreY = 0f;
            foreach (var c in core) coreY += c.y;
            coreY /= core.Length;
            // Racimos de afuera (sin el de arriba al centro de ScatterCrown: ese lugar es del nucleo), con mas peso arriba.
            // Oak 1 (indice 0) crece para arriba; Oak 2 (indice 1) ancho de paraguas; Oak 3 (indice 2) es el 2 apenas movido.
            Vector4[] scattered = oakIndex == 0
                ? FoliageCards.ScatterCrown(200 + variant, 9, 2.3f, 2.6f, coreY + 0.9f, 0.85f)
                : FoliageCards.ScatterCrown(200 + 17 + variant + seedOffset * 31, 10, 3.4f, 1.7f, coreY + 0.25f, 0.85f);
            var outer = new Vector4[scattered.Length - 1];
            System.Array.Copy(scattered, 1, outer, 0, outer.Length);
            if (oakIndex == 2)
            {
                var rng = new System.Random(77 + variant);
                for (int i = 0; i < outer.Length; i++)
                    outer[i] += new Vector4(((float)rng.NextDouble() - 0.5f) * 0.4f, ((float)rng.NextDouble() - 0.5f) * 0.3f, ((float)rng.NextDouble() - 0.5f) * 0.4f, 0f);
            }
            return FoliageCards.ConnectCrown(core, outer, 0.85f);
        }

        /// <summary>
        /// Agrega un racimo sobre cada punta de rama que no quede dentro de un racimo del nucleo: sin hojas donde termina la
        /// rama, el arbol parece roto.
        /// </summary>
        public static Vector4[] CoverBranchTips(Vector4[] core, int variant)
        {
            var result = new List<Vector4>(core);
            foreach (var tip in TreeBuilder.OakBranchTips(variant))
            {
                bool covered = false;
                foreach (var c in core) covered |= Vector3.Distance(tip, c) < c.w * 0.8f;
                if (!covered) result.Add(new Vector4(tip.x, tip.y + 0.35f, tip.z, 0.95f));
            }
            return result.ToArray();
        }

        /// <summary>
        /// Copa fusion: el nucleo compacto de la primera prueba en el centro (concentrado sobre el tronco) y racimos medianos
        /// separados por los costados, cada uno tocando al nucleo o a otro racimo unido (nada flota). Devuelve la malla de
        /// tarjetas y, aparte, la de hojas sueltas que cosen los racimos.
        /// </summary>
        public static Mesh FusionCrown(int oakIndex, int variant, out Mesh loose, int seedOffset = 0, string tag = null)
        {
            var blobs = FusionBlobs(oakIndex, variant, out int coreCount, seedOffset);
            tag = tag ?? $"F{oakIndex}";
            if (!FoliageCards.IsConnected(blobs)) Debug.LogWarning($"Copa fusion {oakIndex}: hay racimos sin unir");
            var core = new Vector4[coreCount];
            var outer = new Vector4[blobs.Length - coreCount];
            System.Array.Copy(blobs, core, coreCount);
            System.Array.Copy(blobs, coreCount, outer, 0, outer.Length);
            var coreMesh = FoliageCards.BuildCrown(core, 100 + variant + (oakIndex == 2 ? 50 : 0) + seedOffset * 13, "core", FoliageCards.CrownShape.Default);
            var outerShape = new FoliageCards.CrownShape { CardsPerBlob = 6, CardScale = 1.55f, Shell = 0.65f, Squash = 0.75f };
            var outerMesh = FoliageCards.BuildCrown(outer, 300 + oakIndex + seedOffset * 7, "outer", outerShape);
            var crown = new Mesh { name = $"OakCards_{tag}" };
            crown.CombineMeshes(new[]
            {
                new CombineInstance { mesh = coreMesh, transform = Matrix4x4.identity },
                new CombineInstance { mesh = outerMesh, transform = Matrix4x4.identity },
            }, true, false);
            Object.DestroyImmediate(coreMesh);
            Object.DestroyImmediate(outerMesh);
            loose = FoliageCards.BuildLooseCards(blobs, coreCount, 900 + oakIndex + seedOffset * 7, $"OakLoose_{tag}", oakIndex == 0 ? 4 : 5, 1.3f);
            return crown;
        }

        /// <summary>
        /// Grupos de 3 a 6 arbustos repartidos por el pasto del mapa. Reusan los 8 arbustos de prueba (mismas mallas, otro
        /// giro y tamaño); en cada grupo las flores son de un solo color (o no hay flores).
        /// </summary>
        private static string BushGroups(Transform root, MeshCollider terrain, Vector3 avoid, List<GameObject> templates,
            List<float> radius, int[][] flowerGroups)
        {
            if (templates.Count == 0) return "Grupos de arbustos: sin plantillas\n";
            var groupRoot = new GameObject("BushGroups").transform;
            groupRoot.SetParent(root, false);
            var trunks = new List<Vector3>();
            var trees = GameObject.Find("Map/Trees");
            if (trees != null) foreach (Transform t in trees.transform) trunks.Add(Flat(t.position));
            int[][] colors = { null, WhiteFlowers, PinkRedFlowers, BlueFlowers };
            // Cada intento saca su centro (2 numeros siempre) de la secuencia comun y el contenido del grupo de una propia
            // (GroupRng): si cambia un pie de arbusto (mascara, pasto, un poste nuevo), los demas grupos no se corren.
            // Antes todo salia de una sola secuencia y un cambio en el grupo 5 movio los grupos 8 a 13 (mapa de ad2acd32).
            var rng = new System.Random(33);
            var centers = new List<Vector3>();
            int placed = 0;
            for (int tries = 0; tries < 4000 && centers.Count < 14; tries++)
            {
                var c = new Vector3(((float)rng.NextDouble() * 2f - 1f) * (ValleyShape.PlayableRadius - 8f), 0f,
                    ((float)rng.NextDouble() * 2f - 1f) * (ValleyShape.PlayableRadius - 8f));
                if (Vector3.Distance(c, Flat(avoid)) < 14f || !MapDetails.GrassAllowed(c.x, c.z) || !Ground(terrain, c.x, c.z, out _)) continue;
                bool far = true;
                foreach (var o in centers) far &= Vector3.Distance(o, c) > 16f;
                if (!far) continue;
                var g = GroupRng(tries);
                // Plantillas permitidas: sin flores o con flores del color del grupo.
                int[] color = colors[g.Next(colors.Length)];
                var allowed = new List<int>();
                for (int k = 0; k < templates.Count; k++) if (flowerGroups[k] == null || flowerGroups[k] == color) allowed.Add(k);
                var group = new GameObject($"BushGroup_{centers.Count}").transform;
                group.SetParent(groupRoot, false);
                var spots = new List<Vector4>(); // xyz pie, w radio
                int want = g.Next(3, 7);
                for (int k = 0; k < want * 8 && spots.Count < want; k++)
                {
                    // Cada pie con sus 5 numeros fijos: un pie descartado no corre a los siguientes del grupo.
                    float x = c.x + ((float)g.NextDouble() * 2f - 1f) * 2.4f, z = c.z + ((float)g.NextDouble() * 2f - 1f) * 2.4f;
                    int kind = allowed[g.Next(allowed.Count)];
                    float scale = Mathf.Lerp(0.8f, 1.2f, (float)g.NextDouble());
                    float yaw = (float)g.NextDouble() * 360f;
                    if (!MapDetails.GrassAllowed(x, z) || !Ground(terrain, x, z, out Vector3 ground)) continue;
                    float r = radius[kind] * scale;
                    bool free = true;
                    foreach (var t in trunks) free &= Vector3.Distance(t, Flat(ground)) > r + 0.4f;
                    foreach (var s in spots) free &= Vector3.Distance(Flat(s), Flat(ground)) > (s.w + r) * 0.8f;
                    if (!free || Crowded(terrain, ground, r + 1.2f)) continue;
                    var bush = Object.Instantiate(templates[kind], group);
                    bush.name = $"Bush_{kind}";
                    bush.transform.SetPositionAndRotation(ground, Quaternion.Euler(0f, yaw, 0f));
                    bush.transform.localScale = Vector3.one * scale;
                    spots.Add(new Vector4(ground.x, ground.y, ground.z, r));
                }
                if (spots.Count == 0) { Object.DestroyImmediate(group.gameObject); continue; }
                centers.Add(c);
                placed += spots.Count;
            }
            return $"Grupos de arbustos: {centers.Count} con {placed} arbustos\n";
        }

        /// <summary>Secuencia propia del intento <paramref name="attempt"/> de BushGroups (siempre la misma para el mismo intento).</summary>
        public static System.Random GroupRng(int attempt) => new System.Random(unchecked(33 * 1000003 + attempt * 7919));

        /// <summary>True si hay algo con colisionador (carteles, postes, rocas, estaciones) cerca del pie: ahi no va un arbusto.</summary>
        private static bool Crowded(MeshCollider terrain, Vector3 ground, float radius)
        {
            foreach (var c in Physics.OverlapSphere(ground + Vector3.up * radius, radius, ~0, QueryTriggerInteraction.Collide))
                if (c != terrain) return true;
            return false;
        }

        private static GameObject Bush(Transform parent, Vector3 ground, float radius, float squash, int index, int[] flowerCells,
            Material bodyMat, Material leafMat, Material looseMat, Material flowerMat)
        {
            var bush = new GameObject($"Bush_{index}");
            bush.transform.SetParent(parent, false);
            bush.transform.position = ground;
            bush.transform.rotation = Quaternion.Euler(0f, index * 47f, 0f);
            // Las mallas se comparten por tamaño redondeado: con pocos tamaños alcanza.
            Part(bush.transform, "Body", SaveMesh(FoliageCards.BuildBushBody(radius, squash, 2f, $"BushBody_{index}")), bodyMat, true);
            Part(bush.transform, "Cards", SaveMesh(FoliageCards.BuildBushCards(radius, squash, 18, 600 + index, $"BushCards_{index}")), leafMat, true);
            // Hojas sueltas claras alrededor (mismo centro que el cuerpo).
            float center = radius * squash * 0.75f;
            Part(bush.transform, "Loose", SaveMesh(FoliageCards.BuildLooseCards(new[] { new Vector4(0f, center, 0f, radius * 1.02f) }, 1,
                650 + index, $"BushLoose_{index}", Mathf.RoundToInt(7 * radius), 0.7f, 2, squash)), looseMat, false);
            if (flowerCells != null)
            {
                var heads = FoliageCards.BushFlowerHeads(radius, squash, Mathf.RoundToInt(18 * radius), 700 + index);
                Part(bush.transform, "Flowers", SaveMesh(FoliageCards.BuildFlowerPatch(heads, 800 + index, $"BushFlowers_{index}",
                    minSize: 0.18f, maxSize: 0.28f, maxTiltDegrees: 35f, cells: flowerCells)), flowerMat, false);
            }
            return bush;
        }

        internal static void Part(Transform parent, string name, Mesh mesh, Material mat, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static bool Ground(MeshCollider terrain, float x, float z, out Vector3 point)
        {
            point = default;
            if (terrain == null || !terrain.Raycast(new Ray(new Vector3(x, 80f, z), Vector3.down), out RaycastHit hit, 200f)) return false;
            point = hit.point;
            // Lo primero que se toca desde arriba tiene que ser el terreno: nada de flores bajo plataformas, rocas o casas.
            if (Physics.Raycast(new Vector3(x, 80f, z), Vector3.down, out RaycastHit top, 200f, ~0, QueryTriggerInteraction.Ignore)
                && top.collider != terrain && top.point.y > point.y + 0.05f) return false;
            return true;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        internal static Mesh SaveMesh(Mesh mesh)
        {
            string path = MapBuilder.GeneratedFolder + "/Foliage/" + mesh.name + ".asset";
            Directory.CreateDirectory(MapBuilder.GeneratedFolder + "/Foliage");
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            // CopySerialized no refresca la malla que ya esta en GPU: se reescriben los canales.
            existing.Clear();
            existing.SetVertices(mesh.vertices);
            existing.SetNormals(mesh.normals);
            var uvs = new List<Vector2>();
            mesh.GetUVs(0, uvs);
            existing.SetUVs(0, uvs);
            existing.SetColors(mesh.colors);
            existing.SetTriangles(mesh.triangles, 0);
            existing.RecalculateBounds();
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            AssetDatabase.SaveAssetIfDirty(existing);
            return existing;
        }

        internal static Material Material(string path, string texture, float windSway, float windHeight, float flutter, Texture2D erode, float erodeAmount)
        {
            var shader = Shader.Find("SpellSimulator/StylizedFoliage");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
            mat.SetFloat("_WindSway", windSway);
            mat.SetFloat("_WindHeight", windHeight);
            mat.SetFloat("_Flutter", flutter);
            mat.SetTexture("_ErodeTex", erode);
            mat.SetFloat("_Erode", erodeAmount);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        /// <summary>
        /// Copia el PNG del artista al proyecto. Con <paramref name="clean"/>: borra las motitas opacas sueltas (islas chicas
        /// que no son parte de un racimo/flor) y rellena el color de lo transparente con el de los bordes (sin halos en los mipmaps).
        /// </summary>
        public static string ImportAtlas(string source, string destination, int columns, bool clean, TextureWrapMode wrap)
        {
            if (!File.Exists(source)) return "No existe " + source;
            int removed = 0;
            if (clean)
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.LoadImage(File.ReadAllBytes(source));
                var px = tex.GetPixels32();
                removed = CleanAtlas(px, tex.width, tex.height, columns);
                tex.SetPixels32(px);
                File.WriteAllBytes(destination, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            else File.Copy(source, destination, true);
            AssetDatabase.ImportAsset(destination);

            var importer = (TextureImporter)AssetImporter.GetAtPath(destination);
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = false; // como el resto del arte del equipo (valores crudos, igual que el color de vertice)
            importer.alphaSource = clean ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = clean;
            importer.mipmapEnabled = true;
            importer.mipMapsPreserveCoverage = clean;
            importer.alphaTestReferenceValue = 0.5f;
            importer.wrapMode = wrap;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
            return clean ? $"{Path.GetFileName(destination)}: {removed} pixeles de motitas borrados" : $"{Path.GetFileName(destination)}: copiada";
        }

        /// <summary>Limpieza del atlas (ver ImportAtlas). Devuelve cuantos pixeles se borraron.</summary>
        public static int CleanAtlas(Color32[] px, int width, int height, int columns)
        {
            int n = width * height;
            var label = new int[n];
            var sizes = new List<int> { 0 };
            var stack = new Stack<int>();
            for (int i = 0; i < n; i++)
            {
                if (label[i] != 0 || px[i].a < 128) continue;
                int id = sizes.Count, size = 0;
                label[i] = id;
                stack.Push(i);
                while (stack.Count > 0)
                {
                    int p = stack.Pop();
                    size++;
                    int x = p % width, y = p / width;
                    if (x > 0) Visit(p - 1);
                    if (x < width - 1) Visit(p + 1);
                    if (y > 0) Visit(p - width);
                    if (y < height - 1) Visit(p + width);
                }
                sizes.Add(size);

                void Visit(int q)
                {
                    if (label[q] == 0 && px[q].a >= 128) { label[q] = id; stack.Push(q); }
                }
            }

            int cellArea = (width / columns) * (height / columns);
            int minIsland = Mathf.Max(16, Mathf.RoundToInt(cellArea * MinIslandFraction));
            var keep = new bool[n];
            for (int i = 0; i < n; i++) keep[i] = label[i] != 0 && sizes[label[i]] >= minIsland;

            // Lo semitransparente queda solo pegado a algo que se conserva (borde suavizado de un racimo, no de una motita).
            var near = (bool[])keep.Clone();
            for (int it = 0; it < 2; it++) near = Grow(near, width, height);
            int removed = 0;
            for (int i = 0; i < n; i++)
            {
                if (px[i].a == 0 || near[i]) continue;
                px[i].a = 0;
                removed++;
            }

            // Relleno de color hacia afuera (alfa 0 intacto) para que el filtrado no traiga negro/blanco del fondo.
            var filled = new bool[n];
            for (int i = 0; i < n; i++) filled[i] = px[i].a > 0;
            for (int it = 0; it < Dilation; it++)
            {
                var next = (bool[])filled.Clone();
                for (int i = 0; i < n; i++)
                {
                    if (filled[i]) continue;
                    int x = i % width, y = i / width;
                    int src = x > 0 && filled[i - 1] ? i - 1 : x < width - 1 && filled[i + 1] ? i + 1
                        : y > 0 && filled[i - width] ? i - width : y < height - 1 && filled[i + width] ? i + width : -1;
                    if (src < 0) continue;
                    px[i] = new Color32(px[src].r, px[src].g, px[src].b, 0);
                    next[i] = true;
                }
                filled = next;
            }
            return removed;
        }

        private static bool[] Grow(bool[] mask, int width, int height)
        {
            var result = (bool[])mask.Clone();
            for (int i = 0; i < mask.Length; i++)
            {
                if (!mask[i]) continue;
                int x = i % width, y = i / width;
                if (x > 0) result[i - 1] = true;
                if (x < width - 1) result[i + 1] = true;
                if (y > 0) result[i - width] = true;
                if (y < height - 1) result[i + width] = true;
            }
            return result;
        }
    }
}

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Pasa los robles low-poly del mapa a copa de hojas usando los robles modelo que ajusto el artista a mano en Pradera
    /// («Oak 1» copa alta, «Oak 2» favorito, «Oak 3» variante del 2): tronco tipo 1 copia el 2 o el 3; tronco tipo 0 copia el 1
    /// o lleva la receta del 2 hecha para su tronco; tronco tipo 2 lleva la receta del 2. Varia el verde: algunos con las
    /// hojas claras de arbusto y cada uno con un tinte leve. Tambien arma un abedul de prueba. Idempotente (rehace lo que no
    /// es modelo). Al final los modelos vuelven a llamarse «Oak».
    /// <para>follaje-lucio (2026-12-08): los robles modelo quedaron como DATOS (<see cref="ModelOaks"/>, sacados de la escena de
    /// Lucio, commit bdf1c3c7): la copa es la receta (<see cref="FoliagePrototype.FusionCrown"/>) y lo que el artista ajusto a mano
    /// es la bajada y la escala de cada parte. <see cref="BuildFromData"/> lo corre el Build (<see cref="MapFoliage"/>) sin depender de
    /// objetos puestos a mano; con la misma semilla por posicion que el menu, asi que da el mismo resultado.</para>
    /// </summary>
    public static class FoliageRollout
    {
        private const string MaterialFolder = "Assets/_Project/Materials/Foliage";
        private static readonly string[] TemplateNames = { "Oak 1", "Oak 2", "Oak 3", "Oak 2 (1)" };
        /// <summary>Tintes leves por arbol (multiplican la textura): neutro, calido, frio, oscuro.</summary>
        private static readonly Color[] Tints =
        {
            Color.white, new Color(1.06f, 1.03f, 0.88f), new Color(0.9f, 1f, 0.97f), new Color(0.86f, 0.9f, 0.86f),
        };
        /// <summary>Bajada de las copas generadas (la que le dio el artista al Oak 2).</summary>
        private const float CrownDrop = -0.34f;
        private const float BushLeafChance = 0.3f;
        private const float Oak1Chance = 0.4f;

        /// <summary>Un roble modelo: copa de la receta (indice de forma y variante de tronco) y como la dejo el artista.</summary>
        public readonly struct ModelOak
        {
            public readonly string Name;
            public readonly int Shape, Variant;
            public readonly Vector3 CardsOffset, LooseOffset;
            public readonly float CardsScale, LooseScale;

            public ModelOak(string name, int shape, int variant, Vector3 cardsOffset, float cardsScale, Vector3 looseOffset, float looseScale)
            {
                Name = name; Shape = shape; Variant = variant;
                CardsOffset = cardsOffset; CardsScale = cardsScale; LooseOffset = looseOffset; LooseScale = looseScale;
            }
        }

        /// <summary>
        /// Los robles modelo de la escena de Lucio (bdf1c3c7, Map/Trees): Oak 1 = forma 0 sobre el tronco 0, hojas sueltas
        /// bajadas 0,71 m; Oak 2 = forma 1 sobre el tronco 1, todo bajado 0,34 m; Oak 3 = forma 2 sobre el tronco 1, la copa
        /// subida y achicada (×0,764) y las hojas sueltas corridas y achicadas (×0,751).
        /// </summary>
        public static readonly ModelOak[] ModelOaks =
        {
            new ModelOak("Oak 1", 0, 0, Vector3.zero, 1f, new Vector3(0f, -0.71f, 0f), 1f),
            new ModelOak("Oak 2", 1, 1, new Vector3(0f, -0.34f, 0f), 1f, new Vector3(0f, -0.34f, 0f), 1f),
            new ModelOak("Oak 3", 2, 1, new Vector3(-0.063609f, 0.39326f, 0.032019f), 0.7640037f, new Vector3(-0.15348f, 0.13734f, -0.0044666f), 0.7511588f),
        };

        /// <summary>
        /// El roble que Lucio agrego a mano (duplicado del Oak 2, «Oak 2 (1)»): sobre el tronco 1, mas alto que ancho. Se planta en el
        /// Build si ahi no hay otro arbol ni nada con colision.
        /// </summary>
        public static readonly Vector3 ExtraOakSpot = new Vector3(-11.49f, 0f, -18.69f);
        public static readonly Vector3 ExtraOakScale = new Vector3(1.199297f, 1.4423945f, 1.199297f);
        public const float ExtraOakYaw = 180.811f;

        /// <summary>Variante de tronco de un roble low-poly («Oak_N»); false para el resto (CC0 «Cc0Tree_N», pinos, abedules).</summary>
        public static bool TryVariant(string meshName, string prefix, out int variant)
        {
            variant = -1;
            if (meshName == null || !meshName.StartsWith(prefix, System.StringComparison.Ordinal)) return false;
            return int.TryParse(meshName.Substring(prefix.Length), System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out variant);
        }

        /// <summary>Copa y hojas sueltas de un roble modelo, ya ubicadas (la malla de la receta, guardada como asset).</summary>
        private struct Template
        {
            public Mesh Cards, Loose;
            public Vector3 CardsOffset, LooseOffset, CardsScale, LooseScale;
        }

        [MenuItem("SpellSimulator/Map/Foliage Rollout (robles con copa de hojas)")]
        public static void BuildFromMenu() => Debug.Log(Build());

        /// <summary>Rehace solo el abedul de prueba (los robles ya convertidos no se tocan).</summary>
        [MenuItem("SpellSimulator/Map/Foliage Rollout: solo abedul de prueba")]
        public static void BirchFromMenu() => Debug.Log(RebuildBirch());

        public static string RebuildBirch()
        {
            var trees = GameObject.Find("Map/Trees");
            if (trees == null) return "Falta Map/Trees";
            var cards = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/StylizedFoliage_TreeBush_1.mat");
            var loose = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/StylizedFoliage_TreeLooseBush_1.mat");
            if (cards == null || loose == null) return "Faltan los materiales de Foliage Rollout";
            return BirchTest(trees.transform, cards, loose) + " " + FlammableSetup.SetupFoliage(null);
        }

        /// <summary>Menu: con los robles modelo de la escena (si el artista vuelve a ajustar alguno a mano).</summary>
        public static string Build()
        {
            var trees = GameObject.Find("Map/Trees");
            if (trees == null) return "Falta Map/Trees";
            var models = new Dictionary<string, Transform>();
            foreach (Transform t in trees.transform)
                if (System.Array.IndexOf(TemplateNames, t.name) >= 0) models[t.name] = t;
            if (!models.ContainsKey("Oak 1") || !models.ContainsKey("Oak 2") || !models.ContainsKey("Oak 3"))
                return "Faltan los robles modelo (Oak 1, Oak 2, Oak 3) en Map/Trees: ya se corrio y se renombraron? (el Build usa los datos: BuildFromData)";
            var templates = new Dictionary<string, Template>();
            foreach (var kv in models)
            {
                Transform c = kv.Value.Find("LeafCards"), l = kv.Value.Find("LeafLoose");
                if (c == null || l == null) continue;
                templates[kv.Key] = new Template
                {
                    Cards = c.GetComponent<MeshFilter>().sharedMesh, Loose = l.GetComponent<MeshFilter>().sharedMesh,
                    CardsOffset = c.localPosition, CardsScale = c.localScale, LooseOffset = l.localPosition, LooseScale = l.localScale,
                };
            }
            string result = Convert(trees.transform, templates, new HashSet<Transform>(models.Values), out Material[,] cards, out Material[,] loose);
            string birch = BirchTest(trees.transform, cards[1, 1], loose[1, 1]);
            // Los modelos vuelven a llamarse como el resto (el artista los nombro para la prueba).
            foreach (var t in models.Values) { Undo.RecordObject(t.gameObject, "Foliage rollout"); t.name = "Oak"; }
            string fire = FlammableSetup.SetupFoliage(null);
            return $"{result} {birch} Modelos renombrados a Oak: {models.Count}. {fire}";
        }

        /// <summary>
        /// Build (follaje-lucio): robles con copa de hojas desde <see cref="ModelOaks"/>, el roble extra de Lucio, el abedul de prueba
        /// y los demas abedules. Idempotente. Lo inflamable lo pone despues <c>FlammableSetup.Apply</c> (ya llama a SetupFoliage).
        /// </summary>
        public static string BuildFromData(Transform trees)
        {
            if (trees == null) return "Falta Map/Trees";
            var templates = new Dictionary<string, Template>();
            foreach (var m in ModelOaks)
            {
                string tag = $"F{m.Shape}";
                Mesh cardsMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{MapBuilder.GeneratedFolder}/Foliage/OakCards_{tag}.asset");
                Mesh looseMesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{MapBuilder.GeneratedFolder}/Foliage/OakLoose_{tag}.asset");
                if (cardsMesh == null || looseMesh == null)
                {
                    cardsMesh = FoliagePrototype.SaveMesh(FoliagePrototype.FusionCrown(m.Shape, m.Variant, out Mesh generatedLoose));
                    looseMesh = FoliagePrototype.SaveMesh(generatedLoose);
                }
                templates[m.Name] = new Template
                {
                    Cards = cardsMesh, Loose = looseMesh, CardsOffset = m.CardsOffset, CardsScale = Vector3.one * m.CardsScale,
                    LooseOffset = m.LooseOffset, LooseScale = Vector3.one * m.LooseScale,
                };
            }
            string extra = ExtraOak(trees);
            var skip = new HashSet<Transform>();
            Transform extraTree = trees.Find(ExtraOakName);
            if (extraTree != null) skip.Add(extraTree);
            string result = Convert(trees, templates, skip, out Material[,] cards, out Material[,] loose);
            if (extraTree != null)
            {
                // Como lo dejo Lucio: copia exacta del Oak 2, con las hojas de roble sin tinte.
                Clear(extraTree);
                var r = extraTree.GetComponent<MeshRenderer>();
                r.sharedMaterials = new[] { r.sharedMaterials[0] };
                var t = templates["Oak 2"];
                Part(extraTree, "LeafCards", t.Cards, cards[0, 0], t.CardsOffset, t.CardsScale);
                Part(extraTree, "LeafLoose", t.Loose, loose[0, 0], t.LooseOffset, t.LooseScale);
            }
            string birch = BirchTest(trees, cards[1, 1], loose[1, 1]);
            string others = FoliageAllTrees.Trees(trees, cards, loose);   // follaje-todos: CC0 Lite y pinos
            return $"{result} {extra} {birch} {AllBirches(trees)} {others}";
        }

        private const string ExtraOakName = "Oak_Lucio";

        /// <summary>Planta el roble extra de Lucio (copia de un roble del tronco 1 del Build: misma malla, materiales y colision).</summary>
        private static string ExtraOak(Transform trees)
        {
            var existing = trees.Find(ExtraOakName);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            Transform source = null;
            foreach (Transform t in trees)
            {
                var f = t.GetComponent<MeshFilter>();
                if (f != null && TryVariant(f.sharedMesh != null ? f.sharedMesh.name : null, "Oak_", out int v) && v == 1) { source = t; break; }
            }
            if (source == null) return "Roble extra: no hay roble del tronco 1 para copiar.";
            Physics.SyncTransforms();
            var terrain = trees.parent != null ? trees.parent.Find("Terrain")?.GetComponent<MeshCollider>() : null;
            var top = new Vector3(ExtraOakSpot.x, 80f, ExtraOakSpot.z);
            if (terrain == null || !terrain.Raycast(new Ray(top, Vector3.down), out RaycastHit ground, 200f)) return "Roble extra: sin terreno.";
            foreach (var c in Physics.OverlapSphere(ground.point + Vector3.up * 1.5f, 1.4f, ~0, QueryTriggerInteraction.Ignore))
                if (c != terrain) return $"Roble extra: el lugar {ExtraOakSpot} esta ocupado por {c.name}, no se planta.";
            foreach (Transform t in trees)
                if (Vector2.Distance(new Vector2(t.position.x, t.position.z), new Vector2(ExtraOakSpot.x, ExtraOakSpot.z)) < 3f)
                    return $"Roble extra: hay otro arbol a menos de 3 m ({t.position}), no se planta.";
            var go = Object.Instantiate(source.gameObject, trees);
            go.name = ExtraOakName;
            go.transform.SetPositionAndRotation(ground.point + Vector3.down * 0.1f, Quaternion.Euler(0f, ExtraOakYaw, 0f));
            go.transform.localScale = ExtraOakScale;
            Clear(go.transform);
            return $"Roble extra de Lucio en {go.transform.position}.";
        }

        /// <summary>
        /// Pasa a copa de hojas los robles low-poly que no estan en <paramref name="skip"/>, con la misma semilla por posicion de
        /// siempre (mismo arbol, mismo resultado). Devuelve tambien los materiales con tinte (hojas de roble/arbusto × tinte).
        /// </summary>
        private static string Convert(Transform trees, Dictionary<string, Template> templates, HashSet<Transform> skip,
            out Material[,] cards, out Material[,] loose)
        {
            cards = new Material[2, Tints.Length];
            loose = new Material[2, Tints.Length];
            for (int a = 0; a < 2; a++)
            for (int t = 0; t < Tints.Length; t++)
            {
                cards[a, t] = TintedMaterial($"StylizedFoliage_Tree{(a == 0 ? "Oak" : "Bush")}_{t}",
                    a == 0 ? FoliagePrototype.OakAtlasPath : FoliagePrototype.BushLeafAtlasPath, 0.12f, 0.03f, 0.6f, Tints[t]);
                loose[a, t] = TintedMaterial($"StylizedFoliage_TreeLoose{(a == 0 ? "Oak" : "Bush")}_{t}",
                    a == 0 ? FoliagePrototype.OakLooseAtlasPath : FoliagePrototype.BushLooseAtlasPath, 0.14f, 0.05f, 0.3f, Tints[t]);
            }

            // Copas generadas con la receta del Oak 2 para los troncos sin modelo propio (dos semillas por tronco).
            var generated = new Dictionary<int, (Mesh crown, Mesh loose)>();
            (Mesh, Mesh) Generated(int variant, int seed)
            {
                int key = variant * 10 + seed;
                if (!generated.TryGetValue(key, out var pair))
                {
                    var crown = FoliagePrototype.FusionCrown(1, variant, out Mesh looseMesh, seed, $"G{variant}_{seed}");
                    pair = (FoliagePrototype.SaveMesh(crown), FoliagePrototype.SaveMesh(looseMesh));
                    generated[key] = pair;
                }
                return pair;
            }

            int converted = 0, copies = 0, recipes = 0, bushLeaves = 0;
            foreach (Transform tree in trees)
            {
                if (skip.Contains(tree)) continue;
                var filter = tree.GetComponent<MeshFilter>();
                var renderer = tree.GetComponent<MeshRenderer>();
                if (filter == null || renderer == null || filter.sharedMesh == null || !TryVariant(filter.sharedMesh.name, "Oak_", out int variant)) continue;
                Vector3 p = tree.position;
                var rng = new System.Random(Mathf.RoundToInt(p.x * 73f) * 7919 + Mathf.RoundToInt(p.z * 131f));

                Undo.RegisterFullObjectHierarchyUndo(tree.gameObject, "Foliage rollout");
                Clear(tree);
                renderer.sharedMaterials = new[] { renderer.sharedMaterials[0] };

                int atlas = rng.NextDouble() < BushLeafChance ? 1 : 0;
                int tint = rng.Next(Tints.Length);
                string model = null;
                if (variant == 1) model = rng.NextDouble() < 0.5 ? "Oak 2" : "Oak 3";
                else if (variant == 0 && rng.NextDouble() < Oak1Chance) model = "Oak 1";

                if (model != null && templates.TryGetValue(model, out Template t))
                {
                    Part(tree, "LeafCards", t.Cards, cards[atlas, tint], t.CardsOffset, t.CardsScale);
                    Part(tree, "LeafLoose", t.Loose, loose[atlas, tint], t.LooseOffset, t.LooseScale);
                    copies++;
                }
                else
                {
                    var (crown, looseMesh) = Generated(variant, 1 + rng.Next(2));
                    Part(tree, "LeafCards", crown, cards[atlas, tint], new Vector3(0f, CrownDrop, 0f), Vector3.one);
                    Part(tree, "LeafLoose", looseMesh, loose[atlas, tint], new Vector3(0f, CrownDrop, 0f), Vector3.one);
                    recipes++;
                }
                if (atlas == 1) bushLeaves++;
                EditorUtility.SetDirty(tree.gameObject);
                converted++;
            }
            return $"Robles convertidos: {converted} ({copies} copias de modelo, {recipes} con la receta del Oak 2, {bushLeaves} con hojas de arbusto).";
        }

        /// <summary>Pasa a copa de hojas todos los abedules que todavia no la tienen (el de prueba queda como esta).</summary>
        [MenuItem("SpellSimulator/Map/Foliage Rollout: todos los abedules")]
        public static void AllBirchesFromMenu() => Debug.Log(AllBirches(GameObject.Find("Map/Trees")?.transform) + " " + FlammableSetup.SetupFoliage(null));

        public static string AllBirches(Transform trees)
        {
            if (trees == null) return "Falta Map/Trees";
            var cards = new Material[Tints.Length];
            var loose = new Material[Tints.Length];
            for (int t = 0; t < Tints.Length; t++)
            {
                cards[t] = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/StylizedFoliage_TreeBush_{t}.mat");
                loose[t] = AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/StylizedFoliage_TreeLooseBush_{t}.mat");
                if (cards[t] == null || loose[t] == null) return "Faltan los materiales de Foliage Rollout";
            }
            var meshes = new Dictionary<int, (Mesh crown, Mesh loose)>();
            int converted = 0, skipped = 0;
            foreach (Transform tree in trees)
            {
                var f = tree.GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null || !TryVariant(f.sharedMesh.name, "Birch_", out int variant)) continue;
                if (tree.Find("LeafCards") != null) { skipped++; continue; }
                if (!meshes.TryGetValue(variant, out var pair)) meshes[variant] = pair = BirchMeshes(variant);
                Vector3 p = tree.position;
                var rng = new System.Random(Mathf.RoundToInt(p.x * 61f) * 6007 + Mathf.RoundToInt(p.z * 97f));
                // Casi todos con el tinte calido del abedul de prueba; algunos neutros o frios para variar.
                double roll = rng.NextDouble();
                int tint = roll < 0.6 ? 1 : roll < 0.85 ? 0 : 2;
                ConvertBirch(tree, pair.crown, pair.loose, cards[tint], loose[tint]);
                converted++;
            }
            return $"Abedules convertidos: {converted} (ya tenian copa: {skipped}).";
        }

        /// <summary>Abedul de prueba: copa alta y angosta de tarjetas sobre los manchones del abedul, hojas claras.</summary>
        public static string BirchTest(Transform trees, Material cardsMat, Material looseMat)
        {
            var near = new Vector3(-30.2f, 0f, 10.9f);
            Transform best = null;
            float bestDistance = float.MaxValue;
            foreach (Transform t in trees)
            {
                var f = t.GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null || !TryVariant(f.sharedMesh.name, "Birch_", out _)) continue;
                float d = Vector3.Distance(new Vector3(t.position.x, 0f, t.position.z), near);
                if (d < bestDistance) { bestDistance = d; best = t; }
            }
            if (best == null) return "Sin abedules.";
            int variant = int.Parse(best.GetComponent<MeshFilter>().sharedMesh.name.Substring(6));
            var (crown, looseMesh) = BirchMeshes(variant);
            ConvertBirch(best, crown, looseMesh, cardsMat, looseMat);
            return $"Abedul de prueba en {best.position} (variante {variant}).";
        }

        private static void ConvertBirch(Transform tree, Mesh crown, Mesh looseMesh, Material cardsMat, Material looseMat)
        {
            Undo.RegisterFullObjectHierarchyUndo(tree.gameObject, "Foliage rollout");
            Clear(tree);
            var renderer = tree.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { renderer.sharedMaterials[0] };
            Part(tree, "LeafCards", crown, cardsMat, Vector3.zero, Vector3.one);
            Part(tree, "LeafLoose", looseMesh, looseMat, Vector3.zero, Vector3.one);
            EditorUtility.SetDirty(tree.gameObject);
        }

        /// <summary>Copa y hojas sueltas de un abedul de la variante dada (guardadas como asset).</summary>
        private static (Mesh crown, Mesh loose) BirchMeshes(int variant)
        {
            var blobs = BirchBlobs(variant, out int core);
            var coreBlobs = new Vector4[core];
            var outerBlobs = new Vector4[blobs.Length - core];
            System.Array.Copy(blobs, coreBlobs, core);
            System.Array.Copy(blobs, core, outerBlobs, 0, outerBlobs.Length);
            var coreMesh = FoliageCards.BuildCrown(coreBlobs, 1100 + variant, "core",
                new FoliageCards.CrownShape { CardsPerBlob = 10, CardScale = 1.3f, Shell = 0.6f, Squash = TreeBuilder.BirchCrownStretch });
            var outerMesh = FoliageCards.BuildCrown(outerBlobs, 1200 + variant, "outer",
                new FoliageCards.CrownShape { CardsPerBlob = 6, CardScale = 1.6f, Shell = 0.65f, Squash = 1.2f });
            var crown = new Mesh { name = $"BirchCards_T{variant}" };
            crown.CombineMeshes(new[]
            {
                new CombineInstance { mesh = coreMesh, transform = Matrix4x4.identity },
                new CombineInstance { mesh = outerMesh, transform = Matrix4x4.identity },
            }, true, false);
            Object.DestroyImmediate(coreMesh);
            Object.DestroyImmediate(outerMesh);
            var looseMesh = FoliageCards.BuildLooseCards(blobs, core, 1300 + variant, $"BirchLoose_T{variant}", 4, 0.85f, 2, 1.2f);
            return (FoliagePrototype.SaveMesh(crown), FoliagePrototype.SaveMesh(looseMesh));
        }

        /// <summary>Racimos del abedul: los tres manchones de siempre + racimos chicos pegados a lo largo de la copa.</summary>
        public static Vector4[] BirchBlobs(int variant, out int coreCount)
        {
            var core = TreeBuilder.BirchCrown(variant);
            coreCount = core.Length;
            float coreY = 0f;
            foreach (var c in core) coreY += c.y;
            coreY /= core.Length;
            var scattered = FoliageCards.ScatterCrown(1000 + variant, 13, 1.55f, 2.3f, coreY + 0.55f, 0.55f);
            var outer = new Vector4[scattered.Length - 1];
            System.Array.Copy(scattered, 1, outer, 0, outer.Length);
            return FoliageCards.ConnectCrown(core, outer, 0.85f);
        }

        private static void Clear(Transform tree)
        {
            foreach (var name in new[] { "LeafCards", "LeafLoose" })
            {
                var old = tree.Find(name);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
        }

        private static void Part(Transform tree, string name, Mesh mesh, Material mat, Vector3 localPosition, Vector3 localScale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(tree, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        internal static Material TintedMaterial(string name, string texture, float sway, float flutter, float erode, Color tint)
        {
            if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/_Project/Materials", "Foliage");
            var mat = FoliagePrototype.Material($"{MaterialFolder}/{name}.mat", texture, sway, 5f, flutter,
                AssetDatabase.LoadAssetAtPath<Texture2D>(FoliagePrototype.ErodePath), erode);
            mat.SetColor("_BaseColor", tint);
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }
    }
}

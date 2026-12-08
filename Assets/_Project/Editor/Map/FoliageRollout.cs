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
    /// es modelo). Al final los modelos vuelven a llamarse «Oak». MapBuilder.Build regenera los arboles y esto se pierde.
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

        public static string Build()
        {
            var trees = GameObject.Find("Map/Trees");
            if (trees == null) return "Falta Map/Trees";
            var templates = new Dictionary<string, Transform>();
            foreach (Transform t in trees.transform)
                if (System.Array.IndexOf(TemplateNames, t.name) >= 0) templates[t.name] = t;
            if (!templates.ContainsKey("Oak 1") || !templates.ContainsKey("Oak 2") || !templates.ContainsKey("Oak 3"))
                return "Faltan los robles modelo (Oak 1, Oak 2, Oak 3) en Map/Trees: ya se corrio y se renombraron?";

            var cards = new Material[2, Tints.Length];
            var loose = new Material[2, Tints.Length];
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
            foreach (Transform tree in trees.transform)
            {
                if (templates.ContainsValue(tree)) continue;
                var filter = tree.GetComponent<MeshFilter>();
                var renderer = tree.GetComponent<MeshRenderer>();
                if (filter == null || renderer == null || filter.sharedMesh == null || !filter.sharedMesh.name.StartsWith("Oak_")) continue;
                int variant = int.Parse(filter.sharedMesh.name.Substring(4));
                Vector3 p = tree.position;
                var rng = new System.Random(Mathf.RoundToInt(p.x * 73f) * 7919 + Mathf.RoundToInt(p.z * 131f));

                Undo.RegisterFullObjectHierarchyUndo(tree.gameObject, "Foliage rollout");
                Clear(tree);
                renderer.sharedMaterials = new[] { renderer.sharedMaterials[0] };

                int atlas = rng.NextDouble() < BushLeafChance ? 1 : 0;
                int tint = rng.Next(Tints.Length);
                Transform model = null;
                if (variant == 1) model = templates[rng.NextDouble() < 0.5 ? "Oak 2" : "Oak 3"];
                else if (variant == 0 && rng.NextDouble() < Oak1Chance) model = templates["Oak 1"];

                if (model != null)
                {
                    CopyPart(model, tree, "LeafCards", cards[atlas, tint]);
                    CopyPart(model, tree, "LeafLoose", loose[atlas, tint]);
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

            string birch = BirchTest(trees.transform, cards[1, 1], loose[1, 1]);
            // Los modelos vuelven a llamarse como el resto (el artista los nombro para la prueba).
            foreach (var t in templates.Values) { Undo.RecordObject(t.gameObject, "Foliage rollout"); t.name = "Oak"; }
            string fire = FlammableSetup.SetupFoliage(null);
            return $"Robles convertidos: {converted} ({copies} copias de modelo, {recipes} con la receta del Oak 2, {bushLeaves} con hojas de arbusto). "
                + $"{birch} Modelos renombrados a Oak: {templates.Count}. {fire}";
        }

        /// <summary>Pasa a copa de hojas todos los abedules que todavia no la tienen (el de prueba queda como esta).</summary>
        [MenuItem("SpellSimulator/Map/Foliage Rollout: todos los abedules")]
        public static void AllBirchesFromMenu() => Debug.Log(AllBirches());

        public static string AllBirches()
        {
            var trees = GameObject.Find("Map/Trees");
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
            foreach (Transform tree in trees.transform)
            {
                var f = tree.GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null || !f.sharedMesh.name.StartsWith("Birch_")) continue;
                if (tree.Find("LeafCards") != null) { skipped++; continue; }
                int variant = int.Parse(f.sharedMesh.name.Substring(6));
                if (!meshes.TryGetValue(variant, out var pair)) meshes[variant] = pair = BirchMeshes(variant);
                Vector3 p = tree.position;
                var rng = new System.Random(Mathf.RoundToInt(p.x * 61f) * 6007 + Mathf.RoundToInt(p.z * 97f));
                // Casi todos con el tinte calido del abedul de prueba; algunos neutros o frios para variar.
                double roll = rng.NextDouble();
                int tint = roll < 0.6 ? 1 : roll < 0.85 ? 0 : 2;
                ConvertBirch(tree, pair.crown, pair.loose, cards[tint], loose[tint]);
                converted++;
            }
            return $"Abedules convertidos: {converted} (ya tenian copa: {skipped}). " + FlammableSetup.SetupFoliage(null);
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
                if (f == null || f.sharedMesh == null || !f.sharedMesh.name.StartsWith("Birch_")) continue;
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

        private static void CopyPart(Transform model, Transform tree, string name, Material mat)
        {
            var source = model.Find(name);
            if (source == null) return;
            Part(tree, name, source.GetComponent<MeshFilter>().sharedMesh, mat, source.localPosition, source.localScale);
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

        private static Material TintedMaterial(string name, string texture, float sway, float flutter, float erode, Color tint)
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

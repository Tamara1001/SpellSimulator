using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// follaje-todos (2026-12-08, decisión de Tamara): los árboles que quedaban con la copa low-poly pasan a tarjetas de Lucio, como
    /// los robles y abedules de <see cref="FoliageRollout"/>:
    /// <list type="bullet">
    /// <item><b>CC0 Lite</b> (<c>Cc0Tree_N</c>): racimos sacados de su propia copa facetada (la silueta del modelo), con las hojas de
    /// roble o de arbusto y los tintes de los robles; copa de tarjetas + hojas sueltas, como un roble.</item>
    /// <item><b>Pinos del valle</b> (<c>Pine_N</c>): racimos por pisos que siguen la falda del pino (<see cref="PineBlobs"/>), achatados
    /// y cada vez más chicos hacia la punta, con las hojitas de arbusto en verde frío. Una sola malla (sin hojas sueltas): una pieza
    /// menos por pino, que son los más numerosos.</item>
    /// <item><b>Pinos de la ladera</b> (combinados por cuadrante en <c>MountainPines_N</c>): el tronco se recombina sin la copa y las
    /// copas de tarjetas van en una malla por cuadrante (<c>MountainPineCrowns_N</c>): 4 piezas en total. No tienen reactivo (están
    /// fuera del área jugable), así que no reaccionan.</item>
    /// </list>
    /// Lo que reacciona (viento, fuego, agua: <c>FoliageBurn</c> de follaje-reacciona) lo pone <c>FlammableSetup.SetupFoliage</c> a todo
    /// árbol de Map/Trees con hijos LeafCards/LeafLoose: los CC0 y los pinos entran solos. Idempotente y determinista.
    /// </summary>
    public static class FoliageAllTrees
    {
        /// <summary>Tintes del pino (multiplican el atlas de hojas de arbusto): verde frío, oscuro, claro.</summary>
        private static readonly Color[] PineTints = { new Color(0.6f, 0.78f, 0.66f), new Color(0.52f, 0.7f, 0.6f), new Color(0.68f, 0.84f, 0.7f) };

        /// <summary>Racimos chicos y achatados con tarjetas grandes: falda de pino, no bola de roble.</summary>
        public static FoliageCards.CrownShape PineShape => new FoliageCards.CrownShape { CardsPerBlob = 4, CardScale = 1.5f, Shell = 0.55f, Squash = 0.55f };

        /// <summary>El de la ladera, más liviano (se ve de lejos).</summary>
        public static FoliageCards.CrownShape MountainPineShape => new FoliageCards.CrownShape { CardsPerBlob = 2, CardScale = 1.9f, Shell = 0.5f, Squash = 0.55f };

        /// <summary>Racimos de la copa de un CC0: 7 en los comunes, 10 en los retorcidos (más grandes y abiertos).</summary>
        public static int Cc0BlobCount(int variant) => TreeBuilder.Cc0IsTwisted(variant) ? 10 : 7;

        /// <summary>
        /// Racimos (xyz centro, w radio) del pino <paramref name="variant"/>, con los mismos pisos que <c>TreeBuilder.PineWha</c>:
        /// por piso, un anillo de racimos sobre la falda y uno al centro; arriba, uno en la punta. <paramref name="lite"/> = el de la ladera.
        /// </summary>
        public static Vector4[] PineBlobs(int variant, bool lite)
        {
            variant = Mathf.Abs(variant) % TreeBuilder.PineVariants;
            int tiers = (lite ? 3 : 5) + variant % 2;
            float y = 1.35f, radius = 2.25f + 0.12f * variant, height = lite ? 2.4f : 1.9f;
            float step = lite ? 0.55f : 0.52f;
            var blobs = new List<Vector4>();
            for (int t = 0; t < tiers; t++)
            {
                int ring = lite ? 3 : Mathf.Clamp(Mathf.RoundToInt(radius * 2.4f), 3, 6);
                float yaw = (t * 47f + variant * 29f) * Mathf.Deg2Rad;
                for (int i = 0; i < ring; i++)
                {
                    float a = yaw + i * Mathf.PI * 2f / ring;
                    blobs.Add(new Vector4(Mathf.Cos(a) * radius * 0.6f, y + height * 0.2f, Mathf.Sin(a) * radius * 0.6f, radius * 0.42f));
                }
                blobs.Add(new Vector4(0f, y + height * 0.45f, 0f, radius * 0.5f));
                y += height * step;
                radius *= 0.76f;
                height *= 0.9f;
            }
            blobs.Add(new Vector4(0f, y + height * 0.35f, 0f, Mathf.Max(0.35f, radius * 0.6f)));   // punta
            return blobs.ToArray();
        }

        /// <summary>
        /// Racimos que cubren una nube de puntos (los vértices de la copa facetada de un CC0): centros repartidos por el punto más
        /// lejano a los ya elegidos (el primero, el más cercano al centro), corridos un 25 % hacia el centro para no salirse de la
        /// silueta; radio = el punto más lejano que le toca a cada uno × 0,85, entre 0,45 y 2,4 m.
        /// </summary>
        public static Vector4[] CrownBlobs(IList<Vector3> points, int count)
        {
            if (points == null || points.Count == 0 || count <= 0) return new Vector4[0];
            Vector3 centroid = Vector3.zero;
            foreach (var p in points) centroid += p;
            centroid /= points.Count;
            var centers = new List<Vector3>();
            int first = 0;
            for (int i = 1; i < points.Count; i++)
                if ((points[i] - centroid).sqrMagnitude < (points[first] - centroid).sqrMagnitude) first = i;
            centers.Add(points[first]);
            var nearest = new float[points.Count];
            for (int i = 0; i < points.Count; i++) nearest[i] = (points[i] - points[first]).sqrMagnitude;
            while (centers.Count < Mathf.Min(count, points.Count))
            {
                int far = 0;
                for (int i = 1; i < points.Count; i++) if (nearest[i] > nearest[far]) far = i;
                if (nearest[far] < 1e-6f) break;
                centers.Add(points[far]);
                for (int i = 0; i < points.Count; i++) nearest[i] = Mathf.Min(nearest[i], (points[i] - points[far]).sqrMagnitude);
            }
            for (int c = 0; c < centers.Count; c++) centers[c] = Vector3.Lerp(centers[c], centroid, 0.25f);
            var reach = new float[centers.Count];
            foreach (var p in points)
            {
                int best = 0;
                for (int c = 1; c < centers.Count; c++) if ((p - centers[c]).sqrMagnitude < (p - centers[best]).sqrMagnitude) best = c;
                reach[best] = Mathf.Max(reach[best], Vector3.Distance(p, centers[best]));
            }
            var blobs = new Vector4[centers.Count];
            for (int c = 0; c < centers.Count; c++)
                blobs[c] = new Vector4(centers[c].x, centers[c].y, centers[c].z, Mathf.Clamp(reach[c] * 0.85f, 0.45f, 2.4f));
            return blobs;
        }

        /// <summary>
        /// Map/Trees: CC0 y pinos a copa de tarjetas. <paramref name="cards"/>/<paramref name="loose"/>: los materiales con tinte de los
        /// robles ([hojas de roble o arbusto, tinte]); los del pino se crean acá. Misma semilla por posición que los robles.
        /// </summary>
        public static string Trees(Transform trees, Material[,] cards, Material[,] loose)
        {
            if (trees == null) return "Falta Map/Trees";
            var pineMats = PineMaterials();
            var cc0Meshes = new Dictionary<int, (Mesh cards, Mesh loose)>();
            var pineMeshes = new Dictionary<int, Mesh>();
            int cc0 = 0, pines = 0;
            foreach (Transform tree in trees)
            {
                var filter = tree.GetComponent<MeshFilter>();
                var renderer = tree.GetComponent<MeshRenderer>();
                if (filter == null || renderer == null || filter.sharedMesh == null) continue;
                string meshName = filter.sharedMesh.name;
                bool isCc0 = FoliageRollout.TryVariant(meshName, "Cc0Tree_", out int cv);
                bool isPine = !isCc0 && FoliageRollout.TryVariant(meshName, "Pine_", out cv);
                if (!isCc0 && !isPine) continue;
                Vector3 p = tree.position;
                var rng = new System.Random(Mathf.RoundToInt(p.x * 73f) * 7919 + Mathf.RoundToInt(p.z * 131f));
                Undo.RegisterFullObjectHierarchyUndo(tree.gameObject, "Foliage all trees");
                Clear(tree);
                if (isCc0)
                {
                    if (!cc0Meshes.TryGetValue(cv, out var pair)) cc0Meshes[cv] = pair = Cc0Meshes(filter.sharedMesh, cv);
                    if (pair.cards == null) continue;   // sin copa en la submalla 1: queda como estaba
                    renderer.sharedMaterials = new[] { renderer.sharedMaterials[0] };   // la copa facetada (submalla 1) deja de dibujarse
                    int atlas = rng.NextDouble() < 0.3 ? 1 : 0;
                    int tint = rng.Next(cards.GetLength(1));
                    Part(tree, "LeafCards", pair.cards, cards[atlas, tint]);
                    Part(tree, "LeafLoose", pair.loose, loose[atlas, tint]);
                    cc0++;
                }
                else
                {
                    if (!pineMeshes.TryGetValue(cv, out var crown))
                        pineMeshes[cv] = crown = FoliagePrototype.SaveMesh(FoliageCards.BuildCrown(PineBlobs(cv, false), 1500 + cv, $"PineCards_{cv}", PineShape));
                    renderer.sharedMaterials = new[] { renderer.sharedMaterials[0] };
                    Part(tree, "LeafCards", crown, pineMats[rng.Next(pineMats.Length)]);
                    pines++;
                }
                EditorUtility.SetDirty(tree.gameObject);
            }
            return $"CC0 con copa de tarjetas: {cc0}. Pinos con copa de tarjetas: {pines}.";
        }

        /// <summary>
        /// Pinos de la ladera: recombina cada cuadrante sin la copa y le agrega la copa de tarjetas combinada (un hijo por cuadrante).
        /// Usa los lugares que anotó <c>MapBuilder.BuildMountainPines</c> en este mismo Build; corrido suelto (sin Build) no hace nada.
        /// </summary>
        public static string MountainCrowns(Transform map)
        {
            var root = map != null ? map.Find("MountainPines") : null;
            if (root == null) return "Sin MountainPines.";
            var placed = MapBuilder.MountainPineInstances;
            if (placed.Count == 0) return "Pinos de la ladera: sin lugares anotados (solo en el Build).";
            var mat = PineMaterials()[0];
            var trunks = new Mesh[TreeBuilder.PineVariants];
            var crowns = new Mesh[TreeBuilder.PineVariants];
            for (int v = 0; v < trunks.Length; v++)
            {
                var full = TreeBuilder.BuildMountainPine(v).Build($"MountainPineTrunk_{v}");
                trunks[v] = new Mesh { name = full.name };
                trunks[v].SetVertices(full.vertices);
                trunks[v].SetColors(full.colors);
                var uv2 = new List<Vector4>();
                full.GetUVs(2, uv2);
                if (uv2.Count > 0) trunks[v].SetUVs(2, uv2);
                trunks[v].SetNormals(full.normals);
                trunks[v].SetTangents(full.tangents);
                trunks[v].SetTriangles(full.GetTriangles(0), 0);
                Object.DestroyImmediate(full);
                crowns[v] = FoliagePrototype.SaveMesh(FoliageCards.BuildCrown(PineBlobs(v, true), 1600 + v, $"MountainPineCards_{v}", MountainPineShape));
            }
            int pines = 0, tris = 0;
            int pieces = 0;
            for (int s = 0; s < MapBuilder.MountainPineSectors; s++)
            {
                var sector = root.Find($"MountainPines_{s}");
                if (sector == null) continue;
                var trunkParts = new List<CombineInstance>();
                var crownParts = new List<CombineInstance>();
                int crownVerts = 0, trunkVerts = 0;
                foreach (var (sec, variant, matrix) in placed)
                {
                    if (sec != s) continue;
                    trunkParts.Add(new CombineInstance { mesh = trunks[variant], transform = matrix });
                    crownParts.Add(new CombineInstance { mesh = crowns[variant], transform = matrix });
                    trunkVerts += trunks[variant].vertexCount;
                    crownVerts += crowns[variant].vertexCount;
                    pines++;
                }
                if (trunkParts.Count == 0) continue;
                var trunk = new Mesh { name = $"MountainPines_{s}" };
                if (trunkVerts > 65535) trunk.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                trunk.CombineMeshes(trunkParts.ToArray(), true, true);
                sector.GetComponent<MeshFilter>().sharedMesh = MapBuilder.SaveMesh(trunk);
                var crown = new Mesh { name = $"MountainPineCrowns_{s}" };
                if (crownVerts > 65535) crown.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                crown.CombineMeshes(crownParts.ToArray(), true, true);
                tris += crown.triangles.Length / 3;
                var old = sector.Find("Crowns");
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var go = Part(sector, "Crowns", FoliagePrototype.SaveMesh(crown), mat);
                MapBuilder.NoShadows(go);   // opt-mapa A7: sin sombra (el alpha test en el mapa de sombras era lo caro)
                go.isStatic = true;
                pieces++;
            }
            foreach (var t in trunks) Object.DestroyImmediate(t);
            return $"Pinos de la ladera con copa de tarjetas: {pines} ({tris} tris de copa en {pieces} piezas, sin sombra).";
        }

        /// <summary>Copa y hojas sueltas de un CC0 desde los vértices de su copa facetada (submalla 1). null si no tiene copa.</summary>
        private static (Mesh cards, Mesh loose) Cc0Meshes(Mesh tree, int variant)
        {
            if (tree.subMeshCount < 2) return (null, null);
            var vertices = tree.vertices;
            var points = new List<Vector3>();
            foreach (int i in tree.GetTriangles(1)) points.Add(vertices[i]);
            if (points.Count == 0) return (null, null);
            var blobs = CrownBlobs(points, Cc0BlobCount(variant));
            var cards = FoliageCards.BuildCrown(blobs, 1700 + variant, $"Cc0Cards_{variant}", FoliageCards.CrownShape.Default);
            var loose = FoliageCards.BuildLooseCards(blobs, blobs.Length, 1800 + variant, $"Cc0Loose_{variant}", 3, 1.2f);
            return (FoliagePrototype.SaveMesh(cards), FoliagePrototype.SaveMesh(loose));
        }

        private static Material[] PineMaterials()
        {
            var mats = new Material[PineTints.Length];
            for (int t = 0; t < mats.Length; t++)
                mats[t] = FoliageRollout.TintedMaterial($"StylizedFoliage_TreePine_{t}", FoliagePrototype.BushLeafAtlasPath, 0.07f, 0.02f, 0.5f, PineTints[t]);
            return mats;
        }

        private static void Clear(Transform tree)
        {
            foreach (var name in new[] { "LeafCards", "LeafLoose" })
            {
                var old = tree.Find(name);
                if (old != null) Object.DestroyImmediate(old.gameObject);
            }
        }

        /// <summary>
        /// Las hojas sueltas (LeafLoose) no proyectan sombra (opt-mapa A7): son tarjetas chicas y ralas alrededor de la copa, su sombra
        /// casi no se ve y el alpha test en el mapa de sombras cuesta. La copa (LeafCards) sigue proyectando. Devuelve cuántas cambió.
        /// </summary>
        public static int LooseWithoutShadows(Transform map)
        {
            int n = 0;
            if (map == null) return 0;
            foreach (var r in map.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.gameObject.name != "LeafLoose") continue;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                n++;
            }
            return n;
        }

        private static GameObject Part(Transform parent, string name, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return go;
        }
    }
}

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Reactions;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Vuelve inflamable el mundo: los pinos (arden y quedan carbonizados, sin romperse), el mobiliario y los libros de la
    /// torre, los caballetes y la mesa de dibujo (madera: arden, se propagan y se rompen). La piedra de la torre no arde.
    /// Menu: SpellSimulator > Interaction > Make World Flammable.
    /// </summary>
    public static class FlammableSetup
    {
        private const string WoodPath = "Assets/_Project/Data/Materials/Madera.asset";
        private const string TreePath = "Assets/_Project/Data/Materials/Arbol.asset";

        [MenuItem("SpellSimulator/Interaction/Make Foliage Flammable (arbustos y copas)")]
        public static void SetupFoliageFromMenu() => Debug.Log(SetupFoliage(null));

        [MenuItem("SpellSimulator/Interaction/Make World Flammable")]
        public static string Apply()
        {
            var wood = AssetDatabase.LoadAssetAtPath<MaterialProfile>(WoodPath);
            if (wood == null) return "Sin perfil Madera.";
            var tree = TreeProfile(wood);

            int trees = 0, furniture = 0;
            var trunks = GameObject.Find("Trees");
            if (trunks != null)
                foreach (Transform t in trunks.transform)
                    if (AddReactive(t.gameObject, tree, false)) trees++;

            var tower = GameObject.Find("Tower");
            if (tower != null)
                foreach (var go in WoodenTowerObjects(tower.transform))
                    if (AddReactive(go, wood, true)) furniture++;
            foreach (var name in new[] { "DraftingTable", "Easel_Study", "Easel_Field" })
            {
                var go = GameObject.Find(name);
                if (go != null && AddReactive(go, wood, true)) furniture++;
            }
            // Zonas de practica: caballetes y mesas de dibujo de madera.
            var practice = GameObject.Find("Practice");
            if (practice != null)
                foreach (Transform t in practice.transform)
                    if ((t.name.StartsWith("Easel_") || t.name.StartsWith("DraftingTable_") || t.name.StartsWith("Stand_") || t.name.StartsWith("Sign_")) &&
                        AddReactive(t.gameObject, wood, true)) furniture++;
            string grass = SetupGrassFire();
            string foliage = SetupFoliage(wood);
            string fracture = FracturedPropSetup.Apply();   // FISICAS_PLAN F2: piezas de lo que se rompe (despues de marcar los reactivos)
            return $"Inflamable: {trees} pinos y {furniture} muebles. {grass} {foliage} {fracture}";
        }

        private const string BushPath = "Assets/_Project/Data/Materials/Arbusto.asset";
        private const string LeafBurstPath = "Assets/_Project/Materials/LeafBurst.mat";
        private const string BushLooseAtlas = "Assets/_Project/Art/Textures/Foliage/tex_leaves_bush_loose_01.png";

        /// <summary>
        /// Follaje de tarjetas: los arbustos arden rapido, se ennegrecen enteros y al consumirse explotan en hojitas negras
        /// (FoliageBurn + LeafBurst); las copas de hojas de los arboles se ennegrecen con su arbol (sin explotar).
        /// </summary>
        public static string SetupFoliage(MaterialProfile wood)
        {
            if (wood == null) wood = AssetDatabase.LoadAssetAtPath<MaterialProfile>(WoodPath);
            if (wood == null) return "Sin perfil Madera.";
            var bush = BushProfile(wood);
            var burst = LeafBurstMaterial();
            int bushes = 0, crowns = 0;
            var prototype = GameObject.Find("Map/FoliagePrototype");
            if (prototype != null)
                foreach (var t in prototype.GetComponentsInChildren<Transform>(true))
                {
                    if (!t.name.StartsWith("Bush_") || t.Find("Body") == null) continue;
                    AddReactive(t.gameObject, bush, true);
                    var reactive = t.GetComponent<ElementReactive>();
                    if (reactive == null) continue;
                    var so = new SerializedObject(reactive);
                    so.FindProperty("profile").objectReferenceValue = bush;
                    so.FindProperty("tintRenderer").boolValue = false; // lo pinta FoliageBurn (todas las partes)
                    so.ApplyModifiedProperties();
                    var burn = t.GetComponent<FoliageBurn>() ?? t.gameObject.AddComponent<FoliageBurn>();
                    burn.Configure(t.GetComponentsInChildren<Renderer>(true), burst, true);
                    EditorUtility.SetDirty(burn);
                    bushes++;
                }
            var trees = GameObject.Find("Trees");
            if (trees != null)
                foreach (Transform t in trees.transform)
                {
                    var parts = new List<Renderer>();
                    foreach (var name in new[] { "LeafCards", "LeafLoose" })
                    {
                        var child = t.Find(name);
                        if (child != null && child.TryGetComponent(out Renderer r)) parts.Add(r);
                    }
                    if (parts.Count == 0 || t.GetComponent<ElementReactive>() == null) continue;
                    var burn = t.GetComponent<FoliageBurn>() ?? t.gameObject.AddComponent<FoliageBurn>();
                    burn.Configure(parts.ToArray(), burst, false);
                    EditorUtility.SetDirty(burn);
                    crowns++;
                }
            return $"Follaje: {bushes} arbustos y {crowns} copas de hojas inflamables.";
        }

        /// <summary>Perfil de arbusto: prende facil, arde poco y se consume (se rompe en hojitas negras).</summary>
        private static MaterialProfile BushProfile(MaterialProfile wood)
        {
            var bush = AssetDatabase.LoadAssetAtPath<MaterialProfile>(BushPath);
            if (bush == null)
            {
                bush = ScriptableObject.CreateInstance<MaterialProfile>();
                EditorUtility.CopySerialized(wood, bush);
                AssetDatabase.CreateAsset(bush, BushPath);
            }
            var so = new SerializedObject(bush);
            var p = so.FindProperty("parameters");
            p.FindPropertyRelative("flammable").boolValue = true;
            p.FindPropertyRelative("burnSeconds").floatValue = 6f;
            p.FindPropertyRelative("burnDestroys").boolValue = true;
            p.FindPropertyRelative("fracturable").boolValue = false;
            p.FindPropertyRelative("ignitionHeat").floatValue = 1.2f;
            p.FindPropertyRelative("spreadHeatPerSecond").floatValue = 0.45f;
            so.FindProperty("progressiveBurn").boolValue = false;
            so.FindProperty("dustWhenBurntAndHit").boolValue = false;
            var name = so.FindProperty("displayName");
            if (name != null) name.stringValue = "Arbusto";
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(bush);
            return bush;
        }

        /// <summary>Material de las hojitas que vuelan: particula sin luz con recorte de alfa y el atlas de hojas sueltas.</summary>
        private static Material LeafBurstMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(LeafBurstPath);
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, LeafBurstPath);
            }
            mat.shader = shader;
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(BushLooseAtlas));
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Surface", 0f);
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", 0.5f);
            mat.SetFloat("_Cull", 0f);
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssetIfDirty(mat);
            return mat;
        }

        /// <summary>
        /// Agrega el incendio de pasto a SystemManagers con el look del fuego. El suelo quemado ya no usa material propio:
        /// lo pinta StylizedLit desde el mapa global de GrassFire (Materials/BurntGround.hlsl).
        /// </summary>
        private static string SetupGrassFire()
        {
            var sys = GameObject.Find("SystemManagers");
            var output = sys != null ? sys.GetComponent<Output.SpellOutputController>() : null;
            if (sys == null || output == null) return "Sin SystemManagers.";
            var fire = output.LookFor(Compiler.ElementType.Fire);

            var grass = sys.GetComponent<GrassFire>() ?? sys.AddComponent<GrassFire>();
            var so = new SerializedObject(grass);
            so.FindProperty("fireLook").objectReferenceValue = fire;
            so.ApplyModifiedProperties();
            grass.ApplyDefaults(); // los valores guardados en la escena pisan los del codigo
            EditorUtility.SetDirty(grass);
            return "GrassFire listo.";
        }

        /// <summary>Perfil de arbol: arde mucho, contagia a lo que tiene cerca y queda carbonizado en pie.</summary>
        private static MaterialProfile TreeProfile(MaterialProfile wood)
        {
            var tree = AssetDatabase.LoadAssetAtPath<MaterialProfile>(TreePath);
            if (tree == null)
            {
                tree = ScriptableObject.CreateInstance<MaterialProfile>();
                EditorUtility.CopySerialized(wood, tree);
                AssetDatabase.CreateAsset(tree, TreePath);
            }
            var so = new SerializedObject(tree);
            var p = so.FindProperty("parameters");
            p.FindPropertyRelative("burnSeconds").floatValue = 30f;
            p.FindPropertyRelative("burnDestroys").boolValue = false;
            p.FindPropertyRelative("fracturable").boolValue = false;
            p.FindPropertyRelative("ignitionHeat").floatValue = 2.2f;
            p.FindPropertyRelative("spreadHeatPerSecond").floatValue = 0.35f;
            var shed = so.FindProperty("windShedsLeaves");
            if (shed != null) shed.boolValue = true; // FISICAS_PLAN F1: el viento le suelta hojas
            var name = so.FindProperty("displayName");
            if (name != null) name.stringValue = "Arbol";
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(tree);
            return tree;
        }

        /// <summary>
        /// El Laboratorio v2 (Map/Lab: plataforma, toldo, banco, papel de prueba, manga, fogon; y todo lo que empieza con «Lab»)
        /// no arde: el parche de fuego se materializa en la pista y el banco tiene que sobrevivir a los experimentos
        /// (LABORATORIO_PLAN riesgo 12). «Label» no cuenta.
        /// </summary>
        private static bool IsLab(Transform t)
        {
            for (; t != null; t = t.parent)
                if (t.name.StartsWith("Lab") && !t.name.StartsWith("Label")) return true;
            return false;
        }

        private static IEnumerable<GameObject> WoodenTowerObjects(Transform tower)
        {
            foreach (var r in tower.GetComponentsInChildren<MeshRenderer>(true))
            {
                string n = r.name;
                if (n.StartsWith("Chair") || n.StartsWith("Shelf") || n.EndsWith("Desk") || n.EndsWith("Table") ||
                    n.StartsWith("Workbench") || n == "TowerProps" || n == "Book" || n.StartsWith("Book_") || n.StartsWith("LibraryBook"))
                    yield return r.gameObject;
            }
        }

        private static bool AddReactive(GameObject go, MaterialProfile profile, bool movableSafe)
        {
            if (IsLab(go.transform)) return false;
            if (go.GetComponent<ElementReactive>() != null) return false;
            if (go.GetComponentInChildren<Renderer>() == null) return false;
            var reactive = go.AddComponent<ElementReactive>();
            var so = new SerializedObject(reactive);
            so.FindProperty("profile").objectReferenceValue = profile;
            so.ApplyModifiedProperties();
            // Para que el fuego y las exploraciones los encuentren hace falta un collider; si no tiene, uno disparador.
            if (go.GetComponentInChildren<Collider>() == null)
            {
                var box = go.AddComponent<BoxCollider>();
                var r = go.GetComponentInChildren<Renderer>();
                var local = go.transform.InverseTransformPoint(r.bounds.center);
                box.center = local;
                box.size = go.transform.InverseTransformVector(r.bounds.size);
                box.size = new Vector3(Mathf.Abs(box.size.x), Mathf.Abs(box.size.y), Mathf.Abs(box.size.z));
                box.isTrigger = true;
            }
            return true;
        }
    }
}

using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using SpellSimulator.Player;
using SpellSimulator.Rendering;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Materiales que en el Editor se ven bien y en la build de Quest salen MAGENTA (KI-178). Dos trampas:
    /// <list type="bullet">
    /// <item><c>GameObject.CreatePrimitive</c> sin material propio: en el Editor recibe el <c>Lit.mat</c> de URP (solo de Editor); en la
    /// build, el Default-Material (Standard). Se detecta por el material (el por defecto del pipeline o una instancia «Lit (Instance)»
    /// sin asset).</item>
    /// <item><c>Shader.Find("X")</c> de un shader que ningún asset de la build usa: en la build devuelve null.</item>
    /// </list>
    /// El smoke usa <see cref="CheckBelt"/> (estricto) y <see cref="SceneOffenders"/> (informativo). El menú escribe la auditoría
    /// completa en <c>Logs/harness-shaders.txt</c>.
    /// </summary>
    public static class HarnessRuntimeMaterials
    {
        private const string ReportPath = "Logs/harness-shaders.txt";
        private static readonly Regex FindCall = new Regex("Shader\\.Find\\(\\s*\"([^\"]+)\"", RegexOptions.Compiled);
        private static readonly Regex FindByConstant = new Regex("Shader\\.Find\\(\\s*([A-Za-z_][A-Za-z0-9_]*)\\s*\\)", RegexOptions.Compiled);
        private static readonly Regex ConstString = new Regex("const\\s+string\\s+([A-Za-z_][A-Za-z0-9_]*)\\s*=\\s*\"([^\"]+)\"", RegexOptions.Compiled);

        /// <summary>
        /// Arma un cinturón de VR suelto sobre el jugador de la escena (no hace falta estar en VR: las ranuras se crean en Init) y
        /// revisa que TODOS sus renderers tengan un material que URP dibuje en la build. Devuelve null si pasa o el motivo.
        /// </summary>
        public static string CheckBelt(PlayerInteractor interactor, PlayerInputReader reader)
        {
            if (interactor == null || reader == null) return "sin jugador en la escena";
            if (!RuntimeMaterials.TemplatesPresent) return "faltan las plantillas Resources/" + RuntimeMaterials.LitPath + " y " + RuntimeMaterials.UnlitPath;
            var host = new GameObject("HarnessBeltHost");
            // Fuera de VR su Update/LateUpdate no hacen nada: solo interesa lo que arma Init.
            try
            {
                var belt = host.AddComponent<VrInventoryBelt>();
                belt.Init(interactor, reader, interactor.GetComponent<InkSupply>());
                var bad = new List<string>();
                int count = 0;
                foreach (string rootName in new[] { "VrInventoryBelt", "VrHeldFlask" })
                {
                    GameObject root = FindRoot(rootName);
                    if (root == null) return "el cinturón no armó " + rootName;
                    foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
                    {
                        count++;
                        string why = Why(r);
                        if (why != null) bad.Add(r.name + ": " + why);
                    }
                }
                if (count < 10) return $"el cinturón armó solo {count} renderers";
                // cinturon21: correa, hebilla, las 3 fundas, los 3 frascos, el grimorio y la notita.
                Transform beltRoot = FindRoot("VrInventoryBelt").transform;
                foreach (string part in new[] { "Strap", "Buckle", "Slot1", "Slot2", "Slot3", "Ink0", "Ink1", "Ink2", "Book", "GestureNote" })
                    if (beltRoot.Find(part) == null) return "al cinturón le falta " + part;
                return bad.Count == 0 ? null : string.Join(", ", bad);
            }
            finally
            {
                Object.DestroyImmediate(host); // su OnDestroy suelta eventos y materiales
                DestroyRoot("VrInventoryBelt");
                DestroyRoot("VrHeldFlask");
            }
        }

        /// <summary>
        /// cinturon22 (bug de la intermedia 8: el cinturón no mostraba los objetos guardados): arma el cinturón suelto, guarda en la
        /// funda 1 una herramienta de la escena (o un cubo si no hay) y exige que su maqueta se vea: activa, con renderers prendidos y
        /// materiales que URP dibuja, en la capa del cinturón, de 1 a 7 cm y sobre la etiqueta. Null si pasa o el motivo.
        /// </summary>
        public static string CheckBeltModel()
        {
            if (!RuntimeMaterials.TemplatesPresent) return "faltan las plantillas de RuntimeMaterials";
            GameObject item = null, spare = null;
            var tool = Object.FindFirstObjectByType<SpellSimulator.World.PhysicalTool>(FindObjectsInactive.Include);
            if (tool != null) item = tool.gameObject;
            else
            {
                spare = GameObject.CreatePrimitive(PrimitiveType.Cube);
                spare.transform.localScale = new Vector3(0.3f, 0.05f, 0.08f);
                spare.GetComponent<Renderer>().sharedMaterial = RuntimeMaterials.SharedLit;
                item = spare;
            }
            var visual = new VrBeltVisual(VrBeltMath.Radius);
            try
            {
                visual.Root.position = new Vector3(0f, -600f, 0f);
                if (!visual.SetModel(0, item)) return "no armó la maqueta de " + item.name;
                GameObject model = visual.Models[0];
                if (!model.activeInHierarchy) return "la maqueta de " + item.name + " está apagada";
                var renderers = model.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0) return "la maqueta de " + item.name + " no tiene renderers";
                Bounds bounds = renderers[0].bounds;
                foreach (Renderer r in renderers)
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy) return "renderer apagado en la maqueta: " + r.name;
                    if (r.gameObject.layer != visual.Root.gameObject.layer) return "maqueta en otra capa que el cinturón: " + r.name;
                    string why = Why(r);
                    if (why != null) return "maqueta " + r.name + ": " + why;
                    bounds.Encapsulate(r.bounds);
                }
                float longest = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
                if (longest < 0.01f || longest > 0.07f) return $"maqueta de {longest * 100f:0.0} cm (va de 1 a 7)";
                Transform tag = visual.Pivots[0].Find("Tag");
                if (tag == null) return "la funda 1 no tiene etiqueta";
                if (Vector3.Distance(bounds.center, tag.position) > 0.06f) return "la maqueta no queda sobre la etiqueta";
                if (Vector3.Dot(bounds.center - tag.position, tag.up) < 0f) return "la maqueta queda debajo de la etiqueta";
                visual.SetModel(0, null);
                return visual.Models[0] == null ? null : "al vaciar la funda la maqueta no se fue";
            }
            finally
            {
                visual.Destroy();
                if (spare != null) Object.DestroyImmediate(spare);
            }
        }

        /// <summary>
        /// Escombros pedidos sin material (<c>DebrisPool.Spawn(..., null, ...)</c>): deben salir con el plan B de
        /// <see cref="RuntimeMaterials.SharedLit"/>, no con el material por defecto de CreatePrimitive. Null si pasa o el motivo.
        /// </summary>
        public static string CheckDebrisFallback()
        {
            Rigidbody rb = SpellSimulator.Reactions.DebrisPool.Spawn(new Vector3(0f, -500f, 0f), Quaternion.identity, Vector3.one * 0.1f, null, Color.gray, 1f);
            try
            {
                if (rb == null) return "DebrisPool.Spawn devolvió null";
                var r = rb.GetComponent<Renderer>();
                return r == null ? "el escombro no tiene renderer" : Why(r);
            }
            finally { SpellSimulator.Reactions.DebrisPool.ClearAll(); }
        }

        /// <summary>Renderers de la escena abierta con un material que saldría magenta en la build («ruta: motivo»).</summary>
        public static List<string> SceneOffenders()
        {
            var list = new List<string>();
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue; // los VFX los cubre ShaderWarmup
                if (!r.enabled) continue; // p. ej. la cápsula apagada del prefab del jugador (Lit.mat serializado: ese sí entra en la build)
                string why = Why(r);
                if (why != null) list.Add(PathOf(r.transform) + ": " + why);
            }
            return list;
        }

        /// <summary>Motivo por el que el renderer saldría magenta en la build, o null si está bien.</summary>
        public static string Why(Renderer r)
        {
            Material defaultMat = GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.defaultMaterial : null;
            foreach (Material m in r.sharedMaterials)
            {
                if (m == null) return "material vacío";
                if (defaultMat != null && m == defaultMat) return "material por defecto de CreatePrimitive (en la build es Standard)";
                if (RuntimeMaterialRules.IsEditorDefaultName(m.name) && string.IsNullOrEmpty(AssetDatabase.GetAssetPath(m)))
                    return "instancia del material por defecto de CreatePrimitive (en la build es Standard)";
                if (!RuntimeMaterials.IsUrpSafe(m.shader)) return "shader " + (m.shader != null ? m.shader.name : "null") + " no lo dibuja URP";
            }
            return null;
        }

        /// <summary>
        /// Shaders pedidos por nombre en el código de runtime que NO están garantizados en la build (ni en Always Included, ni en
        /// Resources, ni usados por un material de Resources o de las escenas del build). «Archivo:línea: shader».
        /// </summary>
        public static List<string> ShaderFindRisks()
        {
            var included = IncludedShaderNames();
            var risks = new List<string>();
            foreach (string file in Directory.GetFiles("Assets/_Project/Scripts", "*.cs", SearchOption.AllDirectories))
            {
                string[] lines = File.ReadAllLines(file);
                // Constantes del archivo («const string ShaderName = "X"»), para Shader.Find(ShaderName).
                var constants = new Dictionary<string, string>();
                foreach (string line in lines)
                {
                    Match c = ConstString.Match(line);
                    if (c.Success) constants[c.Groups[1].Value] = c.Groups[2].Value;
                }
                for (int i = 0; i < lines.Length; i++)
                {
                    foreach (Match match in FindCall.Matches(lines[i]))
                    {
                        string name = match.Groups[1].Value;
                        if (!included.Contains(name)) risks.Add($"{file.Replace('\\', '/')}:{i + 1}: {name}");
                    }
                    foreach (Match match in FindByConstant.Matches(lines[i]))
                    {
                        if (!constants.TryGetValue(match.Groups[1].Value, out string name)) continue; // variable: no se puede saber
                        if (!included.Contains(name)) risks.Add($"{file.Replace('\\', '/')}:{i + 1}: {name}");
                    }
                }
            }
            return risks;
        }

        /// <summary>Nombres de los shaders que seguro entran en la build (aproximación por dependencias de assets).</summary>
        public static HashSet<string> IncludedShaderNames()
        {
            var names = new HashSet<string>();
            var graphics = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
            if (graphics != null)
            {
                SerializedProperty always = new SerializedObject(graphics).FindProperty("m_AlwaysIncludedShaders");
                for (int i = 0; always != null && i < always.arraySize; i++)
                    if (always.GetArrayElementAtIndex(i).objectReferenceValue is Shader s) names.Add(s.name);
            }
            var roots = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
                if (scene.enabled) roots.Add(scene.path);
            foreach (string guid in AssetDatabase.FindAssets("t:Object", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("/Resources/")) roots.Add(path);
            }
            // El pipeline (y sus renderer features) también arrastra shaders.
            for (int q = 0; q < QualitySettings.count; q++)
            {
                RenderPipelineAsset rp = QualitySettings.GetRenderPipelineAssetAt(q);
                if (rp != null) roots.Add(AssetDatabase.GetAssetPath(rp));
            }
            foreach (string dep in AssetDatabase.GetDependencies(roots.ToArray(), true))
            {
                if (dep.EndsWith(".shader") || dep.EndsWith(".shadergraph"))
                {
                    var shader = AssetDatabase.LoadAssetAtPath<Shader>(dep);
                    if (shader != null) names.Add(shader.name);
                }
                else if (dep.EndsWith(".mat"))
                {
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(dep);
                    if (mat != null && mat.shader != null) names.Add(mat.shader.name);
                }
            }
            return names;
        }

        [MenuItem("SpellSimulator/Harness/Auditar shaders de runtime")]
        public static void Audit()
        {
            var sb = new StringBuilder();
            List<string> risks = ShaderFindRisks();
            sb.AppendLine($"Shader.Find sin garantía de estar en la build: {risks.Count}");
            foreach (string r in risks) sb.AppendLine("  " + r);
            if (EditorApplication.isPlaying)
            {
                List<string> scene = SceneOffenders();
                sb.AppendLine($"Renderers de la escena que saldrían magenta en la build: {scene.Count}");
                foreach (string s in scene) sb.AppendLine("  " + s);
            }
            else sb.AppendLine("(entrar en Play para auditar también los renderers creados en runtime)");
            Directory.CreateDirectory("Logs");
            File.WriteAllText(ReportPath, sb.ToString());
            Debug.Log("[Shaders] " + sb);
        }

        private static GameObject FindRoot(string name)
        {
            foreach (GameObject go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (go.name == name) return go;
            return null;
        }

        private static void DestroyRoot(string name)
        {
            GameObject go;
            while ((go = FindRoot(name)) != null) Object.DestroyImmediate(go);
        }

        private static string PathOf(Transform t)
        {
            string path = t.name;
            for (Transform p = t.parent; p != null; p = p.parent) path = p.name + "/" + path;
            return path;
        }
    }
}

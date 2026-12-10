using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Conserva los ajustes manuales de la escena frente a MapBuilder.Build() (que regenera todo desde codigo).
    /// Al EMPEZAR un Build compara la escena abierta con la "linea base" (posiciones al terminar el Build anterior,
    /// Data/MapBaseline.json): lo que la usuaria movio a mano se guarda en Data/MapOverrides.json. Al TERMINAR el Build
    /// se reaplican esos overrides sobre los objetos regenerados (mismo camino jerarquico) y se escribe la nueva linea base.
    /// KI-216 (dos PCs): la linea base se VERSIONA junto con la escena (antes era Logs/MapBaseline.json, local: en la PC que no hizo
    /// el ultimo Build comparaba contra su propio Build viejo y tomaba como "ajuste manual" todo lo que habia movido la otra, 199
    /// entradas falsas). Va una entrada por linea para que el commit muestre solo lo que cambio. Como red, si un Build detecta mas de
    /// <see cref="MaxManualEdits"/> ajustes, no los guarda (es una linea base que no corresponde a la escena) y los deja en Logs para revisar.
    /// Menus: SpellSimulator/Map/Capturar mi layout manual, Borrar overrides del layout.
    /// </summary>
    public static class MapLayout
    {
        private const string OverridesPath = "Assets/_Project/Data/MapOverrides.json";
        public const string BaselinePath = "Assets/_Project/Data/MapBaseline.json";
        private static readonly string RejectedPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "MapLayout_rechazados.json"));
        /// <summary>Mas ajustes manuales que esto entre dos Builds no son de la usuaria: la linea base no es la de esta escena.</summary>
        public const int MaxManualEdits = 40;
        private const float PositionEpsilon = 0.02f, AngleEpsilon = 1f, ScaleEpsilon = 0.01f;

        [System.Serializable]
        public struct Entry
        {
            public string path;
            // Valores LOCALES (si se mueve un padre a mano, los hijos no figuran como cambiados).
            public Vector3 position;
            public Quaternion rotation;
            public Vector3 scale;
        }

        [System.Serializable]
        private class Table { public List<Entry> entries = new List<Entry>(); }

        // Raices que no se siguen (cantidad enorme y siempre regeneradas: terreno, vegetacion, agua).
        private static readonly string[] IgnoredRoots = { "Terrain", "Trees", "Grass", "Rocks", "Lake", "River", "Waterfall", "Water" };

        // ---------------------------------------------------------------- API usada por MapBuilder

        /// <summary>Al empezar el Build: detecta lo movido a mano desde la ultima linea base y lo suma a los overrides.</summary>
        public static int CaptureManualEdits(Scene scene)
        {
            var baseline = Load(BaselinePath, absolute: false);
            if (baseline.Count == 0)
            {
                Debug.LogWarning($"[MapLayout] no hay linea base ({BaselinePath}): este Build no detecta ajustes manuales; al terminar la escribe (commitearla con la escena).");
                return 0;
            }
            var current = Snapshot(scene);
            var found = new Dictionary<string, Entry>();
            foreach (var kv in current)
                if (baseline.TryGetValue(kv.Key, out var old) && Differs(old, kv.Value)) found[kv.Key] = kv.Value;
            if (found.Count == 0) return 0;
            if (!IsPlausibleManualEdit(found.Count))
            {
                Save(RejectedPath, found, absolute: true);
                Debug.LogError($"[MapLayout] {found.Count} objetos distintos de la linea base: son demasiados para ser ajustes a mano (tope {MaxManualEdits}), " +
                               $"asi que NO se guardan en {OverridesPath}. Seguramente la escena y {BaselinePath} no son del mismo Build (¿se commiteo uno sin el otro?). " +
                               $"Quedaron en {RejectedPath} por si alguno era de verdad: copiarlo a mano a los overrides.");
                return 0;
            }
            var overrides = Load(OverridesPath, absolute: false);
            foreach (var kv in found) overrides[kv.Key] = kv.Value;
            Save(OverridesPath, overrides, absolute: false);
            return found.Count;
        }

        /// <summary>Si una cantidad de objetos movidos entre dos Builds puede ser trabajo a mano (KI-216). Logica pura, con test.</summary>
        public static bool IsPlausibleManualEdit(int changed) => changed >= 0 && changed <= MaxManualEdits;

        /// <summary>Al terminar el Build: reaplica los overrides y escribe la nueva linea base.</summary>
        public static int ApplyAndRecord(Scene scene)
        {
            var overrides = Load(OverridesPath, absolute: false);
            int applied = 0;
            if (overrides.Count > 0)
            {
                var byPath = Index(scene);
                foreach (var kv in overrides)
                {
                    if (IsGeneratedLabelPath(kv.Key)) continue;   // mapa28: un texto de cartel generado no se mueve a mano
                    if (!byPath.TryGetValue(kv.Key, out var go) || go == null) continue;
                    go.transform.localPosition = kv.Value.position;
                    go.transform.localRotation = kv.Value.rotation;
                    go.transform.localScale = kv.Value.scale;
                    var rb = go.GetComponent<Rigidbody>();
                    if (rb != null && !rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
                    applied++;
                }
            }
            SaveBaseline(Snapshot(scene));
            return applied;
        }

        /// <summary>
        /// Descarta de Data/MapOverrides.json las entradas dadas (por camino jerarquico) cuando <paramref name="shouldDrop"/>
        /// las acepta (null = siempre). Para cuando un objeto se muda por codigo y su pose guardada quedo vieja. Idempotente:
        /// si la entrada ya no esta, no hace nada. Se llama despues de CaptureManualEdits y antes de ApplyAndRecord. Avisa en el log.
        /// </summary>
        public static int DropEntries(System.Func<Entry, bool> shouldDrop, string reason, params string[] paths)
        {
            var overrides = Load(OverridesPath, absolute: false);
            int dropped = 0;
            foreach (string path in paths)
            {
                if (!overrides.TryGetValue(path, out var entry) || (shouldDrop != null && !shouldDrop(entry))) continue;
                overrides.Remove(path);
                dropped++;
                Debug.LogWarning($"[MapLayout] override descartado de {path} ({reason}): estaba en {entry.position}.");
            }
            if (dropped > 0) Save(OverridesPath, overrides, absolute: false);
            return dropped;
        }

        // ---------------------------------------------------------------- menus

        [MenuItem("SpellSimulator/Map/Capturar mi layout manual")]
        public static void CaptureNow()
        {
            int n = CaptureManualEdits(SceneManager.GetActiveScene());
            Debug.Log($"[MapLayout] {n} objetos movidos a mano guardados en {OverridesPath}.");
        }

        [MenuItem("SpellSimulator/Map/Borrar overrides del layout")]
        public static void ClearOverrides()
        {
            AssetDatabase.DeleteAsset(OverridesPath);
            Debug.Log("[MapLayout] Overrides borrados: el proximo Build vuelve al layout generado.");
        }

        /// <summary>Siembra la linea base desde otra escena (p. ej. la ultima version commiteada) para detectar ediciones previas.</summary>
        public static void SeedBaselineFrom(Scene scene) => SaveBaseline(Snapshot(scene));

        /// <summary>
        /// Escribe la linea base versionada: JSON valido para JsonUtility, pero con una entrada por linea (ordenadas por camino), asi
        /// el diff de cada Build muestra solo los objetos que cambiaron y no 600 kB en una linea.
        /// </summary>
        private static void SaveBaseline(Dictionary<string, Entry> data)
        {
            var list = new List<Entry>(data.Values);
            list.Sort((a, b) => string.CompareOrdinal(a.path, b.path));
            var sb = new System.Text.StringBuilder(list.Count * 160);
            sb.Append("{\"entries\":[\n");
            for (int i = 0; i < list.Count; i++)
            {
                sb.Append(JsonUtility.ToJson(list[i]));
                sb.Append(i + 1 < list.Count ? ",\n" : "\n");
            }
            sb.Append("]}\n");
            string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", BaselinePath));
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllText(full, sb.ToString());
            AssetDatabase.ImportAsset(BaselinePath);
        }

        // ---------------------------------------------------------------- internos

        private static bool Tracked(Transform t)
        {
            for (var p = t; p != null; p = p.parent)
                foreach (var ignored in IgnoredRoots)
                    if (p.name == ignored || p.name.StartsWith(ignored + "_")) return false;
            if (IsGeneratedLabel(t)) return false;
            return t.GetComponent<Camera>() == null && t.GetComponent<Light>() == null;
        }

        /// <summary>
        /// mapa28: los textos de los carteles («Label», «LabelBack») los arma el generador y su posicion local la corrigen pasos posteriores
        /// (el desplazamiento por el icono: la linea base los guardaba en x 0,185 y la escena en x 0). No son ajustes manuales: no se rastrean,
        /// asi dos Builds seguidos no inventan overrides falsos (z -0,019) ni el aviso de «54 objetos distintos de la linea base».
        /// </summary>
        public static bool IsGeneratedLabel(Transform t) =>
            t.name.StartsWith("Label", System.StringComparison.Ordinal) && t.GetComponent<TMPro.TMP_Text>() != null;

        /// <summary>mapa28: camino de un texto generado (por si quedo en Data/MapOverrides.json de un Build anterior al arreglo).</summary>
        public static bool IsGeneratedLabelPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            int slash = path.LastIndexOf('/');
            string leaf = slash >= 0 ? path.Substring(slash + 1) : path;
            return leaf.StartsWith("Label", System.StringComparison.Ordinal) && slash > 0;
        }

        private static string PathOf(Transform t, Dictionary<Transform, string> cache)
        {
            if (cache.TryGetValue(t, out var cached)) return cached;
            string local = t.name;
            if (t.parent != null)
            {
                // Indice entre hermanos con el mismo nombre (para distinguir duplicados).
                int same = 0;
                for (int i = 0; i < t.GetSiblingIndex(); i++)
                    if (t.parent.GetChild(i).name == t.name) same++;
                if (same > 0) local += "#" + same;
                local = PathOf(t.parent, cache) + "/" + local;
            }
            else
            {
                var roots = t.gameObject.scene.GetRootGameObjects();
                int same = 0;
                for (int i = 0; i < roots.Length; i++)
                {
                    if (roots[i].transform == t) break;
                    if (roots[i].name == t.name) same++;
                }
                if (same > 0) local += "#" + same;
            }
            cache[t] = local;
            return local;
        }

        private static Dictionary<string, Entry> Snapshot(Scene scene)
        {
            var result = new Dictionary<string, Entry>();
            var cache = new Dictionary<Transform, string>();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (!Tracked(t)) continue;
                    string path = PathOf(t, cache);
                    result[path] = new Entry { path = path, position = t.localPosition, rotation = t.localRotation, scale = t.localScale };
                }
            return result;
        }

        private static Dictionary<string, GameObject> Index(Scene scene)
        {
            var result = new Dictionary<string, GameObject>();
            var cache = new Dictionary<Transform, string>();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    result[PathOf(t, cache)] = t.gameObject;
            return result;
        }

        private static bool Differs(Entry a, Entry b)
        {
            return (a.position - b.position).sqrMagnitude > PositionEpsilon * PositionEpsilon
                || Quaternion.Angle(a.rotation, b.rotation) > AngleEpsilon
                || (a.scale - b.scale).sqrMagnitude > ScaleEpsilon * ScaleEpsilon;
        }

        private static Dictionary<string, Entry> Load(string path, bool absolute)
        {
            var dict = new Dictionary<string, Entry>();
            string full = absolute ? path : Path.GetFullPath(Path.Combine(Application.dataPath, "..", path));
            if (!File.Exists(full)) return dict;
            var table = JsonUtility.FromJson<Table>(File.ReadAllText(full));
            if (table?.entries == null) return dict;
            foreach (var e in table.entries) dict[e.path] = e;
            return dict;
        }

        private static void Save(string path, Dictionary<string, Entry> data, bool absolute)
        {
            var table = new Table();
            foreach (var e in data.Values) table.entries.Add(e);
            table.entries.Sort((a, b) => string.CompareOrdinal(a.path, b.path));
            string full = absolute ? path : Path.GetFullPath(Path.Combine(Application.dataPath, "..", path));
            Directory.CreateDirectory(Path.GetDirectoryName(full));
            File.WriteAllText(full, JsonUtility.ToJson(table, absolute == false));
            if (!absolute) AssetDatabase.ImportAsset(path);
        }
    }
}

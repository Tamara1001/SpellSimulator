using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using SpellSimulator.Audio;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// audio21: emisores de ambiente 3D del mapa (<see cref="AmbientEmitter"/>): viento entre los árboles en las arboledas más tupidas y el
    /// arroyo a lo largo del río. Los calcula del mapa ya armado (árboles bajo «Map/Trees», malla «River»), así que sobreviven a
    /// <see cref="MapBuilder.Build"/> (que lo llama) y se pueden rehacer solos: menú SpellSimulator/Audio/Emisores de ambiente.
    /// Pocos a propósito (Quest): cada loop 3D decodifica aunque no se oiga.
    /// </summary>
    public static class MapAmbience
    {
        public const string RootName = "AmbienceAudio";
        /// <summary>Celdas (m) en las que se cuentan los árboles; cuántas arboledas suenan y con cuántos árboles como mínimo.</summary>
        public const float GroveCell = 30f;
        public const int MaxGroves = 3, MinTreesPerGrove = 6;
        /// <summary>Altura (m) del emisor del arroyo sobre el agua (el del viento va a media altura de los árboles).</summary>
        public const float StreamHeight = 0.6f;

        [MenuItem("SpellSimulator/Audio/Emisores de ambiente")]
        public static string BuildInScene()
        {
            var map = GameObject.Find("Map");
            if (map == null) return "Sin «Map» en la escena";
            string result = Build(map.transform);
            EditorSceneManager.MarkSceneDirty(map.scene);
            return result;
        }

        public static string Build(Transform map)
        {
            var old = map.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(RootName).transform;
            root.SetParent(map, false);

            int groves = 0;
            foreach (Vector3 at in Groves(map.Find("Trees")))
                Emitter(root, $"WindTrees_{groves++}", "wind_trees", at);

            int streams = 0;
            var river = map.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name == "River" && f.sharedMesh != null);
            if (river != null)
            {
                Vector3[] v = river.sharedMesh.vertices;   // cuatro esquinas: 0-1 al pie de la cascada, 2-3 en el lago
                if (v.Length >= 4)
                {
                    Vector3 from = river.transform.TransformPoint((v[0] + v[1]) * 0.5f), to = river.transform.TransformPoint((v[2] + v[3]) * 0.5f);
                    foreach (float t in new[] { 0.3f, 0.7f })
                        Emitter(root, $"Stream_{streams++}", "stream", Vector3.Lerp(from, to, t) + Vector3.up * StreamHeight);
                }
            }
            return $"Ambiente 3D: {groves} arboledas con viento, {streams} emisores de arroyo.";
        }

        /// <summary>Centro de las arboledas más tupidas: se cuentan los árboles por celda y suenan las <see cref="MaxGroves"/> con más.</summary>
        private static IEnumerable<Vector3> Groves(Transform trees)
        {
            if (trees == null) return Enumerable.Empty<Vector3>();
            var positions = trees.GetComponentsInChildren<Renderer>(true).Select(r => r.bounds.center).ToList();
            if (positions.Count == 0)
                for (int i = 0; i < trees.childCount; i++) positions.Add(trees.GetChild(i).position);
            return positions
                .GroupBy(p => new Vector2Int(Mathf.FloorToInt(p.x / GroveCell), Mathf.FloorToInt(p.z / GroveCell)))
                .Where(g => g.Count() >= MinTreesPerGrove)
                .OrderByDescending(g => g.Count())
                .Take(MaxGroves)
                .Select(g => new Vector3(g.Average(p => p.x), g.Average(p => p.y), g.Average(p => p.z)));
        }


        private static void Emitter(Transform root, string name, string cue, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = at;
            var emitter = go.AddComponent<AmbientEmitter>();
            var so = new SerializedObject(emitter);
            so.FindProperty("cue").stringValue = cue;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

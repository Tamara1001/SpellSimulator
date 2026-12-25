using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// [Harness] luz26 (propuesta de iluminación horneada): capturas de Pradera desde puntos fijos con variantes que se pueden simular
    /// sin hornear nada, para mostrarle a Tamara el antes y el después de las opciones baratas. Todo es temporal: al terminar se
    /// restauran los valores y la escena no se guarda.
    /// <list type="bullet">
    /// <item><c>actual</c>: como está.</item>
    /// <item><c>sombra_corta</c>: distancia de sombras realtime 25 m en vez de 50 (opción 4a).</item>
    /// <item><c>lejos_sin_luz</c>: montañas, pinos de montaña y árboles a más de 60 m sin sombras realtime (proyectar y recibir) y
    /// niebla desde 35 m: aproxima la lejanía horneada en peor calidad (opción 3), sin la sombra horneada.</item>
    /// </list>
    /// Salida: Docs/Capturas/luz26/&lt;vista&gt;_&lt;variante&gt;.png. Menú: SpellSimulator &gt; Harness &gt; Capturas luz26.
    /// </summary>
    public static class HarnessLuz26Capture
    {
        private const string ScenePath = "Assets/_Project/Scenes/Pradera.unity";
        public const float FarDistance = 60f;
        public const float ShortShadow = 25f;
        public const float NearFog = 35f;

        [MenuItem("SpellSimulator/Harness/Capturas luz26 (propuesta de luz)")]
        public static void Menu() => Debug.Log("[luz26] " + Run());

        public static string Run()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            string dir = Path.Combine(Directory.GetCurrentDirectory(), "Docs", "Capturas", "luz26");
            Directory.CreateDirectory(dir);
            var views = Views();
            int n = 0;
            foreach (var variant in new[] { "actual", "sombra_corta", "lejos_sin_luz" })
            {
                var undo = Apply(variant);
                try
                {
                    foreach (var v in views)
                    {
                        HarnessCapture.Capture(Path.Combine(dir, $"{v.name}_{variant}.png"), v.pos, v.look, 1280, 720, 60f);
                        n++;
                    }
                }
                finally { undo(); }
            }
            return $"{n} capturas en Docs/Capturas/luz26 (la escena no se guardó)";
        }

        private static List<(string name, Vector3 pos, Vector3 look)> Views()
        {
            Vector3 t = MapBuilder.TowerOrigin();
            float r = TowerBuilder.InnerRadius;
            var list = new List<(string, Vector3, Vector3)>
            {
                ("plaza", t + new Vector3(14f, 3f, -14f), t + new Vector3(0f, 4f, 0f)),
                ("pradera", t + new Vector3(14f, 3f, -14f), t + new Vector3(44f, 1f, -44f)),
                ("torre_pb", t + new Vector3(r * 0.7f, 1.7f, -r * 0.3f), t + new Vector3(-r, 1.2f, r * 0.3f)),
                ("montana", t + new Vector3(0f, 12f, 0f), t + new Vector3(-90f, 18f, 60f)),
            };
            var lab = GameObject.Find(MapLab.RootName);
            if (lab != null) list.Add(("lab", lab.transform.TransformPoint(new Vector3(0f, 1.7f, -6f)), lab.transform.TransformPoint(new Vector3(0f, 1.2f, 2f))));
            var pine = GameObject.Find("Pine");
            if (pine != null) list.Add(("bosque", pine.transform.position + new Vector3(6f, 1.7f, -6f), pine.transform.position + Vector3.up * 2f));
            return list;
        }

        /// <summary>Aplica la variante y devuelve cómo deshacerla.</summary>
        private static System.Action Apply(string variant)
        {
            if (variant == "sombra_corta")
            {
                var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
                if (urp == null) return () => { };
                float before = urp.shadowDistance;
                urp.shadowDistance = ShortShadow;
                return () => urp.shadowDistance = before;
            }
            if (variant == "lejos_sin_luz")
            {
                Vector3 t = MapBuilder.TowerOrigin();
                var changed = new List<(MeshRenderer r, ShadowCastingMode cast, bool receive)>();
                foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                {
                    bool far = r.name.StartsWith("FarRange") || r.name.StartsWith("MountainPines")
                               || Vector3.Distance(r.bounds.center, t) > FarDistance && (r.name.StartsWith("Pine") || r.name.StartsWith("Bush") || r.name.StartsWith("Leaf"));
                    if (!far) continue;
                    changed.Add((r, r.shadowCastingMode, r.receiveShadows));
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
                float fogStart = RenderSettings.fogStartDistance;
                RenderSettings.fogStartDistance = NearFog;
                return () =>
                {
                    foreach (var c in changed) { c.r.shadowCastingMode = c.cast; c.r.receiveShadows = c.receive; }
                    RenderSettings.fogStartDistance = fogStart;
                };
            }
            return () => { };
        }
    }
}

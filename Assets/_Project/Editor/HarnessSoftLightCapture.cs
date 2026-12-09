using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// [Harness] sin-celshading (tanda 18): capturas de Pradera desde puntos fijos para comparar la luz con bandas (antes) y la luz
    /// suave (despues). Correrlo con <c>Run("antes")</c> sin el resto del patch y con <c>Run("despues")</c> despues de aplicarlo y de
    /// Map &gt; Apply Lighting. Salida: Docs/Capturas/sin_cel_&lt;vista&gt;_&lt;etiqueta&gt;.png.
    /// </summary>
    public static class HarnessSoftLightCapture
    {
        private const string ScenePath = "Assets/_Project/Scenes/Pradera.unity";

        public static string Run(string tag)
        {
            EditorSceneManager.OpenScene(ScenePath);
            string dir = Path.Combine(Directory.GetCurrentDirectory(), "Docs", "Capturas");
            Vector3 t = MapBuilder.TowerOrigin();
            float r = TowerBuilder.InnerRadius;
            Vector3 lake = new Vector3(ValleyShape.LakeCenter.x, ValleyShape.WaterLevel, ValleyShape.LakeCenter.y);
            var views = new (string name, Vector3 pos, Vector3 look)[]
            {
                ("plaza", t + new Vector3(14f, 3f, -14f), t + new Vector3(0f, 4f, 0f)),
                ("pradera", t + new Vector3(14f, 3f, -14f), t + new Vector3(44f, 1f, -44f)),
                ("torre_pb", t + new Vector3(r * 0.7f, 1.7f, -r * 0.3f), t + new Vector3(-r, 1.2f, r * 0.3f)),
                ("lago", lake + new Vector3(0f, 4f, -ValleyShape.LakeRadii.y * 1.5f), lake),
                ("montana", t + new Vector3(0f, 12f, 0f), t + new Vector3(-90f, 18f, 60f)),
            };
            int n = 0;
            foreach (var v in views)
            {
                string file = Path.Combine(dir, $"sin_cel_{v.name}_{tag}.png");
                HarnessCapture.Capture(file, v.pos, v.look, 1280, 720, 60f);
                Debug.Log($"[HarnessSoftLightCapture] {file}");
                n++;
            }
            return $"{n} capturas sin_cel_*_{tag}.png en Docs/Capturas";
        }
    }
}

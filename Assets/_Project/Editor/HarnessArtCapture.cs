using System.IO;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.World.Map;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Capturas de antes/despues del rework de arte (Docs/ARTE_REWORK_PLAN.md): 4 camaras fijas (plaza, torre planta baja,
    /// torre piso 1, lago), cada una con el detalle triplanar de Stylized.mat apagado y prendido. No guarda nada en el material.
    /// Uso en batch (sin -nographics): -executeMethod SpellSimulator.EditorTools.HarnessArtCapture.Run -quit
    /// </summary>
    public static class HarnessArtCapture
    {
        private const string ScenePath = "Assets/_Project/Scenes/Pradera.unity";
        private const string MaterialPath = "Assets/_Project/Materials/Stylized.mat";
        private const string Keyword = "_DETAIL_TRIPLANAR";

        public static void Run()
        {
            EditorSceneManager.OpenScene(ScenePath);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            string dir = Path.Combine(Directory.GetCurrentDirectory(), "Docs", "Capturas");
            bool wasOn = mat != null && mat.IsKeywordEnabled(Keyword);

            Vector3 t = MapBuilder.TowerOrigin();
            float r = TowerBuilder.InnerRadius;
            float fh = TowerBuilder.FloorHeight;
            Vector3 lake = new Vector3(ValleyShape.LakeCenter.x, ValleyShape.WaterLevel, ValleyShape.LakeCenter.y);
            var views = new (string name, Vector3 pos, Vector3 look)[]
            {
                ("plaza", t + new Vector3(14f, 3f, -14f), t + new Vector3(0f, 4f, 0f)),
                ("torre_pb", t + new Vector3(r * 0.7f, 1.7f, -r * 0.3f), t + new Vector3(-r, 1.2f, r * 0.3f)),
                ("torre_p1", t + new Vector3(r * 0.7f, fh + 1.7f, -r * 0.3f), t + new Vector3(-r, fh + 1.2f, r * 0.3f)),
                ("lago", lake + new Vector3(0f, 4f, -ValleyShape.LakeRadii.y * 1.5f), lake),
            };

            foreach (var v in views)
            {
                foreach (bool on in new[] { false, true })
                {
                    if (mat != null)
                    {
                        if (on) mat.EnableKeyword(Keyword); else mat.DisableKeyword(Keyword);
                    }
                    string file = Path.Combine(dir, $"arte_a1_{v.name}_{(on ? "despues" : "antes")}.png");
                    HarnessCapture.Capture(file, v.pos, v.look, 1280, 720, 60f);
                    Debug.Log($"[HarnessArtCapture] {file}");
                }
            }
            if (mat != null)
            {
                if (wasOn) mat.EnableKeyword(Keyword); else mat.DisableKeyword(Keyword);
            }
        }
    }
}

using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using SpellSimulator.World.Map;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// luz26c: Adaptive Probe Volumes en la Pradera. Un volumen local que cubre la zona jugable (torre, lab, casas, bosque; hasta la
    /// altura de la torre): las APV ponen más probes cerca de la geometría y menos en el aire, así que un solo volumen alcanza. La
    /// pradera abierta y las montañas quedan afuera y usan el ambiente del cielo, como hoy.
    /// <para>También pasa los dos RPAsset (PC y Mobile, de Damián) a APV por código: <c>m_LightProbeSystem = ProbeVolumes</c>, SH L1, y
    /// en Mobile el presupuesto de memoria bajo (512). Queda anotado en <c>Logs/tanda/luz26c.md</c>.</para>
    /// El bake lo hace «Generate Lighting» (PC1/PC2 con Unity): crea el Baking Set de la escena la primera vez.
    /// </summary>
    public static class ProbeVolumeSetup
    {
        public const string VolumeName = "APV_Valle";
        public static readonly string[] RenderPipelineAssets = { "Assets/Settings/PC_RPAsset.asset", "Assets/Settings/Mobile_RPAsset.asset" };
        /// <summary>Margen alrededor del radio jugable y alto mínimo/máximo del volumen, en metros.</summary>
        public const float Margin = 8f, MinHeight = 12f, MaxHeight = 60f;
        /// <summary>LightProbeSystem.ProbeVolumes y ProbeVolumeTextureMemoryBudget.MemoryBudgetLow (los setters de URP son internos).</summary>
        public const int ProbeVolumesSystem = 1, LowBudget = 512, ShL1 = 1, LegacyProbesSystem = 0;

        /// <summary>
        /// luzfix27 (Tamara, 2026-12-10): APV apagadas. El ambiente de adentro salía de probes encerradas entre paredes y la torre quedaba
        /// casi a oscuras (brillo medio 77 contra 122 con el cielo), y en WebGL (sin compute) se veía todo negro o blanco. Con false los
        /// RPAsset vuelven a las light probes de siempre, se borra el volumen y los shaders usan el SH del cielo, como antes de luz26c.
        /// </summary>
        public const bool Enabled = false;

        [MenuItem("SpellSimulator/Map/Preparar APV (luz26c)")]
        private static void Menu() => Debug.Log("[APV] " + Apply());

        /// <summary>Crea o ajusta el volumen y los RPAsset (o, con <see cref="Enabled"/> en false, los apaga). Idempotente.</summary>
        public static string Apply()
        {
            if (!Enabled)
            {
                var old = GameObject.Find(VolumeName);
                if (old != null) Object.DestroyImmediate(old);
                return "APV apagadas (luzfix27); RPAsset: " + ConfigureRenderPipelines();
            }
            string rp = ConfigureRenderPipelines();
            Bounds b = PlayableBounds();
            var go = GameObject.Find(VolumeName);
            if (go == null) go = new GameObject(VolumeName);
            go.transform.SetPositionAndRotation(b.center, Quaternion.identity);
            go.transform.localScale = Vector3.one;
            var volume = go.GetComponent<ProbeVolume>();
            if (volume == null) volume = go.AddComponent<ProbeVolume>();
            volume.mode = ProbeVolume.Mode.Local;
            volume.size = b.size;
            EditorUtility.SetDirty(volume);
            return $"volumen {b.size.x:0}×{b.size.y:0}×{b.size.z:0} m; RPAsset: {rp}";
        }

        /// <summary>Caja de la zona jugable: el radio jugable más un margen y, en alto, desde el suelo más bajo hasta lo más alto que hay adentro.</summary>
        public static Bounds PlayableBounds()
        {
            float half = ValleyShape.PlayableRadius + Margin;
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                Vector3 c = r.bounds.center;
                if (Mathf.Abs(c.x) > half || Mathf.Abs(c.z) > half || r.bounds.size.x > half) continue;   // el terreno entero no cuenta
                minY = Mathf.Min(minY, r.bounds.min.y);
                maxY = Mathf.Max(maxY, r.bounds.max.y);
            }
            if (minY > maxY) { minY = 0f; maxY = MinHeight; }
            return FitBounds(half, minY, maxY);
        }

        /// <summary>Lógica pura: caja centrada en el valle con el alto acotado a [MinHeight, MaxHeight] y 2 m de aire abajo y arriba.</summary>
        public static Bounds FitBounds(float halfWidth, float minY, float maxY)
        {
            float bottom = minY - 2f;
            float height = Mathf.Clamp(maxY + 2f - bottom, MinHeight, MaxHeight);
            return new Bounds(new Vector3(0f, bottom + height * 0.5f, 0f), new Vector3(halfWidth * 2f, height, halfWidth * 2f));
        }

        private static string ConfigureRenderPipelines()
        {
            int changed = 0, found = 0;
            foreach (var path in RenderPipelineAssets)
            {
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (asset == null) continue;
                found++;
                var so = new SerializedObject(asset);
                bool mobile = path.Contains("Mobile");
                if (!Enabled)
                {
                    changed += Set(so, "m_LightProbeSystem", LegacyProbesSystem);
                    if (so.ApplyModifiedPropertiesWithoutUndo()) EditorUtility.SetDirty(asset);
                    continue;
                }
                changed += Set(so, "m_LightProbeSystem", ProbeVolumesSystem);
                changed += Set(so, "m_ProbeVolumeSHBands", ShL1);
                if (mobile) changed += Set(so, "m_ProbeVolumeMemoryBudget", LowBudget);
                if (so.ApplyModifiedPropertiesWithoutUndo()) EditorUtility.SetDirty(asset);
            }
            return $"{found} encontrados, {changed} valores cambiados ({(Enabled ? "APV, SH L1, Mobile memoria baja" : "light probes de siempre")})";
        }

        /// <summary>True si algún RPAsset del proyecto sigue con el sistema de APV.</summary>
        public static bool AnyPipelineUsesApv()
        {
            foreach (var path in RenderPipelineAssets)
            {
                var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (asset == null) continue;
                var p = new SerializedObject(asset).FindProperty("m_LightProbeSystem");
                if (p != null && p.intValue == ProbeVolumesSystem) return true;
            }
            return false;
        }

        private static int Set(SerializedObject so, string name, int value)
        {
            var p = so.FindProperty(name);
            if (p == null || p.intValue == value) return 0;
            p.intValue = value;
            return 1;
        }
    }
}

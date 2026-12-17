using UnityEditor;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Auditoría de diseño #7 y M3 (2026-12-17, aprobadas por Tamara): los materiales del mapa que no pueden pasar a color de vértice
    /// sobre Stylized.mat porque llevan textura o se tiñen/encienden en runtime por MaterialPropertyBlock (_BaseColor, _EmissionColor)
    /// dejan URP Lit (PBR completo: especular GGX, reflejos del entorno) y pasan a URP Simple Lit (Lambert + especular opcional,
    /// sin reflejos). Se cambia el shader del MISMO asset: el GUID no cambia y las referencias de escenas y prefabs siguen.
    /// El papel de los lienzos (Canvas.mat) queda mate: la textura de tinta (RenderTexture de DrawingCanvas, _BaseMap) se ve igual
    /// y sin el brillo blanco que la tapaba en ángulo. Idempotente; lo corre <see cref="MapBuilder.Build"/> (PC1) o el menú.
    /// </summary>
    public static class SimpleLitMaterials
    {
        public const string ShaderName = "Universal Render Pipeline/Simple Lit";
        public const string CanvasPath = "Assets/_Project/Materials/Canvas.mat";
        public const string InkIndicatorPath = "Assets/_Project/Materials/InkIndicator.mat";

        /// <summary>Materiales que pasan a Simple Lit y si conservan un brillo especular (Blinn-Phong) en vez de quedar mates.</summary>
        private static readonly (string path, bool specular)[] Targets =
        {
            (CanvasPath, false),                                        // #7: papel de los lienzos (DrawingCanvas pone la tinta en _BaseMap)
            (InkIndicatorPath, false),                                  // M3: ventanita de tinta de las plumas (PhysicalTool tiñe _BaseColor)
            ("Assets/_Project/Materials/PortalGlyph.mat", true),       // M3: grabados dorados de los portales (PortalVisuals sube _EmissionColor)
            ("Assets/_Project/Materials/RuneGlowGold.mat", false),     // M3: brillo de la runa de oro (emisivo)
            ("Assets/_Project/Materials/InkwellGlow.mat", false),      // M3: aro que brilla de los tinteros (emisivo)
        };

        [MenuItem("SpellSimulator/Map/Materiales a Simple Lit (auditoría #7 y M3)")]
        public static void ApplyFromMenu() => Debug.Log("[SimpleLit] " + ApplyAll());

        /// <summary>Pasa los materiales de <see cref="Targets"/> que sigan en URP Lit. Devuelve un resumen para el log.</summary>
        public static string ApplyAll()
        {
            int changed = 0, missing = 0;
            foreach (var (path, specular) in Targets)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { missing++; continue; }
                if (Convert(m, specular)) changed++;
            }
            if (changed > 0) AssetDatabase.SaveAssets();
            return $"{changed} materiales pasados a Simple Lit ({Targets.Length - changed - missing} ya estaban, {missing} sin crear todavía)";
        }

        /// <summary>Crea un material Simple Lit liso (lo usan los builders cuando el asset todavía no existe).</summary>
        public static Material Create(string path, string name, Color baseColor, Color? emission = null, bool specular = false, float smoothness = 0.5f)
        {
            var shader = Shader.Find(ShaderName);
            var m = new Material(shader != null ? shader : Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            m.SetColor("_BaseColor", baseColor);
            if (emission.HasValue) m.SetColor("_EmissionColor", emission.Value);
            Setup(m, emission.HasValue, specular, smoothness, SimpleLitRules.SpecularColor(baseColor, specular ? 0.6f : 0f));
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        /// <summary>
        /// Cambia el shader de <paramref name="m"/> a Simple Lit conservando color, textura, cara (Cull), emisión y sombras.
        /// False si ya era Simple Lit (o si el shader no está).
        /// </summary>
        public static bool Convert(Material m, bool specular)
        {
            if (m.shader != null && m.shader.name == ShaderName) return false;
            var shader = Shader.Find(ShaderName);
            if (shader == null) { Debug.LogWarning("[SimpleLit] no se encontró " + ShaderName); return false; }

            Color baseColor = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
            Texture baseMap = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
            Vector2 baseScale = m.HasProperty("_BaseMap") ? m.GetTextureScale("_BaseMap") : Vector2.one;
            Vector2 baseOffset = m.HasProperty("_BaseMap") ? m.GetTextureOffset("_BaseMap") : Vector2.zero;
            float cull = m.HasProperty("_Cull") ? m.GetFloat("_Cull") : 2f;
            float receive = m.HasProperty("_ReceiveShadows") ? m.GetFloat("_ReceiveShadows") : 1f;
            bool emission = m.IsKeywordEnabled("_EMISSION");
            Color emissionColor = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
            float smoothness = m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness") : 0.5f;
            float metallic = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
            int queue = m.renderQueue;
            var gi = m.globalIlluminationFlags;

            m.shader = shader;
            m.shaderKeywords = System.Array.Empty<string>();   // fuera las del Lit (_SPECULARHIGHLIGHTS_OFF, etc.)
            m.SetColor("_BaseColor", baseColor);
            m.SetColor("_Color", baseColor);
            m.SetTexture("_BaseMap", baseMap);
            m.SetTextureScale("_BaseMap", baseScale);
            m.SetTextureOffset("_BaseMap", baseOffset);
            m.SetFloat("_Cull", cull);
            m.SetFloat("_ReceiveShadows", receive);
            if (emission) m.SetColor("_EmissionColor", emissionColor);
            Setup(m, emission, specular, smoothness, SimpleLitRules.SpecularColor(baseColor, metallic));
            m.renderQueue = queue;
            m.globalIlluminationFlags = gi;
            EditorUtility.SetDirty(m);
            return true;
        }

        private static void Setup(Material m, bool emission, bool specular, float smoothness, Color specColor)
        {
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_AlphaClip", 0f);
            m.SetFloat("_SpecularHighlights", specular ? 1f : 0f);
            m.SetFloat("_SmoothnessSource", 0f);
            m.SetFloat("_Smoothness", smoothness);
            specColor.a = smoothness;
            m.SetColor("_SpecColor", specColor);
            bool receive = m.GetFloat("_ReceiveShadows") >= 0.5f;
            foreach (string k in SimpleLitRules.Managed)
            {
                if (SimpleLitRules.KeywordOn(k, emission, specular, receive)) m.EnableKeyword(k);
                else m.DisableKeyword(k);
            }
            if (emission) m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
    }
}

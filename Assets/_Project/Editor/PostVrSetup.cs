using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using SpellSimulator.Rendering;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// post-vr19: deja el Mobile_Renderer (Quest y WebGL) con lo que pide el post-proceso del visor, sin tocar assets a mano.
    /// Idempotente: se puede correr de nuevo.
    /// <list type="bullet">
    /// <item>SSAO «SSAO VR»: profundidad sola (sin prepase de normales), media resolución, 4 muestras, Kawase, después de los opacos;
    /// intensidad, radio y caída de PC_Renderer. Queda activa en el asset (si no, URP la saca del build) y la apaga o prende
    /// <see cref="VrPostProcess"/> por nivel; en WebGL la apaga siempre.</item>
    /// <item>Bloom adaptativo: la misma feature y el mismo PcAdaptiveBloom que PC_Renderer (mismo rango y adaptación).</item>
    /// <item>Sombras de Mobile_RPAsset: bias 1/1 → 0,5/0,5 (el de URP para móvil borraba la sombra de contacto de lo fino).</item>
    /// </list>
    /// Correr con Unity MCP: <c>PostVrSetup.Apply()</c>, o el menú.
    /// </summary>
    public static class PostVrSetup
    {
        public const string MobileRendererPath = "Assets/Settings/Mobile_Renderer.asset";
        public const string PcRendererPath = "Assets/Settings/PC_Renderer.asset";
        public const string MobileAssetPath = "Assets/Settings/Mobile_RPAsset.asset";
        public const float MobileDepthBias = 0.5f;
        public const float MobileNormalBias = 0.5f;

        // Valores serializados de ScreenSpaceAmbientOcclusionSettings (los enums son internos de URP).
        private const int AoMethodInterleavedGradient = 1;
        private const int SourceDepth = 0;
        private const int NormalsLow = 0;
        private const int SamplesLow = 2;
        private const int BlurLow = 2;

        [MenuItem("SpellSimulator/Visuales PC/Post VR: AO, bloom adaptativo y sombras (post-vr19)", false, 21)]
        private static void Menu() => Debug.Log("[PostVrSetup] " + Apply());

        public static string Apply()
        {
            var mobile = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(MobileRendererPath);
            var pc = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(PcRendererPath);
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(MobileAssetPath);
            if (mobile == null || pc == null || asset == null) return "Faltan Mobile_Renderer, PC_Renderer o Mobile_RPAsset.";

            string ao = SetupAmbientOcclusion(mobile, Find<ScreenSpaceAmbientOcclusion>(pc, null));
            string bloom = SetupAdaptiveBloom(mobile, Find<AdaptiveBloomRendererFeature>(pc, null));

            asset.shadowDepthBias = MobileDepthBias;
            asset.shadowNormalBias = MobileNormalBias;
            EditorUtility.SetDirty(asset);

            mobile.SetDirty();
            EditorUtility.SetDirty(mobile);
            AssetDatabase.SaveAssets();
            return $"{ao}; {bloom}; sombras de Mobile_RPAsset con bias {MobileDepthBias}/{MobileNormalBias}.";
        }

        private static string SetupAmbientOcclusion(UniversalRendererData mobile, ScreenSpaceAmbientOcclusion pcAo)
        {
            var ao = Find<ScreenSpaceAmbientOcclusion>(mobile, VrPostProcess.AmbientOcclusionFeatureName);
            bool created = ao == null;
            if (created) ao = AddFeature<ScreenSpaceAmbientOcclusion>(mobile, VrPostProcess.AmbientOcclusionFeatureName);

            var so = new SerializedObject(ao);
            SetInt(so, "m_Settings.AOMethod", AoMethodInterleavedGradient);
            SetBool(so, "m_Settings.Downsample", true);
            SetBool(so, "m_Settings.AfterOpaque", true);   // StylizedLit no lee la textura de AO: se compone sobre los opacos
            SetInt(so, "m_Settings.Source", SourceDepth);
            SetInt(so, "m_Settings.NormalSamples", NormalsLow);
            SetInt(so, "m_Settings.Samples", SamplesLow);
            SetInt(so, "m_Settings.BlurQuality", BlurLow);
            SetInt(so, "m_Settings.SampleCount", -1);
            if (pcAo != null)
            {
                var pcSo = new SerializedObject(pcAo);
                SetFloat(so, "m_Settings.Intensity", pcSo.FindProperty("m_Settings.Intensity").floatValue);
                SetFloat(so, "m_Settings.Radius", pcSo.FindProperty("m_Settings.Radius").floatValue);
                SetFloat(so, "m_Settings.Falloff", pcSo.FindProperty("m_Settings.Falloff").floatValue);
                SetFloat(so, "m_Settings.DirectLightingStrength", pcSo.FindProperty("m_Settings.DirectLightingStrength").floatValue);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            ao.SetActive(true);
            EditorUtility.SetDirty(ao);
            return created ? "SSAO VR agregada" : "SSAO VR actualizada";
        }

        private static string SetupAdaptiveBloom(UniversalRendererData mobile, AdaptiveBloomRendererFeature pcBloom)
        {
            if (pcBloom == null) return "PC_Renderer sin bloom adaptativo: no se copió";
            var bloom = Find<AdaptiveBloomRendererFeature>(mobile, null);
            bool created = bloom == null;
            if (created) bloom = AddFeature<AdaptiveBloomRendererFeature>(mobile, "Adaptive Bloom");

            var from = new SerializedObject(pcBloom);
            var so = new SerializedObject(bloom);
            so.FindProperty("shader").objectReferenceValue = from.FindProperty("shader").objectReferenceValue;
            so.FindProperty("settings").objectReferenceValue = from.FindProperty("settings").objectReferenceValue;
            so.ApplyModifiedPropertiesWithoutUndo();
            bloom.SetActive(true);
            EditorUtility.SetDirty(bloom);
            return created ? "bloom adaptativo agregado" : "bloom adaptativo actualizado";
        }

        private static T Find<T>(ScriptableRendererData data, string name) where T : ScriptableRendererFeature
        {
            foreach (var feature in data.rendererFeatures)
                if (feature is T typed && (name == null || feature.name == name)) return typed;
            return null;
        }

        /// <summary>Lo mismo que hace el inspector de URP al agregar una feature: sub-asset, lista y mapa de ids locales.</summary>
        private static T AddFeature<T>(UniversalRendererData data, string name) where T : ScriptableRendererFeature
        {
            var feature = ScriptableObject.CreateInstance<T>();
            feature.name = name;
            AssetDatabase.AddObjectToAsset(feature, data);
            AssetDatabase.SaveAssets();
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

            var so = new SerializedObject(data);
            var list = so.FindProperty("m_RendererFeatures");
            var map = so.FindProperty("m_RendererFeatureMap");
            int index = list.arraySize;
            list.arraySize = index + 1;
            list.GetArrayElementAtIndex(index).objectReferenceValue = feature;
            map.arraySize = index + 1;
            map.GetArrayElementAtIndex(index).longValue = localId;
            so.ApplyModifiedPropertiesWithoutUndo();
            return feature;
        }

        private static void SetInt(SerializedObject so, string path, int value) => so.FindProperty(path).intValue = value;
        private static void SetBool(SerializedObject so, string path, bool value) => so.FindProperty(path).boolValue = value;
        private static void SetFloat(SerializedObject so, string path, float value) => so.FindProperty(path).floatValue = value;
    }
}

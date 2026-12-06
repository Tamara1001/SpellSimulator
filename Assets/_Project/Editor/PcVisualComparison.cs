using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using SpellSimulator.Rendering;

namespace SpellSimulator.EditorTools
{
    /// <summary>Compara el perfil de Git con el Volume editado en Pradera durante Play.</summary>
    [InitializeOnLoad]
    public static class PcVisualComparison
    {
        private const string BaseMenu = "SpellSimulator/Visuales PC/Base (Git)";
        private const string ProposalMenu = "SpellSimulator/Visuales PC/Propuesta PC";
        internal const string RendererPath = "Assets/Settings/PC_Renderer.asset";
        private const string BaselinePath = "Assets/_Project/Editor/PcVisualBaseline.asset";
        private const string AfterOpaquePath = "m_Settings.AfterOpaque";
        private const string DownsamplePath = "m_Settings.Downsample";
        private const string SamplesPath = "m_Settings.Samples";
        private const string FalloffPath = "m_Settings.Falloff";
        private static readonly (bool afterOpaque, bool downsample, int samples, float falloff) BaselineOcclusion =
            (false, false, 1, 100f);

        private static ScreenSpaceAmbientOcclusion overriddenFeature;
        private static Volume sceneVolume;
        private static VolumeProfile originalInstance;
        private static (bool afterOpaque, bool downsample, int samples, float falloff) originalOcclusion;
        private static bool showingProposal = true;

        internal static bool ShowingProposal => showingProposal;

        static PcVisualComparison()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingPlayMode) Restore();
            };
            AssemblyReloadEvents.beforeAssemblyReload += Restore;
        }

        [MenuItem(BaseMenu, false, 0)]
        private static void ShowBase() => SetProposal(false);

        [MenuItem(ProposalMenu, false, 1)]
        private static void ShowProposal() => SetProposal(true);

        [MenuItem(BaseMenu, true)]
        private static bool ValidateBase() => ValidateMode(BaseMenu, !showingProposal);

        [MenuItem(ProposalMenu, true)]
        private static bool ValidateProposal() => ValidateMode(ProposalMenu, showingProposal);

        internal static bool SetProposal(bool proposal)
        {
            if (!EditorApplication.isPlaying) return false;
            var volume = FindSceneVolume();
            var baseline = AssetDatabase.LoadAssetAtPath<VolumeProfile>(BaselinePath);
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            var feature = renderer != null ? renderer.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault() : null;
            if (volume == null || baseline == null || feature == null) return false;

            if (sceneVolume != volume)
            {
                RestoreVolume();
                sceneVolume = volume;
                originalInstance = volume.HasInstantiatedProfile() ? volume.profile : null;
            }

            using var serialized = new SerializedObject(feature);
            if (overriddenFeature == null)
            {
                overriddenFeature = feature;
                originalOcclusion = (
                    serialized.FindProperty(AfterOpaquePath).boolValue,
                    serialized.FindProperty(DownsamplePath).boolValue,
                    serialized.FindProperty(SamplesPath).intValue,
                    serialized.FindProperty(FalloffPath).floatValue);
            }

            ApplyOcclusion(serialized, proposal ? originalOcclusion : BaselineOcclusion);
            volume.profile = proposal ? originalInstance : baseline;
            PcVisuals.SetProposal(proposal);
            showingProposal = proposal;
            EditorApplication.QueuePlayerLoopUpdate();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            return true;
        }

        private static Volume FindSceneVolume() => GameObject.Find("PostProcess")?.GetComponent<Volume>();

        private static bool ValidateMode(string menu, bool selected)
        {
            Menu.SetChecked(menu, selected);
            return EditorApplication.isPlaying && !SpellSimulator.Player.PlatformDetector.IsVR && FindSceneVolume() != null;
        }

        private static void ApplyOcclusion(SerializedObject serialized,
            (bool afterOpaque, bool downsample, int samples, float falloff) settings)
        {
            var feature = serialized.targetObject;
            bool wasDirty = EditorUtility.IsDirty(feature);
            serialized.FindProperty(AfterOpaquePath).boolValue = settings.afterOpaque;
            serialized.FindProperty(DownsamplePath).boolValue = settings.downsample;
            serialized.FindProperty(SamplesPath).intValue = settings.samples;
            serialized.FindProperty(FalloffPath).floatValue = settings.falloff;
            if (serialized.ApplyModifiedPropertiesWithoutUndo() && !wasDirty)
                EditorUtility.ClearDirty(feature);
        }

        private static void RestoreVolume()
        {
            if (sceneVolume != null)
                sceneVolume.profile = originalInstance;
            sceneVolume = null;
            originalInstance = null;
        }

        private static void Restore()
        {
            RestoreVolume();
            if (overriddenFeature != null)
            {
                using var serialized = new SerializedObject(overriddenFeature);
                ApplyOcclusion(serialized, originalOcclusion);
            }
            overriddenFeature = null;
            PcVisuals.SetProposal(true);
            showingProposal = true;
        }
    }
}

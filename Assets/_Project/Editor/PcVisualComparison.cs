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
        private const string RendererPath = "Assets/Settings/PC_Renderer.asset";
        private const string BaselinePath = "Assets/_Project/Editor/PcVisualBaseline.asset";
        private const string AfterOpaquePath = "m_Settings.AfterOpaque";
        private const string DownsamplePath = "m_Settings.Downsample";

        private static ScreenSpaceAmbientOcclusion overriddenFeature;
        private static Volume sceneVolume;
        private static VolumeProfile originalInstance;
        private static bool originalAfterOpaque;
        private static bool originalDownsample;
        private static bool showingProposal = true;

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
            var visuals = Object.FindFirstObjectByType<PcVisuals>();
            var volume = FindSceneVolume();
            var baseline = AssetDatabase.LoadAssetAtPath<VolumeProfile>(BaselinePath);
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            var feature = renderer != null ? renderer.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault() : null;
            if (visuals == null || volume == null || baseline == null || feature == null) return false;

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
                originalAfterOpaque = serialized.FindProperty(AfterOpaquePath).boolValue;
                originalDownsample = serialized.FindProperty(DownsamplePath).boolValue;
            }

            ApplyOcclusion(serialized, proposal && originalAfterOpaque, proposal && originalDownsample);
            volume.profile = proposal ? originalInstance : baseline;
            visuals.SetProposal(proposal);
            showingProposal = proposal;
            EditorApplication.QueuePlayerLoopUpdate();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            return true;
        }

        private static Volume FindSceneVolume() => GameObject.Find("PostProcess")?.GetComponent<Volume>();

        private static bool ValidateMode(string menu, bool selected)
        {
            Menu.SetChecked(menu, selected);
            return EditorApplication.isPlaying && Object.FindFirstObjectByType<PcVisuals>() != null && FindSceneVolume() != null;
        }

        private static void ApplyOcclusion(SerializedObject serialized, bool afterOpaque, bool downsample)
        {
            var feature = serialized.targetObject;
            bool wasDirty = EditorUtility.IsDirty(feature);
            serialized.FindProperty(AfterOpaquePath).boolValue = afterOpaque;
            serialized.FindProperty(DownsamplePath).boolValue = downsample;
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
                ApplyOcclusion(serialized, originalAfterOpaque, originalDownsample);
            }
            overriddenFeature = null;
            showingProposal = true;
        }
    }
}

using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using SpellSimulator.Rendering;

namespace SpellSimulator.EditorTools
{
    /// <summary>Compara el perfil base y la propuesta de PC durante Play sin guardar los ajustes temporales.</summary>
    [InitializeOnLoad]
    public static class PcVisualComparison
    {
        private const string BaseMenu = "SpellSimulator/Visuales PC/Base (Git)";
        private const string ProposalMenu = "SpellSimulator/Visuales PC/Propuesta PC";
        private const string RendererPath = "Assets/Settings/PC_Renderer.asset";
        private const string AfterOpaquePath = "m_Settings.AfterOpaque";

        private static ScreenSpaceAmbientOcclusion overriddenFeature;
        private static bool originalAfterOpaque;
        private static bool showingProposal = true;

        static PcVisualComparison()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingPlayMode) RestoreAmbientOcclusion();
            };
            AssemblyReloadEvents.beforeAssemblyReload += RestoreAmbientOcclusion;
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
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            var feature = renderer != null ? renderer.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault() : null;
            if (visuals == null || feature == null) return false;

            var serialized = new SerializedObject(feature);
            var afterOpaque = serialized.FindProperty(AfterOpaquePath);
            if (afterOpaque == null) return false;
            if (overriddenFeature == null)
            {
                overriddenFeature = feature;
                originalAfterOpaque = afterOpaque.boolValue;
            }

            afterOpaque.boolValue = proposal;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            visuals.SetProposal(proposal);
            showingProposal = proposal;
            EditorApplication.QueuePlayerLoopUpdate();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            return true;
        }

        private static bool ValidateMode(string menu, bool selected)
        {
            Menu.SetChecked(menu, selected);
            return EditorApplication.isPlaying && Object.FindFirstObjectByType<PcVisuals>() != null;
        }

        private static void RestoreAmbientOcclusion()
        {
            if (overriddenFeature != null)
            {
                var serialized = new SerializedObject(overriddenFeature);
                var afterOpaque = serialized.FindProperty(AfterOpaquePath);
                if (afterOpaque != null)
                {
                    afterOpaque.boolValue = originalAfterOpaque;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            overriddenFeature = null;
            showingProposal = true;
        }
    }
}

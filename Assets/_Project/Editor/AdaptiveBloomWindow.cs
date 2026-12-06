using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using SpellSimulator.Player;
using SpellSimulator.Rendering;
using static SpellSimulator.Rendering.AdaptiveBloomMath;

namespace SpellSimulator.EditorTools
{
    /// <summary>Permite editar el bloom adaptativo de PC y observar el umbral que aplica en Play.</summary>
    public sealed class AdaptiveBloomWindow : EditorWindow
    {
        private static readonly string[] PropertyNames =
        {
            "adaptationEnabled",
            "darkThreshold", "indoorThreshold", "brightThreshold",
            "darkBoundary", "brightBoundary", "hysteresis", "highlightWeight", "centerWeight",
            "minDuration", "maxDuration", "secondsForMaxDuration", "brightMemorySeconds"
        };

        private AdaptiveBloomSettings profile;
        private SerializedObject settings;
        private Vector2 scroll;

        [MenuItem("SpellSimulator/Visuales PC/Bloom adaptativo", false, 20)]
        private static void Open()
        {
            var window = GetWindow<AdaptiveBloomWindow>("Bloom adaptativo PC");
            window.minSize = new Vector2(340f, 270f);
        }

        private void OnDisable()
        {
            settings?.Dispose();
            settings = null;
        }

        private void OnInspectorUpdate()
        {
            if (EditorApplication.isPlaying) Repaint();
        }

        private void OnGUI()
        {
            if (settings == null || profile == null)
            {
                settings?.Dispose();
                profile = FindProfile();
                settings = profile != null ? new SerializedObject(profile) : null;
            }

            if (settings == null)
            {
                EditorGUILayout.HelpBox("El renderer de PC no tiene asignado un perfil de bloom adaptativo.", MessageType.Warning);
                return;
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            DrawReadings();

            settings.UpdateIfRequiredOrScript();
            float previousWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = Mathf.Min(206f, position.width * 0.56f);
            foreach (string name in PropertyNames)
            {
                using var property = settings.FindProperty(name);
                EditorGUILayout.PropertyField(property);
            }
            EditorGUIUtility.labelWidth = previousWidth;
            if (settings.ApplyModifiedProperties()) EditorApplication.QueuePlayerLoopUpdate();

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Los tiempos se aplican al iniciar la próxima transición. Con ambas duraciones en 0, el umbral cambia de inmediato.", MessageType.Info);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Guardar ajustes"))
                    AssetDatabase.SaveAssetIfDirty(profile);
                if (GUILayout.Button("Ver en el Inspector"))
                    Selection.activeObject = profile;
            }
            EditorGUILayout.EndScrollView();
        }

        private static AdaptiveBloomSettings FindProfile()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(PcVisualComparison.RendererPath);
            if (renderer == null) return null;
            foreach (var rendererFeature in renderer.rendererFeatures)
                if (rendererFeature is AdaptiveBloomRendererFeature bloom) return bloom.Settings;
            return null;
        }

        private void DrawReadings()
        {
            EditorGUILayout.LabelField("Lecturas en vivo", EditorStyles.boldLabel);
            if (!EditorApplication.isPlaying)
                EditorGUILayout.LabelField("Entrá en Play para ver la medición.");
            else if (PlatformDetector.IsVR)
                EditorGUILayout.LabelField("El ajuste está disponible en PC.");
            else if (!PcVisualComparison.ShowingProposal)
                EditorGUILayout.LabelField("Activá Propuesta PC para medir y aplicar el ajuste.");
            else if (!profile.Enabled)
                EditorGUILayout.LabelField("Adaptación desactivada.");
            else if (Camera.main is { } camera && camera.TryGetComponent<AdaptiveBloom>(out var adaptive) && adaptive.IsApplying)
            {
                EditorGUILayout.LabelField("Luminosidad medida", adaptive.Luminance.ToString("F3"));
                EditorGUILayout.LabelField("Nivel medido", LevelName(adaptive.MeasuredLevel));
                EditorGUILayout.LabelField("Nivel objetivo", LevelName(adaptive.TargetLevel));
                EditorGUILayout.LabelField("Umbral aplicado", adaptive.AppliedThreshold.ToString("F3"));
                EditorGUILayout.LabelField("Umbral objetivo", adaptive.TargetThreshold.ToString("F3"));
                EditorGUILayout.LabelField("Tiempo en el nivel", $"{adaptive.SecondsAtLevel:F2} s");
                EditorGUILayout.LabelField("Transición restante", $"{adaptive.TransitionRemaining:F2} s");
            }
            else
                EditorGUILayout.LabelField("Esperando una medición de la cámara de juego.");

            EditorGUILayout.Space();
        }

        private static string LevelName(LightLevel level) => level switch
        {
            LightLevel.Dark => "Oscuro",
            LightLevel.Bright => "Claro",
            _ => "Luz media"
        };
    }
}

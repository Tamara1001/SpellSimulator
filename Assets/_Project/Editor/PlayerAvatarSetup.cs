using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Player;

namespace SpellSimulator.EditorTools
{
    /// <summary>Vincula el FBX del avatar de cuerpo completo al prefab del jugador.</summary>
    public static class PlayerAvatarSetup
    {
        private const string ModelPath = "Assets/_Project/Art/Avatars/GenericAvatar.fbx";
        private const string PrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";

        [MenuItem("SpellSimulator/Player/Vincular avatar local")]
        public static void Configure()
        {
            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter;
            if (importer == null) throw new InvalidOperationException("Falta el FBX " + ModelPath);
            if (importer.optimizeGameObjects || !importer.preserveHierarchy || !importer.importBlendShapes)
            {
                importer.optimizeGameObjects = false;
                importer.preserveHierarchy = true;
                importer.importBlendShapes = true;
                importer.SaveAndReimport();
            }

            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var names = new HashSet<string>();
            foreach (Transform child in model.GetComponentsInChildren<Transform>(true))
                names.Add(PlayerAvatar.RigNodeName(child.name));
            foreach (string required in new[] { "Root", "Pelvis", "Chest", "Head", "HeadAnchor", "HairMount",
                         "Thigh_L", "Shin_L", "Foot_L", "Sole_L", "Thigh_R", "Shin_R", "Foot_R", "Sole_R",
                         "UpperArm_L", "Forearm_L", "Hand_L", "UpperArm_R", "Forearm_R", "Hand_R" })
                if (!names.Contains(required))
                    throw new InvalidOperationException("Falta el nodo " + required + " en " + ModelPath + ". Nodos: " + string.Join(", ", names));

            EnsureLayer(PlayerAvatar.VisualLayer);
            EnsureLayer(VrArmsRig.FirstPersonLayer);
            GameObject player = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var avatar = player.GetComponent<PlayerAvatar>();
                if (avatar == null) avatar = player.AddComponent<PlayerAvatar>();
                var data = new SerializedObject(avatar);
                var asset = data.FindProperty("modelAsset");
                asset.objectReferenceValue = model;
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(player, PrefabPath, out bool saved);
                if (!saved) throw new InvalidOperationException("Unity no pudo guardar " + PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[PlayerAvatar] Cuerpo vinculado al prefab Player.");
        }

        private const string HiddenInPlay = "SpellSimulator.FirstPersonArms.SceneFilter";
        private const string PreviouslyVisible = "SpellSimulator.FirstPersonArms.WasVisible";

        [InitializeOnLoadMethod]
        private static void RegisterSceneFilter() => EditorApplication.playModeStateChanged += FilterSceneView;

        private static void FilterSceneView(PlayModeStateChange state)
        {
            int layer = LayerMask.NameToLayer(VrArmsRig.FirstPersonLayer);
            if (layer < 0) return;
            int bit = 1 << layer;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                SessionState.SetBool(HiddenInPlay, true);
                SessionState.SetBool(PreviouslyVisible, (Tools.visibleLayers & bit) != 0);
                Tools.visibleLayers &= ~bit;
            }
            else if (state == PlayModeStateChange.ExitingPlayMode && SessionState.GetBool(HiddenInPlay, false))
            {
                if (SessionState.GetBool(PreviouslyVisible, false)) Tools.visibleLayers |= bit;
                SessionState.EraseBool(HiddenInPlay);
                SessionState.EraseBool(PreviouslyVisible);
            }
        }

        private static void EnsureLayer(string name)
        {
            if (LayerMask.NameToLayer(name) >= 0) return;
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tags.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                var layer = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(layer.stringValue)) continue;
                layer.stringValue = name;
                tags.ApplyModifiedPropertiesWithoutUndo();
                return;
            }
            throw new InvalidOperationException("Falta una capa libre para " + name);
        }
    }
}

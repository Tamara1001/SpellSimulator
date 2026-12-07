using System;
using System.Collections.Generic;
using System.IO;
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
        private const string AvatarArt = "Assets/_Project/Art/Avatars";
        private const string AvatarResources = "Assets/_Project/Resources/Avatar";

        [MenuItem("SpellSimulator/Player/Preparar catálogo de personaje")]
        public static void ConfigureCatalog()
        {
            string[] sources = Directory.GetFiles(AvatarArt, "Pelo*.fbx");
            Array.Sort(sources, (a, b) => EditorUtility.NaturalCompare(Path.GetFileName(a), Path.GetFileName(b)));
            var hair = new List<GameObject>(sources.Length);
            foreach (string source in sources)
            {
                string path = source.Replace('\\', '/');
                if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
                    throw new InvalidOperationException("Faltan los ajustes de importación de " + path);
                if (importer.globalScale != 1f || !importer.useFileScale || importer.bakeAxisConversion
                    || importer.importAnimation || importer.importCameras || importer.importLights
                    || importer.materialImportMode != ModelImporterMaterialImportMode.None)
                {
                    // HairMount ya orienta los ejes del FBX. La malla se conserva en los ejes del exportador.
                    importer.globalScale = 1f;
                    importer.useFileScale = true;
                    importer.bakeAxisConversion = false;
                    importer.importAnimation = false;
                    importer.importCameras = false;
                    importer.importLights = false;
                    importer.materialImportMode = ModelImporterMaterialImportMode.None;
                    importer.SaveAndReimport();
                }
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model == null) throw new InvalidOperationException("Unity no pudo importar " + path);
                hair.Add(model);
            }

            string[] faceFiles = Directory.GetFiles(AvatarArt, "Face*.png");
            Array.Sort(faceFiles, (a, b) => EditorUtility.NaturalCompare(Path.GetFileName(a), Path.GetFileName(b)));
            var faces = new List<Texture2D>(faceFiles.Length);
            foreach (string file in faceFiles)
            {
                string path = file.Replace('\\', '/');
                if (AssetImporter.GetAtPath(path) is TextureImporter texture && !texture.alphaIsTransparency)
                {
                    texture.alphaIsTransparency = true;
                    texture.SaveAndReimport();
                }
                var face = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (face == null) throw new InvalidOperationException("Unity no pudo importar " + path);
                faces.Add(face);
            }

            if (!AssetDatabase.IsValidFolder(AvatarResources))
                AssetDatabase.CreateFolder("Assets/_Project/Resources", "Avatar");
            string catalogPath = AvatarResources + "/Catalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<AvatarCatalog>(catalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<AvatarCatalog>();
                AssetDatabase.CreateAsset(catalog, catalogPath);
            }
            var data = new SerializedObject(catalog);
            SetReferences(data.FindProperty("hair"), hair);
            SetReferences(data.FindProperty("faces"), faces);
            data.FindProperty("hairMaterial").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Material>(AvatarArt + "/Masculine_Leather.mat");
            data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log($"[PlayerAvatar] Catálogo de personaje: {hair.Count} peinados y {faces.Count} caras.");
        }

        private static void SetReferences<T>(SerializedProperty property, List<T> assets) where T : UnityEngine.Object
        {
            property.arraySize = assets.Count;
            for (int i = 0; i < assets.Count; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = assets[i];
        }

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
            foreach (string required in new[] { "Root", "Pelvis", "Spine", "Chest", "Head", "HeadAnchor", "HairMount",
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

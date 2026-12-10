using System;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Reactions;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// Ajustes de física de la fase B de optimización (Docs/handoff_pc2/OPTIMIZACION_2026-12-08.md, auditoría `fisica.md`), aplicados por
    /// script y no a mano en los .asset:
    /// <list type="bullet">
    /// <item><c>Maximum Allowed Timestep</c> de 0,333 a <see cref="MaxAllowedTimestep"/> (0,1 s): después de un cuadro lento Unity corre
    /// a lo sumo 5 pasos de física, no 16 (la espiral que estiraba cada tirón).</item>
    /// <item>La capa <see cref="DebrisLayer.Name"/> para los escombros y sus pares apagados en la matriz (los mismos que asegura
    /// <see cref="DebrisLayer"/> en ejecución).</item>
    /// <item>optim27a (C1): «Prebake Collision Meshes» prendido (Player Settings): la colisión de los MeshCollider de la escena (el suelo
    /// entero, sus trozos de <c>SoftGroundBake</c>, estructuras y muebles) se cocina al hacer el build y no al abrir el juego.</item>
    /// </list>
    /// Corre solo al abrir el Editor (una vez por sesión, fuera de Play y del modo batch) y desde el menú
    /// SpellSimulator/Optimización/Aplicar ajustes de física. Es idempotente: si ya está todo, no toca nada.
    /// </summary>
    public static class PhysicsSettingsSetup
    {
        public const float MaxAllowedTimestep = 0.1f;
        private const string SessionKey = "SpellSimulator.PhysicsSettingsSetup.Done";

        [InitializeOnLoadMethod]
        private static void AutoApply()
        {
            if (Application.isBatchMode || SessionState.GetBool(SessionKey, false)) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                SessionState.SetBool(SessionKey, true);
                Apply();
            };
        }

        /// <summary>Aplica los ajustes que falten. Devuelve true si cambió algo (el log dice qué).</summary>
        [MenuItem("SpellSimulator/Optimización/Aplicar ajustes de física")]
        public static bool Apply()
        {
            bool changed = false;
            changed |= ApplyMaxTimestep();
            changed |= ApplyPrebakeCollision();
            changed |= EnsureLayer(DebrisLayer.Name);
            int debris = LayerMask.NameToLayer(DebrisLayer.Name);
            if (debris >= 0 && DebrisLayer.ApplyMatrix(debris))
            {
                Debug.Log($"[Fisica] Capa «{DebrisLayer.Name}»: sin choques con lienzos, herramientas, el cuerpo visual ni el jugador (ProjectSettings/DynamicsManager.asset).");
                changed = true;
            }
            if (changed) AssetDatabase.SaveAssets();
            return changed;
        }

        private static bool ApplyMaxTimestep()
        {
            var time = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset")[0]);
            var max = time.FindProperty("Maximum Allowed Timestep");
            if (max == null) { Debug.LogWarning("[Fisica] No encuentro «Maximum Allowed Timestep» en TimeManager.asset."); return false; }
            if (Mathf.Abs(max.floatValue - MaxAllowedTimestep) < 1e-4f) return false;
            float before = max.floatValue;
            max.floatValue = MaxAllowedTimestep;
            time.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log($"[Fisica] Maximum Allowed Timestep {before:0.###} → {MaxAllowedTimestep:0.###} s (ProjectSettings/TimeManager.asset).");
            return true;
        }

        private static bool ApplyPrebakeCollision()
        {
            if (PlayerSettings.bakeCollisionMeshes) return false;
            PlayerSettings.bakeCollisionMeshes = true;
            Debug.Log("[Fisica] Prebake Collision Meshes prendido: los MeshCollider se cocinan en el build, no al cargar (ProjectSettings/ProjectSettings.asset).");
            return true;
        }

        private static bool EnsureLayer(string name)
        {
            if (LayerMask.NameToLayer(name) >= 0) return false;
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tags.FindProperty("layers");
            // Desde la 10: la 8 y la 9 son LocalAvatar y FirstPersonArms.
            for (int i = 10; i < layers.arraySize; i++)
            {
                var layer = layers.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(layer.stringValue)) continue;
                layer.stringValue = name;
                tags.ApplyModifiedPropertiesWithoutUndo();
                Debug.Log($"[Fisica] Capa «{name}» creada en el lugar {i} (ProjectSettings/TagManager.asset).");
                return true;
            }
            throw new InvalidOperationException("Falta una capa libre para " + name);
        }
    }
}

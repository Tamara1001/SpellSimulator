using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Prepara la iluminación de la Pradera para optimizar sin romper lo dinámico (bake25). Las reglas están en <see cref="BakePolicy"/>.
    /// <list type="number">
    /// <item>GI horneado y realtime apagados en un LightingSettings propio: StylizedLit no lee lightmaps, así que un «Generate Lighting»
    /// solo hornea el cielo (ambiente y reflejo por defecto) y no gasta minutos ni memoria en lightmaps invisibles.</item>
    /// <item>Todas las luces de la escena en Realtime: ninguna queda horneada a medias si alguien prende el GI.</item>
    /// <item>Flags estáticos: fuera de todo lo que se mueve; el flag de oclusor solo en lo opaco, grande y que no desaparece; el espejo
    /// falso fuera de la oclusión (su cuarto reflejado está detrás del muro).</item>
    /// <item>Datos de oclusión viejos borrados: <see cref="MapBuilder.Build"/> rehace la escena y los datos ya no le corresponden.</item>
    /// </list>
    /// El bake de oclusión es aparte (menú «Hornear oclusión»), lo corre la PC1 al final.
    /// </summary>
    public static class LightingBakeSetup
    {
        public const string SettingsFolder = "Assets/_Project/Settings";
        public const string SettingsPath = SettingsFolder + "/PraderaLighting.lighting";

        /// <summary>Resultado del pase, para el log y el smoke.</summary>
        public struct Summary
        {
            public int LightsToRealtime, Unstatic, OccludersKept, OccludersRemoved, MirrorRenderers, ShadowsOff;
            public bool OcclusionCleared;
            public List<string> UnstaticNames;

            public override string ToString()
            {
                var sb = new StringBuilder();
                sb.Append($"GI horneado apagado; {LightsToRealtime} luces pasadas a Realtime; {Unstatic} objetos que se mueven sin flags estáticos; ");
                sb.Append($"oclusores {OccludersKept} (sacados {OccludersRemoved}); espejo fuera de la oclusión en {MirrorRenderers} renderers");
                sb.Append($"; {ShadowsOff} renderers chicos o de tarjeta sin sombra (luz26a)");
                if (OcclusionCleared) sb.Append("; datos de oclusión viejos borrados");
                if (UnstaticNames != null && UnstaticNames.Count > 0)
                    sb.Append(" | sin estático: ").Append(string.Join(", ", UnstaticNames.GetRange(0, Mathf.Min(12, UnstaticNames.Count))));
                return sb.ToString();
            }
        }

        [MenuItem("SpellSimulator/Map/Preparar luz y oclusión (bake25)")]
        private static void PrepareMenu()
        {
            Debug.Log("[Luz] " + Prepare());
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        /// <summary>Corre el pase sobre la escena activa. Idempotente: correrlo dos veces no cambia nada la segunda.</summary>
        public static Summary Prepare()
        {
            var summary = new Summary { UnstaticNames = new List<string>() };
            DisableBakedGI();
            summary.LightsToRealtime = LightsToRealtime();
            FixStaticFlags(ref summary);
            summary.ShadowsOff = TrimShadowCasters();
            if (StaticOcclusionCulling.umbraDataSize > 0)
            {
                StaticOcclusionCulling.Clear();
                summary.OcclusionCleared = true;
            }
            return summary;
        }

        /// <summary>
        /// Hornea la oclusión con los parámetros de <see cref="BakePolicy"/> (bloquea el Editor unos minutos). Para la PC1, después del
        /// último Build: si el tamaño de los datos o el costo de culling no compensan, «Borrar oclusión» lo deja como antes.
        /// </summary>
        [MenuItem("SpellSimulator/Map/Hornear oclusión (bake25, PC1)")]
        public static void BakeOcclusion()
        {
            Debug.Log("[Luz] " + Prepare());
            StaticOcclusionCulling.smallestOccluder = BakePolicy.SmallestOccluder;
            StaticOcclusionCulling.smallestHole = BakePolicy.SmallestHole;
            StaticOcclusionCulling.backfaceThreshold = BakePolicy.BackfaceThreshold;
            bool ok = StaticOcclusionCulling.Compute();
            Debug.Log($"[Luz] oclusión horneada: {ok}, datos {StaticOcclusionCulling.umbraDataSize / 1024} KB");
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        [MenuItem("SpellSimulator/Map/Borrar oclusión (bake25)")]
        public static void ClearOcclusion()
        {
            StaticOcclusionCulling.Clear();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[Luz] datos de oclusión borrados");
        }

        private static void DisableBakedGI()
        {
            if (!Lightmapping.TryGetLightingSettings(out LightingSettings settings) || settings == null)
            {
                settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(SettingsPath);
                if (settings == null)
                {
                    if (!AssetDatabase.IsValidFolder(SettingsFolder)) AssetDatabase.CreateFolder("Assets/_Project", "Settings");
                    settings = new LightingSettings { name = "PraderaLighting" };
                    AssetDatabase.CreateAsset(settings, SettingsPath);
                }
                Lightmapping.lightingSettings = settings;
            }
            settings.bakedGI = false;
            settings.realtimeGI = false;
            settings.autoGenerate = false;
            EditorUtility.SetDirty(settings);
        }

        private static int LightsToRealtime()
        {
            int changed = 0;
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (light.lightmapBakeType == LightmapBakeType.Realtime) continue;
                light.lightmapBakeType = LightmapBakeType.Realtime;
                EditorUtility.SetDirty(light);
                changed++;
            }
            return changed;
        }

        private static void FixStaticFlags(ref Summary summary)
        {
            var chainCache = new Dictionary<Transform, List<string>>();
            var materials = new List<Material>();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.gameObject.scene != EditorSceneManager.GetActiveScene()) continue;
                var go = t.gameObject;
                var names = Chain(t, chainCache);
                var flags = GameObjectUtility.GetStaticEditorFlags(go);

                if (BakePolicy.SeenThroughWalls(names))
                {
                    foreach (var r in go.GetComponents<Renderer>())
                    {
                        r.allowOcclusionWhenDynamic = false;
                        EditorUtility.SetDirty(r);
                        summary.MirrorRenderers++;
                    }
                    var clean = flags & ~(StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
                    if (clean != flags) GameObjectUtility.SetStaticEditorFlags(go, clean);
                    continue;
                }

                if (flags != 0 && BakePolicy.MovesAtRuntime(names))
                {
                    GameObjectUtility.SetStaticEditorFlags(go, 0);
                    summary.Unstatic++;
                    summary.UnstaticNames.Add(go.name);
                    continue;
                }

                if ((flags & StaticEditorFlags.OccluderStatic) == 0) continue;
                var renderer = go.GetComponent<Renderer>();
                if (renderer == null) continue;
                renderer.GetSharedMaterials(materials);
                int maxQueue = 0;
                bool seeThrough = materials.Count == 0;
                foreach (var m in materials)
                {
                    if (m == null || m.shader == null) { seeThrough = true; continue; }
                    maxQueue = Mathf.Max(maxQueue, m.renderQueue);
                    seeThrough |= BakePolicy.IsSeeThroughShader(m.shader.name);
                }
                bool occludes = renderer.enabled && renderer.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly
                                && BakePolicy.CanOcclude(maxQueue, seeThrough, BakePolicy.CanVanish(names), renderer.bounds.size);
                if (occludes) { summary.OccludersKept++; continue; }
                GameObjectUtility.SetStaticEditorFlags(go, flags & ~StaticEditorFlags.OccluderStatic);
                summary.OccludersRemoved++;
            }
        }

        /// <summary>
        /// luz26a: lo quieto y chico (o de tarjeta, brillo, vidrio...) deja de proyectar sombra (<see cref="BakePolicy.CastsShadow"/>). Sigue
        /// recibiéndola. Lo que se mueve no se toca. Devuelve cuántos renderers cambió.
        /// </summary>
        private static int TrimShadowCasters()
        {
            var cache = new Dictionary<Transform, List<string>>();
            var scene = EditorSceneManager.GetActiveScene();
            int changed = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r.gameObject.scene != scene || r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.On) continue;
                var m = r.sharedMaterial;
                string shader = m != null && m.shader != null ? m.shader.name : null;
                if (BakePolicy.CastsShadow(r.bounds.size, shader, BakePolicy.MovesAtRuntime(Chain(r.transform, cache)))) continue;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                EditorUtility.SetDirty(r);
                changed++;
            }
            return changed;
        }

        /// <summary>Nombres de los componentes del objeto y de todos sus padres (con cache por transform).</summary>
        internal static List<string> Chain(Transform t, Dictionary<Transform, List<string>> cache)
        {
            if (t == null) return new List<string>();
            if (cache != null && cache.TryGetValue(t, out var hit)) return hit;
            var list = new List<string>(Chain(t.parent, cache));
            foreach (var c in t.GetComponents<Component>())
                if (c != null) list.Add(c.GetType().Name);
            if (cache != null) cache[t] = list;
            return list;
        }
    }
}

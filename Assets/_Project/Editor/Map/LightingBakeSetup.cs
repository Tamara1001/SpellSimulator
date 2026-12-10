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
    /// <item>luz26c: GI horneado solo hacia las Adaptive Probe Volumes (<see cref="ProbeVolumeSetup"/>): ningún renderer recibe lightmaps
    /// (StylizedLit no los lee) y el sol queda en Mixed › Baked Indirect.</item>
    /// <item>Luces: las fijas horneadas, el sol Mixed y las que un script prende o anima, Realtime (<see cref="BakePolicy.LightModeFor"/>).</item>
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
            public int LightsToRealtime, Unstatic, OccludersKept, OccludersRemoved, MirrorRenderers, ShadowsOff, LightsBaked, ProbesOnly;
            public bool OcclusionCleared;
            public string Apv;
            public List<string> UnstaticNames;

            public override string ToString()
            {
                var sb = new StringBuilder();
                sb.Append($"GI horneado solo a probes (APV, luz26c): {Apv}; {LightsToRealtime} luces con modo nuevo ({LightsBaked} fijas horneadas); ");
                sb.Append($"{ProbesOnly} renderers a probes sin lightmap; {Unstatic} objetos que se mueven sin flags estáticos; ");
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
            ConfigureGI();
            summary.LightsToRealtime = AssignLightModes(out summary.LightsBaked);
            summary.ProbesOnly = ProbesOnly();
            summary.Apv = ProbeVolumeSetup.Apply();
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

        private static void ConfigureGI()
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
            // luz26c: GI horneado prendido, pero solo hacia las Adaptive Probe Volumes (ningún renderer recibe lightmaps, ver
            // ProbesOnly). El sol en Mixed › Baked Indirect: luz directa y sombras realtime, solo el rebote se hornea.
            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.autoGenerate = false;
            settings.mixedBakeMode = MixedLightingMode.IndirectOnly;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            settings.directionalityMode = LightmapsMode.NonDirectional;
            EditorUtility.SetDirty(settings);
        }

        /// <summary>
        /// luz26c: el modo de cada luz según <see cref="BakePolicy.LightModeFor"/>. Devuelve cuántas cambiaron; en <paramref name="baked"/>
        /// cuántas quedaron horneadas (las fijas, que salen del costo realtime).
        /// </summary>
        private static int AssignLightModes(out int baked)
        {
            int changed = 0;
            baked = 0;
            var referenced = ScriptReferencedLights();
            var cache = new Dictionary<Transform, List<string>>();
            foreach (var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var mode = BakePolicy.LightModeFor(light.type == LightType.Directional, light.enabled && light.gameObject.activeInHierarchy,
                    referenced.Contains(light), BakePolicy.MovesAtRuntime(Chain(light.transform, cache)));
                if (mode == LightmapBakeType.Baked) baked++;
                if (light.lightmapBakeType == mode) continue;
                light.lightmapBakeType = mode;
                EditorUtility.SetDirty(light);
                changed++;
            }
            return changed;
        }

        /// <summary>
        /// Luces que algún script del proyecto guarda en un campo serializado (las prende, apaga o anima: runas, portales, guías del
        /// tutorial, faroles que se encienden). Esas tienen que seguir realtime.
        /// </summary>
        public static HashSet<Light> ScriptReferencedLights()
        {
            var set = new HashSet<Light>();
            foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (mb == null || mb.GetType().Namespace == null || !mb.GetType().Namespace.StartsWith("SpellSimulator")) continue;
                var prop = new SerializedObject(mb).GetIterator();
                while (prop.NextVisible(true))
                {
                    if (prop.propertyType != SerializedPropertyType.ObjectReference || prop.objectReferenceValue == null) continue;
                    if (prop.objectReferenceValue is Light l) set.Add(l);
                    else if (prop.objectReferenceValue is GameObject g)
                        foreach (var gl in g.GetComponentsInChildren<Light>(true)) set.Add(gl);
                }
            }
            return set;
        }

        /// <summary>luz26c: todo renderer estático recibe el GI de las probes, no de lightmaps (StylizedLit no los lee y en Quest pesan).</summary>
        private static int ProbesOnly()
        {
            int changed = 0;
            var scene = EditorSceneManager.GetActiveScene();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r.gameObject.scene != scene || r.receiveGI == ReceiveGI.LightProbes) continue;
                r.receiveGI = ReceiveGI.LightProbes;
                EditorUtility.SetDirty(r);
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

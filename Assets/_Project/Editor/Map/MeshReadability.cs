using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using SpellSimulator.Canvas;
using SpellSimulator.Reactions;
using SpellSimulator.World;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// opt-mapa A8 (auditoría de texturas, H1): las mallas generadas (Art/Generated) se guardaban todas con Read/Write, unos 68 MB de copia
    /// en la CPU que en el juego casi nadie lee. Al final del Build se apaga Read/Write en las mallas de la escena que nadie lee en runtime y
    /// se deja en las de la lista blanca (<see cref="ReasonFor"/>). Al empezar el Build se vuelven a prender todas (<see cref="RestoreAll"/>),
    /// porque varios pasos releen mallas ya guardadas. No toca mallas fuera de Art/Generated ni las que la escena no usa.
    /// <para>No se decide en <c>MapBuilder.SaveMesh</c>: ahí todavía no se sabe a qué objeto va la malla ni qué componentes va a tener
    /// (FlammableSetup, InteractionSetup y MovablesSetup los agregan después).</para>
    /// </summary>
    public static class MeshReadability
    {
        public const string MeshCollider = "MeshCollider";
        public const string Breakable = "Breakable";
        public const string Canvas = "DrawingCanvas";
        public const string Ground = "suelo";
        public const string BazaarFrame = "puesto del bazar";
        public const string BurnShape = "fuego";

        /// <summary>
        /// Por qué una malla tiene que quedar legible en el juego (null = no hace falta). Quién la lee:
        /// <list type="bullet">
        /// <item><b>MeshCollider</b>: con «Prebake Collision Meshes» apagado (ProjectSettings), Unity cocina los colliders al cargar la
        /// escena y necesita la malla en la CPU; también los clones de plantillas y los que cambian de escala.</item>
        /// <item><b>Breakable</b>: <c>Breakable.Cut</c> lee vértices y triángulos (si no, no rompe).</item>
        /// <item><b>DrawingCanvas</b>: <c>Awake</c> lee <c>mesh.normals</c>; <c>CanvasJoinSystem</c> reusa esa malla.</item>
        /// <item><b>suelo</b>: <c>SoftGround</c> y <c>BlockTerrainZone</c> leen la malla del terreno (GroundSurface).</item>
        /// <item><b>puesto del bazar</b>: <c>StructureBreak.Setup</c> le pone Breakable al marco del puesto solo si se puede leer.</item>
        /// <item><b>fuego</b>: <c>BurnEffect</c> emite las llamas desde la malla del primer MeshRenderer del objeto que reacciona
        /// (ElementReactive); si no se puede leer, salen de una caja.</item>
        /// </list>
        /// </summary>
        public static string ReasonFor(bool meshCollider, bool breakable, bool canvas, bool ground, bool bazaarFrame, bool burnShape)
        {
            if (ground) return Ground;
            if (breakable) return Breakable;
            if (bazaarFrame) return BazaarFrame;
            if (canvas) return Canvas;
            if (meshCollider) return MeshCollider;
            if (burnShape) return BurnShape;
            return null;
        }

        /// <summary>Bytes de la copia de CPU de una malla (vértices de todos los streams más índices).</summary>
        public static long Bytes(Mesh mesh)
        {
            if (mesh == null) return 0;
            long bytes = 0;
            for (int s = 0; s < mesh.vertexBufferCount; s++) bytes += (long)mesh.vertexCount * mesh.GetVertexBufferStride(s);
            int indexSize = mesh.indexFormat == UnityEngine.Rendering.IndexFormat.UInt32 ? 4 : 2;
            for (int i = 0; i < mesh.subMeshCount; i++) bytes += (long)mesh.GetIndexCount(i) * indexSize;
            return bytes;
        }

        /// <summary>Vuelve a prender Read/Write en todas las mallas de Art/Generated (al empezar el Build). Devuelve cuántas cambió.</summary>
        public static int RestoreAll()
        {
            int n = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { MapBuilder.GeneratedFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null || mesh.isReadable) continue;
                if (SetReadable(mesh, true)) n++;
            }
            if (n > 0) AssetDatabase.SaveAssets();
            return n;
        }

        [MenuItem("SpellSimulator/Map/Mallas generadas legibles (todas)")]
        private static void RestoreFromMenu() => Debug.Log($"[Legibles] {RestoreAll()} mallas vuelven a tener Read/Write (hasta el proximo Build).");

        [MenuItem("SpellSimulator/Map/Estimar mallas legibles")]
        private static void EstimateFromMenu() => Debug.Log("[Legibles] (solo estimar) " + Apply(SceneManager.GetActiveScene(), true));

        /// <summary>
        /// Apaga Read/Write en las mallas generadas que usa la escena y nadie lee en runtime; las de la lista blanca quedan legibles.
        /// Con <paramref name="dryRun"/> solo cuenta. Devuelve el resumen (mallas y MB por motivo).
        /// </summary>
        public static string Apply(Scene scene, bool dryRun)
        {
            var reasons = new Dictionary<Mesh, string>();
            var used = new HashSet<Mesh>();

            void Need(Mesh mesh, string reason)
            {
                if (!IsGenerated(mesh)) return;
                used.Add(mesh);
                if (reason == null) return;
                if (!reasons.TryGetValue(mesh, out string old) || Priority(reason) < Priority(old)) reasons[mesh] = reason;
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    var go = filter.gameObject;
                    bool ground = go.GetComponent<GroundSurface>() != null || go.GetComponent<SoftGround>() != null
                                  || go.GetComponent<BlockTerrainZone>() != null;
                    bool breakable = go.GetComponent<World.Breakable>() != null;
                    bool canvas = go.GetComponent<DrawingCanvas>() != null;
                    bool bazaar = IsBazaarFrame(go.transform);
                    Need(filter.sharedMesh, ReasonFor(false, breakable, canvas, ground, bazaar, false));
                }
                foreach (var col in root.GetComponentsInChildren<UnityEngine.MeshCollider>(true))
                    Need(col.sharedMesh, MeshCollider);
                foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    Need(skin.sharedMesh, null);
                foreach (var reactive in root.GetComponentsInChildren<ElementReactive>(true))
                {
                    // BurnEffect usa GetComponentInChildren<MeshRenderer>() (el primero activo); en el Build algunos estan apagados
                    // hasta Play, asi que tambien el primero aunque este inactivo.
                    foreach (var r in new[] { reactive.GetComponentInChildren<MeshRenderer>(), reactive.GetComponentInChildren<MeshRenderer>(true) })
                        if (r != null && r.TryGetComponent(out MeshFilter f)) Need(f.sharedMesh, BurnShape);
                }
            }

            var keptCount = new Dictionary<string, int>();
            var keptBytes = new Dictionary<string, long>();
            int off = 0, changed = 0;
            long offBytes = 0;
            foreach (var mesh in used)
            {
                long b = Bytes(mesh);
                if (reasons.TryGetValue(mesh, out string reason))
                {
                    keptCount[reason] = (keptCount.TryGetValue(reason, out int c) ? c : 0) + 1;
                    keptBytes[reason] = (keptBytes.TryGetValue(reason, out long kb) ? kb : 0) + b;
                    if (!dryRun && !mesh.isReadable && SetReadable(mesh, true)) changed++;
                    continue;
                }
                off++;
                offBytes += b;
                if (!dryRun && mesh.isReadable && SetReadable(mesh, false)) changed++;
            }
            if (!dryRun && changed > 0) AssetDatabase.SaveAssets();

            var sb = new StringBuilder();
            sb.Append($"{used.Count} mallas generadas en la escena; sin Read/Write: {off} ({Mb(offBytes)}); legibles:");
            foreach (var kv in keptCount) sb.Append($" {kv.Key} {kv.Value} ({Mb(keptBytes[kv.Key])});");
            if (!dryRun) sb.Append($" cambiadas: {changed}.");
            return sb.ToString();
        }

        private static int Priority(string reason) => reason == Ground ? 0 : reason == Breakable ? 1 : reason == BazaarFrame ? 2
            : reason == Canvas ? 3 : reason == MeshCollider ? 4 : 5;

        private static bool IsBazaarFrame(Transform t) =>
            t.name == StructureBreakMath.StallFrame && t.parent != null && t.parent.parent != null
            && t.parent.parent.name == StructureBreakMath.BazaarRoot;

        private static bool IsGenerated(Mesh mesh)
        {
            if (mesh == null) return false;
            string path = AssetDatabase.GetAssetPath(mesh);
            return !string.IsNullOrEmpty(path) && path.StartsWith(MapBuilder.GeneratedFolder + "/");
        }

        /// <summary>Cambia el Read/Write guardado en el asset (m_IsReadable) sin perder los vértices.</summary>
        private static bool SetReadable(Mesh mesh, bool readable)
        {
            var so = new SerializedObject(mesh);
            var prop = so.FindProperty("m_IsReadable");
            if (prop == null || prop.boolValue == readable) return false;
            prop.boolValue = readable;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(mesh);
            return true;
        }

        private static string Mb(long bytes) => (bytes / (1024f * 1024f)).ToString("0.0") + " MB";
    }
}

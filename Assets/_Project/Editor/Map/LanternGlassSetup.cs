using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Vidrio de los faroles (luz24). Los faroles se hornean junto con otras piezas en mallas de un solo material; su esfera de vidrio
    /// queda en la ultima submalla, marcada en UV0.w (<see cref="LowPolyMesh.GlassMarker"/>). Al final del Build este paso busca esas
    /// mallas en la escena y les suma el material <see cref="MaterialPath"/> (shader SpellSimulator/LanternGlass: transparente, fresnel,
    /// reflejo y la luz llenando el interior). Idempotente.
    /// </summary>
    public static class LanternGlassSetup
    {
        public const string MaterialPath = "Assets/_Project/Materials/LanternGlass.mat";
        public const string ShaderName = "SpellSimulator/LanternGlass";

        private static readonly List<Vector4> uvs = new List<Vector4>();

        /// <summary>El material del vidrio (lo crea si falta).</summary>
        public static Material EnsureMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat != null) return mat;
            Shader shader = Shader.Find(ShaderName);
            if (shader == null) { Debug.LogWarning("[Faroles] Falta el shader " + ShaderName); return null; }
            mat = new Material(shader) { name = "LanternGlass" };
            AssetDatabase.CreateAsset(mat, MaterialPath);
            return mat;
        }

        public static bool IsGlass(Material material) => material != null && material.shader != null && material.shader.name == ShaderName;

        /// <summary>La ultima submalla de <paramref name="mesh"/> es vidrio de farol.</summary>
        public static bool HasGlass(Mesh mesh)
        {
            if (mesh == null || !mesh.isReadable || mesh.subMeshCount < 2) return false;
            int last = mesh.subMeshCount - 1;
            var sub = mesh.GetSubMesh(last);
            if (sub.indexCount < 3) return false;
            int first = mesh.GetIndices(last)[0];
            mesh.GetUVs(0, uvs);
            return first < uvs.Count && Mathf.Abs(uvs[first].w - LowPolyMesh.GlassMarker) < 1e-3f;
        }

        /// <summary>Le pone el vidrio a todos los renderers de la escena abierta que lo necesitan. Devuelve cuantos cambio.</summary>
        public static int Apply()
        {
            Material glass = EnsureMaterial();
            if (glass == null) return 0;
            int changed = 0;
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var filter = renderer.GetComponent<MeshFilter>();
                Mesh mesh = filter != null ? filter.sharedMesh : null;
                if (!HasGlass(mesh)) continue;
                Material[] current = renderer.sharedMaterials;
                int count = mesh.subMeshCount;
                if (current.Length == count && current[count - 1] == glass) continue;
                var next = new Material[count];
                Material fallback = null;
                for (int i = 0; i < current.Length; i++) if (current[i] != null && !IsGlass(current[i])) fallback = current[i];
                for (int i = 0; i < count - 1; i++)
                    next[i] = i < current.Length && current[i] != null && !IsGlass(current[i]) ? current[i] : fallback;
                next[count - 1] = glass;
                renderer.sharedMaterials = next;
                changed++;
            }
            return changed;
        }
    }
}

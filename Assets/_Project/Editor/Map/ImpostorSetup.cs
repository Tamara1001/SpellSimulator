using System.Collections.Generic;
using SpellSimulator.Rendering;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// impostores (KI-253): arma <c>Map/Impostors</c> con el atlas ya horneado (<see cref="ImpostorBaker"/>), sin GPU: lo llama el
    /// <c>MapBuilder.Build()</c> al final y el menú «Aplicar sin hornear». Por cada objeto cuya firma está en el atlas: 4 vértices en su
    /// centro (esquina, radio, giro, lugar y tinte), juntados en una malla por celda de 40 m (un dibujo por celda, sin static batching), y
    /// sus renderers reales en <see cref="ImpostorField"/>, que los apaga de lejos. Lo que no tiene lugar en el atlas queda real.
    /// </summary>
    public static class ImpostorSetup
    {
        public const string RootName = "Impostors";

        public static string Apply(Transform map)
        {
            if (map == null) return "sin Map";
            var old = map.Find(RootName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var data = ImpostorBaker.LoadData();
            if (data == null) return "sin atlas horneado: correr SpellSimulator/Map/Impostores/Hornear y aplicar (PC1). Todo queda real.";
            var material = AssetDatabase.LoadAssetAtPath<Material>(ImpostorBaker.MaterialPath) ?? ImpostorBaker.EnsureMaterial(data);
            if (material == null) return "sin material de impostores";

            var slotOf = new Dictionary<string, int>();
            for (int i = 0; i < data.slots.Length; i++) slotOf[data.slots[i].key] = i;

            var sectors = new Dictionary<Vector2Int, Builder>();
            var centers = new List<Vector3>();
            var radii = new List<float>();
            var first = new List<int>();
            var count = new List<int>();
            var renderers = new List<Renderer>();
            int missing = 0;
            foreach (var g in ImpostorCatalog.Collect(map, data.structures))
            {
                if (!slotOf.TryGetValue(g.Key, out int slot)) { missing += g.Instances.Count; continue; }
                var s = data.slots[slot];
                foreach (var inst in g.Instances)
                {
                    float scale = ImpostorCatalog.ScaleOf(inst.Root);
                    Vector3 center = inst.Root.position + inst.Root.rotation * (s.center * scale);
                    float radius = s.radius * scale;
                    float yaw = ImpostorMath.YawOf(inst.Root.rotation);
                    Color tint = ImpostorMath.TintRatio(inst.Tint, s.tint);
                    var key = ImpostorMath.Sector(center.x, center.z);
                    if (!sectors.TryGetValue(key, out var b)) sectors[key] = b = new Builder();
                    b.Add(center, radius, yaw, slot, new Color(tint.r * 0.5f, tint.g * 0.5f, tint.b * 0.5f, 1f));

                    centers.Add(center);
                    radii.Add(radius);
                    first.Add(renderers.Count);
                    count.Add(inst.Parts.Count);
                    foreach (var p in inst.Parts) renderers.Add(p.Renderer);
                }
            }
            if (centers.Count == 0) return $"el atlas no coincide con ningún objeto ({missing} sin lugar): volver a hornear.";

            var root = new GameObject(RootName);
            root.transform.SetParent(map, false);
            root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            root.transform.localScale = Vector3.one;
            if (map.lossyScale != Vector3.one || map.position != Vector3.zero) Debug.LogWarning("[Impostores] Map no está en el origen: los centros van en el mundo.");
            System.IO.Directory.CreateDirectory(ImpostorBaker.Folder);
            int pieces = 0, quads = 0;
            foreach (var kv in sectors)
            {
                string name = $"Impostors_{kv.Key.x}_{kv.Key.y}";
                var mesh = SaveMesh(name, kv.Value);
                var go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                GameObjectUtility.SetStaticEditorFlags(go, 0);   // nada de static batching: el shader arma el cuadro en el vértice
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                r.allowOcclusionWhenDynamic = true;
                pieces++;
                quads += kv.Value.Count;
            }
            var field = root.AddComponent<ImpostorField>();
            field.SetData(centers.ToArray(), radii.ToArray(), first.ToArray(), count.ToArray(), renderers.ToArray());
            EditorUtility.SetDirty(field);
            return $"{quads} objetos con impostor en {pieces} piezas ({renderers.Count} renderers reales que se apagan de lejos); {missing} quedan reales (sin lugar en el atlas).";
        }

        /// <summary>Reescribe el asset de la celda si ya existe (mismo GUID: la escena no cambia de referencia en cada Build).</summary>
        private static Mesh SaveMesh(string name, Builder b)
        {
            string path = $"{ImpostorBaker.Folder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                b.Fill(existing);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            var mesh = new Mesh { name = name };
            b.Fill(mesh);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private sealed class Builder
        {
            private readonly List<Vector3> positions = new List<Vector3>();
            private readonly List<Vector4> corners = new List<Vector4>();
            private readonly List<Vector4> slots = new List<Vector4>();
            private readonly List<Color> colors = new List<Color>();
            private readonly List<int> indices = new List<int>();
            private Bounds bounds;
            public int Count;

            private static readonly Vector2[] Corners = { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) };

            public void Add(Vector3 center, float radius, float yaw, int slot, Color tint)
            {
                int b = positions.Count;
                foreach (var c in Corners)
                {
                    positions.Add(center);
                    corners.Add(new Vector4(c.x, c.y, radius, yaw));
                    slots.Add(new Vector4(slot, 0f, 0f, 0f));
                    colors.Add(tint);
                }
                indices.Add(b); indices.Add(b + 1); indices.Add(b + 2);
                indices.Add(b); indices.Add(b + 2); indices.Add(b + 3);
                var box = new Bounds(center, Vector3.one * (2f * radius * ImpostorMath.Margin));
                if (Count == 0) bounds = box; else bounds.Encapsulate(box);
                Count++;
            }

            public void Fill(Mesh m)
            {
                m.Clear();
                m.indexFormat = positions.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                m.SetVertices(positions);
                m.SetUVs(0, corners);
                m.SetUVs(1, slots);
                m.SetColors(colors);
                m.SetTriangles(indices, 0, false);
                m.bounds = bounds;   // los vértices están todos en los centros: la caja de verdad la da el radio
            }
        }
    }
}

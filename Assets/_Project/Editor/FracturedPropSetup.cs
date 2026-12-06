using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.Reactions;
using SpellSimulator.World;

namespace SpellSimulator.EditorTools
{
    /// <summary>
    /// FISICAS_PLAN F2: arma las piezas de los props reactivos que se pueden romper (mesas, sillas, estantes, cajas...).
    /// Las mallas procedurales (<see cref="LowPolyMesh"/>) tienen cada parte como una isla de vertices: cada isla es una pieza
    /// («Separar»). Las cajas grandes (lado mayor &gt; <see cref="FractureMath.SplitMinSize"/>) se parten en 2-3 tablas («Partir»).
    /// Lo llama <see cref="FlammableSetup.Apply"/> (y por eso <c>MapBuilder.Build()</c>); tambien desde el menu.
    /// </summary>
    public static class FracturedPropSetup
    {
        private const string RootName = "Fracture";
        private const int MaxPieces = 24;
        private const float WoodDensity = 250f; // kg/m3 efectivos (madera con huecos)

        [MenuItem("SpellSimulator/Fisicas/Armar props pre-fracturados")]
        public static void ApplyMenu() => Debug.Log("[Fisica] " + Apply());

        public static string Apply()
        {
            var cache = new Dictionary<Mesh, List<PieceData>>();
            int props = 0, pieces = 0, skipped = 0;
            foreach (var reactive in Object.FindObjectsByType<ElementReactive>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!Eligible(reactive)) { Cleanup(reactive); skipped++; continue; }
                var mf = reactive.GetComponent<MeshFilter>();
                if (!cache.TryGetValue(mf.sharedMesh, out var data))
                {
                    data = BuildPieces(mf.sharedMesh);
                    cache[mf.sharedMesh] = data;
                }
                if (data == null || data.Count < 2) { Cleanup(reactive); skipped++; continue; }
                Attach(reactive, data);
                props++;
                pieces += data.Count;
            }
            AssetDatabase.SaveAssets();
            return $"Pre-fracturados: {props} props, {pieces} piezas ({skipped} sin piezas).";
        }

        /// <summary>Rompible, con su malla en el mismo objeto y sin hijos que se verian flotando (lienzos, otros renderers).</summary>
        private static bool Eligible(ElementReactive reactive)
        {
            if (reactive == null || reactive.Profile == null || !reactive.Profile.parameters.fracturable) return false;
            if (reactive.GetComponentInParent<Indestructible>() != null) return false;
            var mf = reactive.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null || mf.sharedMesh.subMeshCount != 1 || reactive.GetComponent<MeshRenderer>() == null) return false;
            if (reactive.GetComponentInChildren<DrawingCanvas>(true) != null) return false;
            Transform old = OldRoot(reactive);
            foreach (var r in reactive.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.gameObject == reactive.gameObject) continue;
                if (old != null && r.transform.IsChildOf(old)) continue;
                return false;
            }
            return true;
        }

        /// <summary>Saca piezas y componente de una corrida anterior si el prop ya no califica.</summary>
        private static void Cleanup(ElementReactive reactive)
        {
            if (reactive == null) return;
            var old = OldRoot(reactive);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var prop = reactive.GetComponent<FracturedProp>();
            if (prop != null) Object.DestroyImmediate(prop);
        }

        private static Transform OldRoot(ElementReactive reactive) => reactive.transform.Find(RootName);

        private sealed class PieceData
        {
            public Mesh Mesh;
            public Vector3 Center;
            public Vector3 Size;
        }

        private static List<PieceData> BuildPieces(Mesh source)
        {
            Vector3[] v = source.vertices;
            int[] tris = source.triangles;
            if (v.Length == 0 || tris.Length == 0) return null;
            var island = new int[tris.Length / 3];
            int n = FractureMath.Islands(v, tris, island);
            if (n < 1 || n > MaxPieces * 2) return null;   // una sola caja (cajon) tambien sirve: se parte en tablas

            var pieces = new List<PieceData>();
            Color[] colors = source.colors;
            for (int k = 0; k < n; k++)
            {
                Bounds b = FractureMath.IslandBounds(v, tris, island, k);
                int split = IsBox(tris, island, k) ? FractureMath.SplitCount(b.size) : 1;
                if (split <= 1) { pieces.Add(Extract(source, v, tris, island, k, b, $"{source.name}_{k}")); continue; }
                // Partir: la caja en tablas a lo largo del lado mayor, con los colores de la original.
                ColorsOf(v, tris, island, k, colors, source.normals, out Color side, out Color top);
                int axis = FractureMath.LongestAxis(b.size);
                Vector3 step = Vector3.zero;
                step[axis] = b.size[axis] / split;
                Vector3 size = b.size;
                size[axis] = step[axis] * 0.98f;
                for (int s = 0; s < split; s++)
                {
                    Vector3 center = b.min + step * (s + 0.5f);
                    for (int a = 0; a < 3; a++) if (a != axis) center[a] = b.center[a];
                    var lp = new LowPolyMesh();
                    lp.Box(Matrix4x4.identity, size, side, top);
                    pieces.Add(Save(lp.Build($"Frac_{source.name}_{k}_{s}"), center, size));
                }
            }
            // Si no entran todas, ninguna: faltaria una parte al romperse (queda la grilla de cubos de Shatter).
            return pieces.Count <= MaxPieces ? pieces : null;
        }

        /// <summary>Isla de caja: 12 triangulos (LowPolyMesh.Box).</summary>
        private static bool IsBox(int[] tris, int[] island, int k)
        {
            int count = 0;
            for (int t = 0; t < island.Length; t++) if (island[t] == k) count++;
            return count == 12;
        }

        private static void ColorsOf(Vector3[] v, int[] tris, int[] island, int k, Color[] colors, Vector3[] normals, out Color side, out Color top)
        {
            side = top = Color.white;
            if (colors == null || colors.Length != v.Length) return;
            bool gotSide = false, gotTop = false;
            for (int t = 0; t < island.Length; t++)
            {
                if (island[t] != k) continue;
                int i = tris[t * 3];
                bool up = normals != null && normals.Length == v.Length && normals[i].y > 0.9f;
                if (up && !gotTop) { top = colors[i]; gotTop = true; }
                if (!up && !gotSide) { side = colors[i]; gotSide = true; }
            }
            if (!gotTop) top = side;
        }

        /// <summary>Copia la isla (todos los canales) centrada en su caja.</summary>
        private static PieceData Extract(Mesh source, Vector3[] v, int[] tris, int[] island, int k, Bounds b, string name)
        {
            Vector3[] normals = source.normals;
            Vector4[] tangents = source.tangents;
            Color[] colors = source.colors;
            var uv0 = new List<Vector4>(); source.GetUVs(0, uv0);
            var uv2 = new List<Vector4>(); source.GetUVs(2, uv2);
            var uv3 = new List<Vector4>(); source.GetUVs(3, uv3);

            var map = new Dictionary<int, int>();
            var nv = new List<Vector3>(); var nn = new List<Vector3>(); var nc = new List<Color>(); var ntg = new List<Vector4>();
            var n0 = new List<Vector4>(); var n2 = new List<Vector4>(); var n3 = new List<Vector4>();
            var nt = new List<int>();
            for (int t = 0; t < island.Length; t++)
            {
                if (island[t] != k) continue;
                for (int c = 0; c < 3; c++)
                {
                    int i = tris[t * 3 + c];
                    if (!map.TryGetValue(i, out int j))
                    {
                        j = nv.Count;
                        map[i] = j;
                        nv.Add(v[i] - b.center);
                        if (normals.Length == v.Length) nn.Add(normals[i]);
                        if (tangents.Length == v.Length) ntg.Add(tangents[i]);
                        if (colors.Length == v.Length) nc.Add(colors[i]);
                        if (uv0.Count == v.Length) n0.Add(uv0[i]);
                        if (uv2.Count == v.Length) n2.Add(uv2[i]);
                        if (uv3.Count == v.Length) n3.Add(uv3[i]);
                    }
                    nt.Add(j);
                }
            }
            var mesh = new Mesh { name = "Frac_" + name };
            mesh.SetVertices(nv);
            if (nn.Count == nv.Count) mesh.SetNormals(nn);
            if (nc.Count == nv.Count) mesh.SetColors(nc);
            if (ntg.Count == nv.Count) mesh.SetTangents(ntg);
            if (n0.Count == nv.Count) mesh.SetUVs(0, n0);
            if (n2.Count == nv.Count) mesh.SetUVs(2, n2);
            if (n3.Count == nv.Count) mesh.SetUVs(3, n3);
            mesh.SetTriangles(nt, 0);
            if (nn.Count != nv.Count) mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return Save(mesh, b.center, b.size);
        }

        private static PieceData Save(Mesh mesh, Vector3 center, Vector3 size)
        {
            // Mismo guardado que el resto del mapa (Art/Generated, GUID estable al regenerar).
            return new PieceData { Mesh = MapBuilder.SaveMesh(mesh), Center = center, Size = size };
        }

        private static void Attach(ElementReactive reactive, List<PieceData> data)
        {
            var old = OldRoot(reactive);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var root = new GameObject(RootName).transform;
            root.SetParent(reactive.transform, false);
            var material = reactive.GetComponent<MeshRenderer>().sharedMaterial;
            int layer = reactive.gameObject.layer;
            var ownBody = reactive.GetComponent<Rigidbody>();
            float total = 0f;
            foreach (var d in data) total += d.Size.x * d.Size.y * d.Size.z;
            Vector3 scale = reactive.transform.lossyScale;
            float scaleVolume = Mathf.Abs(scale.x * scale.y * scale.z);
            for (int i = 0; i < data.Count; i++)
            {
                var d = data[i];
                var go = new GameObject($"Pieza_{i}") { layer = layer };
                go.transform.SetParent(root, false);
                go.transform.localPosition = d.Center;
                go.AddComponent<MeshFilter>().sharedMesh = d.Mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = material;
                var col = go.AddComponent<BoxCollider>();
                col.size = Vector3.Max(d.Size, Vector3.one * 0.02f);
                var rb = go.AddComponent<Rigidbody>();
                float volume = d.Size.x * d.Size.y * d.Size.z;
                rb.mass = ownBody != null ? FractureMath.PieceMass(ownBody.mass, volume, total)
                                          : Mathf.Max(0.3f, volume * scaleVolume * WoodDensity);
                rb.isKinematic = true;
                rb.interpolation = RigidbodyInterpolation.None;
            }
            root.gameObject.SetActive(false);
            var prop = reactive.GetComponent<FracturedProp>() ?? reactive.gameObject.AddComponent<FracturedProp>();
            // Lo que ya tiene fisica propia (cajas) no se quema por partes: se quedaria congelado en el aire.
            prop.Configure(root, ownBody == null);
            EditorUtility.SetDirty(prop);
            GameObjectUtility.SetStaticEditorFlags(root.gameObject, 0);
        }
    }
}

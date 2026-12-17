using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SpellSimulator.Rendering;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// impostores (KI-253): qué de la Pradera pasa a impostor de lejos. Recorre <c>Map/Trees</c> y <c>Map/Rocks</c> (y, a pedido,
    /// <c>Map/Structs</c>) y agrupa los objetos por <b>firma</b>: las mismas mallas con los mismos materiales en los mismos lugares. El
    /// número de tinte del final del material no cuenta (<see cref="ImpostorMath.BaseMaterialName"/>): un pino con el tinte 0 y otro con
    /// el 2 comparten foto y el tinte va por vértice. Relevado offline sobre la escena de b1540165: 179 árboles + 38 rocas en 27 firmas;
    /// las 16 más usadas cubren 205 de 217.
    /// <para>De cada objeto entran solo los MeshRenderer prendidos con materiales <c>SpellSimulator/Stylized*</c> y sin Rigidbody encima
    /// (lo que se mueve no se apaga). En las estructuras, además, solo lo estático. Luces, partículas y lo demás quedan como están.</para>
    /// </summary>
    public static class ImpostorCatalog
    {
        public sealed class Part
        {
            public Renderer Renderer;
            public Mesh Mesh;
            public Material[] Materials;
            /// <summary>Del renderer a la raíz del objeto (sin la escala ni el giro de la raíz).</summary>
            public Matrix4x4 Local;
        }

        public sealed class Instance
        {
            public Transform Root;
            public List<Part> Parts;
            /// <summary>Color (_BaseColor) del primer material de follaje: el tinte del árbol.</summary>
            public Color Tint = Color.white;
        }

        public sealed class Group
        {
            public string Key;
            public bool Structure;
            public List<Instance> Instances = new List<Instance>();
            public Instance Template => Instances[0];
            /// <summary>Caja de la plantilla en el espacio de su raíz.</summary>
            public Bounds LocalBounds;
            public float LocalRadius => LocalBounds.extents.magnitude;
        }

        /// <summary>Raíces (hijos de Map) que se relevan.</summary>
        public static readonly string[] TreeRoots = { "Trees", "Rocks" };
        public const string StructureRoot = "Structs";

        /// <summary>Todas las firmas, de la más usada a la menos.</summary>
        public static List<Group> Collect(Transform map, bool structures)
        {
            var byKey = new Dictionary<string, Group>();
            var order = new List<Group>();
            if (map == null) return order;
            void Scan(string rootName, bool structure)
            {
                var root = map.Find(rootName);
                if (root == null) return;
                foreach (Transform obj in root)
                {
                    if (!obj.gameObject.activeInHierarchy) continue;
                    var inst = Describe(obj, structure);
                    if (inst == null) continue;
                    string key = (structure ? "S:" + obj.name + "|" : "") + KeyOf(inst);
                    if (!byKey.TryGetValue(key, out var g))
                    {
                        g = new Group { Key = key, Structure = structure, LocalBounds = BoundsOf(inst) };
                        byKey[key] = g;
                        order.Add(g);
                    }
                    g.Instances.Add(inst);
                }
            }
            foreach (var r in TreeRoots) Scan(r, false);
            if (structures) Scan(StructureRoot, true);
            order.Sort((a, b) => b.Instances.Count.CompareTo(a.Instances.Count));
            return order;
        }

        /// <summary>Las firmas que entran al atlas: las que tienen al menos 2 objetos (o una estructura), hasta <paramref name="maxSlots"/>.</summary>
        public static List<Group> Select(List<Group> all, int maxSlots)
        {
            var chosen = new List<Group>();
            foreach (var g in all)
            {
                if (chosen.Count >= maxSlots) break;
                if (g.Instances.Count >= 2 || g.Structure) chosen.Add(g);
            }
            return chosen;
        }

        /// <summary>El objeto con lo que se apagaría de lejos; null si no tiene nada que entre.</summary>
        public static Instance Describe(Transform root, bool structure)
        {
            var parts = new List<Part>();
            Matrix4x4 toRoot = Matrix4x4.TRS(root.position, root.rotation, Vector3.one).inverse;
            Vector3 s = root.lossyScale;
            float scale = Mathf.Max(Mathf.Abs(s.x), Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z)));
            if (scale < 1e-5f) return null;
            Matrix4x4 unscale = Matrix4x4.Scale(Vector3.one / scale);
            var tint = Color.white;
            bool tinted = false;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!Candidate(r, root, structure)) continue;
                var mf = r.GetComponent<MeshFilter>();
                parts.Add(new Part { Renderer = r, Mesh = mf.sharedMesh, Materials = r.sharedMaterials, Local = unscale * toRoot * r.localToWorldMatrix });
                if (!tinted)
                    foreach (var m in r.sharedMaterials)
                        if (m.shader.name.Contains("Foliage") && m.HasProperty("_BaseColor")) { tint = m.GetColor("_BaseColor"); tinted = true; break; }
            }
            if (parts.Count == 0) return null;
            return new Instance { Root = root, Parts = parts, Tint = tint };
        }

        private static bool Candidate(MeshRenderer r, Transform root, bool structure)
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy) return false;
            var mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return false;
            var mats = r.sharedMaterials;
            if (mats.Length == 0) return false;
            foreach (var m in mats)
                if (m == null || m.shader == null || !m.shader.name.StartsWith("SpellSimulator/Stylized")) return false;
            var body = r.GetComponentInParent<Rigidbody>(true);
            if (body != null && body.transform.IsChildOf(root)) return false;
            if (structure && !r.gameObject.isStatic) return false;
            return true;
        }

        /// <summary>Firma: por pieza, ruta desde la raíz, malla, materiales sin tinte y lugar redondeado al centímetro.</summary>
        public static string KeyOf(Instance inst)
        {
            var items = new List<string>();
            var inv = CultureInfo.InvariantCulture;
            foreach (var p in inst.Parts)
            {
                var sb = new StringBuilder();
                sb.Append(PathFrom(p.Renderer.transform, inst.Root)).Append('=').Append(p.Mesh.name).Append('[');
                for (int i = 0; i < p.Materials.Length; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append(ImpostorMath.BaseMaterialName(p.Materials[i].name));
                }
                Vector3 t = p.Local.GetColumn(3);
                Vector3 sc = p.Local.lossyScale;
                sb.Append("]@").Append(t.x.ToString("F2", inv)).Append(',').Append(t.y.ToString("F2", inv)).Append(',').Append(t.z.ToString("F2", inv))
                  .Append('x').Append(sc.x.ToString("F2", inv));
                items.Add(sb.ToString());
            }
            items.Sort(System.StringComparer.Ordinal);
            return string.Join(" + ", items);
        }

        private static string PathFrom(Transform t, Transform root)
        {
            if (t == root) return ".";
            var names = new List<string>();
            for (var x = t; x != null && x != root; x = x.parent) names.Insert(0, x.name);
            return string.Join("/", names);
        }

        /// <summary>Caja de las piezas en el espacio de la raíz (sin su escala).</summary>
        public static Bounds BoundsOf(Instance inst)
        {
            bool any = false;
            var b = new Bounds();
            foreach (var p in inst.Parts)
            {
                Bounds mb = p.Mesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 w = p.Local.MultiplyPoint3x4(c);
                    if (!any) { b = new Bounds(w, Vector3.zero); any = true; } else b.Encapsulate(w);
                }
            }
            return b;
        }

        /// <summary>Escala uniforme de la raíz (la mayor de sus ejes).</summary>
        public static float ScaleOf(Transform root)
        {
            Vector3 s = root.lossyScale;
            return Mathf.Max(Mathf.Abs(s.x), Mathf.Max(Mathf.Abs(s.y), Mathf.Abs(s.z)));
        }
    }
}

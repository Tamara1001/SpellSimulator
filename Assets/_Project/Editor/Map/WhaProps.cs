using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Rendering;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Catalogo de props WHA (ARTE_REWORK_PLAN, A2): los FBX de Tools/Blender/WHA se hornean a LowPolyMesh, asi entran al mismo
    /// pipeline que el resto del mapa (un solo material StylizedLit, color de vertice por material, id de detalle, veta en UV2 y
    /// normal suavizada del contorno de tinta en el canal tangent). Los FBX los deja legibles WhaModelImportRules.
    /// </summary>
    public static class WhaProps
    {
        public const string Folder = "Assets/_Project/Art/Models/WHA";

        public const string CocoLantern = "WHA_CocoLantern";
        public const string LanternPost = "WHA_LanternPost";
        public static readonly string[] Tiles = { "WHA_Tile_A", "WHA_Tile_B", "WHA_Tile_C" };
        /// <summary>Subcarpetas de <see cref="Folder"/> (Docs/Arte/modelos_muebles.md y modelos_escritura.md).</summary>
        public const string Furniture = "Muebles/", Writing = "Escritura/", Lab = "Laboratorio/";

        /// <summary>Una submalla del FBX: su material (nombre y color base) y sus triangulos en el espacio del modelo.</summary>
        public struct Part
        {
            /// <summary>Color por vertice del FBX (sRGB, exacto). Los muebles lo traen ahi: el color del material llega lavado.</summary>
            public Color[] VertexColors;
            public string Material;
            public Color Color;
            public Vector3[] Vertices;
            public int[] Triangles;
            public bool IsGlass => WhaProps.IsGlass(Material);
        }

        public static bool IsGlass(string material) => Has(material, "Glass");

        /// <summary>Id de detalle (DetailClassifier) segun el nombre del material del FBX; si no hay pista, por el color.</summary>
        public static int DetailFor(string material, Color color)
        {
            if (Has(material, "Wood")) return DetailClassifier.Wood;
            if (Has(material, "Gold") || Has(material, "Iron") || Has(material, "Metal") || Has(material, "Brass")) return DetailClassifier.Metal;
            if (Has(material, "Stone") || Has(material, "Tile")) return DetailClassifier.Stone;
            if (Has(material, "Paper") || Has(material, "Page")) return DetailClassifier.Paper;
            if (Has(material, "Cloth") || Has(material, "Leather")) return DetailClassifier.Cloth;
            return DetailClassifier.Classify(color);
        }

        private static bool Has(string s, string token) => s != null && s.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;

        /// <summary>Lee el FBX (primer MeshFilter) separado por submalla/material.</summary>
        public static List<Part> Load(string model)
        {
            var go = Prefab(model);
            var parts = new List<Part>();
            Read(go, go.GetComponentInChildren<MeshFilter>(), model, parts);
            return parts;
        }

        /// <summary>
        /// Lee todas las piezas visibles de un FBX multi-pieza (muebles, accesorios). Quedan afuera los cascos <c>*_Tinta</c> (el
        /// contorno lo da el pase InkOutline), los trozos <c>F_</c>, las cajas <c>COL_</c> y los <c>SLOT_</c>.
        /// </summary>
        public static List<Part> LoadPieces(string model) => LoadPieces(model, null);

        /// <summary>
        /// Como <see cref="LoadPieces(string)"/> pero solo las piezas cuyo nombre acepta <paramref name="include"/> (null = todas). Lo usa
        /// el laboratorio v7 para separar la tapa de un botón (<c>*_Tapa</c>, la que se hunde) del marco.
        /// </summary>
        public static List<Part> LoadPieces(string model, Func<string, bool> include)
        {
            var go = Prefab(model);
            var parts = new List<Part>();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                string n = mf.name;
                if (n.EndsWith("_Tinta", StringComparison.Ordinal) || n.StartsWith("F_", StringComparison.Ordinal)
                    || n.StartsWith("COL_", StringComparison.Ordinal) || n.StartsWith("SLOT_", StringComparison.Ordinal)) continue;
                if (include != null && !include(n)) continue;
                Read(go, mf, model, parts);
            }
            if (parts.Count == 0) throw new InvalidOperationException($"[WhaProps] {model} no tiene piezas visibles");
            return parts;
        }

        private static GameObject Prefab(string model)
        {
            string path = $"{Folder}/{model}.fbx";
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) throw new ArgumentException($"[WhaProps] no existe {path}");
            return go;
        }

        private static void Read(GameObject go, MeshFilter mf, string model, List<Part> parts)
        {
            var mr = mf.GetComponent<MeshRenderer>();
            var mesh = mf.sharedMesh;
            if (!mesh.isReadable) throw new InvalidOperationException($"[WhaProps] {model} no es legible: reimportar (WhaModelImportRules)");
            Matrix4x4 toRoot = go.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            var verts = mesh.vertices;
            for (int i = 0; i < verts.Length; i++) verts[i] = toRoot.MultiplyPoint3x4(verts[i]);
            var mats = mr.sharedMaterials;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var mat = s < mats.Length ? mats[s] : null;
                Color c = mat != null && mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor")
                        : mat != null && mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.gray;
                c.a = 1f;
                parts.Add(new Part { Material = mat != null ? mat.name : "", Color = c, Vertices = verts, Triangles = mesh.GetTriangles(s), VertexColors = mesh.colors });
            }
        }

        /// <summary>Caja del modelo (o solo del vidrio) en el espacio del FBX.</summary>
        public static Bounds GetBounds(string model, bool glassOnly = false)
        {
            bool any = false;
            var b = new Bounds();
            foreach (var p in Load(model))
            {
                if (glassOnly && !p.IsGlass) continue;
                foreach (int i in p.Triangles)
                {
                    if (!any) { b = new Bounds(p.Vertices[i], Vector3.zero); any = true; }
                    else b.Encapsulate(p.Vertices[i]);
                }
            }
            return b;
        }

        /// <summary>
        /// Agrega el modelo a <paramref name="b"/> transformado por <paramref name="m"/>. El vidrio toma <paramref name="glass"/>
        /// (HDR = encendido; por defecto el farol de la torre). Con <paramref name="glassOnly"/> agrega solo el vidrio (para la "Glow").
        /// </summary>
        public static void Bake(LowPolyMesh b, string model, Matrix4x4 m, Color? glass = null, bool glassOnly = false, Color? tint = null)
        {
            foreach (var p in Load(model))
            {
                bool g = p.IsGlass;
                if (glassOnly && !g) continue;
                Color color = g ? glass ?? TowerBuilder.LanternGlow : p.Color * (tint ?? Color.white);
                color.a = 1f;
                if (g) b.ClearDetail(); else b.SetDetail(DetailFor(p.Material, p.Color));
                var v = p.Vertices;
                var t = p.Triangles;
                for (int i = 0; i < t.Length; i += 3)
                    b.Tri(m.MultiplyPoint3x4(v[t[i]]), m.MultiplyPoint3x4(v[t[i + 1]]), m.MultiplyPoint3x4(v[t[i + 2]]), color);
            }
            b.ClearDetail();
        }

        /// <summary>Matriz que deja el modelo con la base centrada en el origen y <paramref name="height"/> m de alto, girado y movido.</summary>
        public static Matrix4x4 BaseFit(string model, float height, Vector3 offset, Quaternion rotation)
        {
            var bb = GetBounds(model);
            float k = height / Mathf.Max(1e-4f, bb.size.y);
            return Matrix4x4.TRS(offset, rotation, Vector3.one * k) * Matrix4x4.Translate(new Vector3(-bb.center.x, -bb.min.y, -bb.center.z));
        }

        // ---------------------------------------------------------------- FBX de varias piezas

        /// <summary>
        /// Agrega todas las piezas visibles del FBX a <paramref name="b"/>, transformadas por <paramref name="m"/>, respetando el pivot
        /// del modelo. <paramref name="recolor"/> (material, color) cambia el color de algunos materiales (toldo, tapa de libro); el
        /// detalle se elige con el color ya cambiado.
        /// </summary>
        public static void BakePieces(LowPolyMesh b, string model, Matrix4x4 m, Func<string, Color, Color> recolor = null,
            Func<string, bool> include = null)
        {
            foreach (var p in LoadPieces(model, include))
            {
                var v = p.Vertices;
                var t = p.Triangles;
                bool painted = p.VertexColors != null && p.VertexColors.Length == v.Length;
                for (int i = 0; i < t.Length; i += 3)
                {
                    Color own = painted ? p.VertexColors[t[i]] : p.Color;
                    own.a = 1f;
                    Color color = recolor != null ? recolor(p.Material, own) : own;
                    color.a = 1f;
                    b.SetDetail(DetailFor(p.Material, color));
                    b.Tri(m.MultiplyPoint3x4(v[t[i]]), m.MultiplyPoint3x4(v[t[i + 1]]), m.MultiplyPoint3x4(v[t[i + 2]]), color);
                }
            }
            b.ClearDetail();
        }

        /// <summary>Malla guardada de un FBX de varias piezas, con el mismo origen que el modelo (a diferencia de <see cref="PropMesh"/>).</summary>
        public static Mesh PiecesMesh(string model, string name, Func<string, Color, Color> recolor = null, Func<string, bool> include = null)
        {
            var b = new LowPolyMesh();
            BakePieces(b, model, Matrix4x4.identity, recolor, include);
            return MapBuilder.SaveMesh(b.Build(name));
        }

        // ---------------------------------------------------------------- linterna de Coco

        private static readonly Color ChainIron = new Color(0.2f, 0.2f, 0.23f);

        /// <summary>
        /// Linterna de Coco con la base en <paramref name="baseY"/> y <paramref name="height"/> m de alto, y una cadena de hierro de
        /// <paramref name="chain"/> m desde el tope (0 = sin cadena). <paramref name="glass"/>: color del vidrio (HDR = encendido).
        /// </summary>
        public static void CocoLanternInto(LowPolyMesh b, Vector3 at, float height, Color glass, float chain = 0f)
        {
            Bake(b, CocoLantern, BaseFit(CocoLantern, height, at, Quaternion.identity), glass);
            if (chain > 0.02f)
                b.Box(Matrix4x4.Translate(at + Vector3.up * (height + chain * 0.5f)), new Vector3(0.02f, chain, 0.02f), ChainIron);
        }

        /// <summary>Solo el vidrio de la linterna, un poco inflado (la "Glow" que se prende encima del vidrio apagado).</summary>
        public static void CocoGlassInto(LowPolyMesh b, Vector3 at, float height, Color glow)
        {
            var fit = BaseFit(CocoLantern, height, at, Quaternion.identity);
            var gb = GetBounds(CocoLantern, true);
            Vector3 c = fit.MultiplyPoint3x4(gb.center);
            var inflate = Matrix4x4.Translate(c) * Matrix4x4.Scale(Vector3.one * 1.06f) * Matrix4x4.Translate(-c);
            Bake(b, CocoLantern, inflate * fit, glow, true);
        }

        /// <summary>Altura del centro del vidrio sobre la base, para una linterna de <paramref name="height"/> m (luces y Glow).</summary>
        public static float CocoGlassCenterY(float height)
        {
            var bb = GetBounds(CocoLantern);
            var gb = GetBounds(CocoLantern, true);
            return (gb.center.y - bb.min.y) * height / Mathf.Max(1e-4f, bb.size.y);
        }

        /// <summary>Malla guardada de la linterna de Coco (origen en la base), con cadena opcional.</summary>
        public static Mesh CocoLanternMesh(string name, float height, Color glass, float chain = 0f)
        {
            var b = new LowPolyMesh();
            CocoLanternInto(b, Vector3.zero, height, glass, chain);
            return MapBuilder.SaveMesh(b.Build(name));
        }

        /// <summary>
        /// Malla guardada de un prop WHA cualquiera (origen en la base), escalada por eje (<paramref name="scale"/>, 1 = tamaño del FBX)
        /// y con el color multiplicado por <paramref name="tint"/>.
        /// </summary>
        public static Mesh PropMesh(string model, string name = null, Vector3? scale = null, Color? tint = null)
        {
            var bb = GetBounds(model);
            var b = new LowPolyMesh();
            var m = Matrix4x4.Scale(scale ?? Vector3.one) * Matrix4x4.Translate(new Vector3(-bb.center.x, -bb.min.y, -bb.center.z));
            Bake(b, model, m, null, false, tint);
            return MapBuilder.SaveMesh(b.Build(name ?? model));
        }
    }
}

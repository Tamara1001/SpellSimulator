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

        // ---------------------------------------------------------------- farol de cristal (luz24)

        private static readonly Color ChainIron = new Color(0.2f, 0.2f, 0.23f);
        private static readonly Color LanternGold = new Color(0.86f, 0.66f, 0.24f);
        private static readonly Color LanternGoldDark = new Color(0.62f, 0.44f, 0.14f);

        /// <summary>Medidas del farol de cristal relativas a su alto (luz24, Docs/Referencias/Faroles/farol_cristal_referencia.png).</summary>
        public static class CrystalLanternShape
        {
            /// <summary>Pie o remate abajo (fraccion del alto); el resto (U) es el cuerpo.</summary>
            public const float Foot = 0.1f;
            /// <summary>En fracciones de U: radio de la esfera de vidrio, altura de su centro sobre el pie, plato, banda y cono.</summary>
            public const float SphereRadius = 0.24f, SphereCenter = 0.29f, DishTop = 0.06f, DishRadius = 0.3f, BandBottom = 0.48f,
                ConeBottom = 0.55f, ConeTop = 0.86f, ConeRadius = 0.27f, RingRadius = 0.055f, RingTube = 0.013f;
            /// <summary>
            /// Lados del metal, de las piezas chicas (remate, collar) y de la esfera de vidrio (auditoría de modelos 2026-12-25: de ~950 a
            /// ~300 triángulos por farol). El vidrio usa la normal suavizada, así que se sigue viendo redondo.
            /// </summary>
            public const int Sides = 12, SmallSides = 6, GlassLon = 10, GlassLat = 6;

            public static float Body(float height) => height * (1f - Foot);
            public static float GlassCenterY(float height) => height * Foot + Body(height) * SphereCenter;
            public static float GlassRadius(float height) => Body(height) * SphereRadius;
        }

        /// <summary>
        /// Farol con la base en <paramref name="at"/> y <paramref name="height"/> m de alto, y una cadena de hierro de
        /// <paramref name="chain"/> m desde el aro (0 = sin cadena). luz24 (Tamara: «se debe sentir que tiene un círculo de cristal y se
        /// llena de luz adentro»): ya no es la linterna de Coco del FBX sino el farol de la referencia, armado acá: esfera de vidrio
        /// sobre un plato dorado, banda y tapa cónica dorada con collar y aro arriba; abajo, remate en gota si cuelga o un pie si se
        /// apoya. El vidrio va en la submalla de vidrio (<see cref="LowPolyMesh.BeginGlass"/>: material LanternGlass, transparente);
        /// <paramref name="glass"/> es la luz de adentro: HDR = encendido, sin HDR = apagado (vidrio solo).
        /// </summary>
        public static void CocoLanternInto(LowPolyMesh b, Vector3 at, float height, Color glass, float chain = 0f)
        {
            float u = CrystalLanternShape.Body(height), y0 = at.y + height * CrystalLanternShape.Foot;
            Matrix4x4 m = Matrix4x4.Translate(new Vector3(at.x, 0f, at.z));
            Color gold = LanternGold, dark = LanternGoldDark;
            const int sides = CrystalLanternShape.Sides, small = CrystalLanternShape.SmallSides;
            b.SetDetail(DetailClassifier.Metal);

            // Abajo: remate en gota (cuelga) o pie torneado (apoyado).
            float foot = height * CrystalLanternShape.Foot;
            if (chain > 0.02f)
            {
                Spike(b, m, foot * 0.35f, at.y + foot * 0.45f, at.y, small, gold);
                b.Frustum(m, foot * 0.35f, foot * 0.12f, at.y + foot * 0.45f, y0, small, gold, false);
            }
            else
            {
                b.Frustum(m, u * 0.13f, u * 0.13f, at.y, at.y + foot * 0.3f, 8, dark);
                b.Frustum(m, u * 0.09f, u * 0.07f, at.y + foot * 0.3f, y0, small, gold, false);
            }

            // Plato con labio, donde se apoya la esfera.
            float r = u * CrystalLanternShape.DishRadius;
            bool hangs = chain > 0.02f;   // apoyado, el pie tapa el fondo del plato
            b.Frustum(m, u * (hangs ? 0.1f : 0.06f), r, y0, y0 + u * CrystalLanternShape.DishTop, sides, gold, false, hangs);
            b.Frustum(m, r, r * 0.95f, y0 + u * CrystalLanternShape.DishTop, y0 + u * (CrystalLanternShape.DishTop + 0.015f), sides, dark, false);

            // Banda arriba de la esfera, tapa cónica, collar y aro. Sin las tapas que quedan adentro de otra pieza.
            float sr = u * CrystalLanternShape.SphereRadius, cy = y0 + u * CrystalLanternShape.SphereCenter;
            float bandY = y0 + u * CrystalLanternShape.BandBottom, coneY = y0 + u * CrystalLanternShape.ConeBottom;
            float bandR = Mathf.Sqrt(Mathf.Max(0f, sr * sr - (bandY - cy) * (bandY - cy)));
            float cr = u * CrystalLanternShape.ConeRadius, coneTop = y0 + u * CrystalLanternShape.ConeTop;
            b.Frustum(m, bandR, cr, bandY, coneY - u * 0.015f, sides, dark, false, true);
            b.Frustum(m, cr, cr, coneY - u * 0.015f, coneY, sides, gold, false);
            b.Frustum(m, cr, u * 0.03f, coneY, coneTop, sides, gold, false);
            b.Frustum(m, u * 0.045f, u * 0.04f, coneTop, coneTop + u * 0.03f, small, dark);
            float ringR = u * CrystalLanternShape.RingRadius, tube = u * CrystalLanternShape.RingTube;
            Torus(b, new Vector3(at.x, at.y + height - ringR - tube, at.z), ringR, tube, 8, 3, gold);
            b.ClearDetail();

            // Esfera de vidrio (submalla transparente) con la luz de adentro.
            b.BeginGlass();
            Sphere(b, new Vector3(at.x, cy, at.z), sr, CrystalLanternShape.GlassLon, CrystalLanternShape.GlassLat, glass.maxColorComponent > 1f ? glass : Color.black);
            b.EndGlass();

            if (chain > 0.02f)
                b.Box(Matrix4x4.Translate(at + Vector3.up * (height + chain * 0.5f)), new Vector3(0.02f, chain, 0.02f), ChainIron);
        }

        /// <summary>
        /// Luz encendida del farol (la "Glow" que se prende sobre el farol apagado): una esfera de vidrio apenas mas chica, con la luz
        /// <paramref name="glow"/> adentro. Su centro es el del vidrio, asi el pulso de TutorialLampGlow la hace crecer desde ahi.
        /// </summary>
        public static void CocoGlassInto(LowPolyMesh b, Vector3 at, float height, Color glow)
        {
            b.BeginGlass();
            Sphere(b, at + Vector3.up * CocoGlassCenterY(height), CrystalLanternShape.GlassRadius(height) * 0.97f,
                CrystalLanternShape.GlassLon, CrystalLanternShape.GlassLat, glow);
            b.EndGlass();
        }

        /// <summary>Altura del centro del vidrio sobre la base, para un farol de <paramref name="height"/> m (luces y Glow).</summary>
        public static float CocoGlassCenterY(float height) => CrystalLanternShape.GlassCenterY(height);

        /// <summary>Malla guardada del farol (origen en la base), con cadena opcional.</summary>
        public static Mesh CocoLanternMesh(string name, float height, Color glass, float chain = 0f)
        {
            var b = new LowPolyMesh();
            CocoLanternInto(b, Vector3.zero, height, glass, chain);
            return MapBuilder.SaveMesh(b.Build(name));
        }

        /// <summary>Esfera (lat-long) con las caras hacia afuera, abierta en el casquete de abajo (en el farol lo tapa el plato).</summary>
        private static void Sphere(LowPolyMesh b, Vector3 c, float radius, int lon, int lat, Color color)
        {
            Vector3 P(int i, int j)
            {
                float th = Mathf.PI * i / lat, ph = Mathf.PI * 2f * j / lon;
                return c + new Vector3(Mathf.Cos(ph) * Mathf.Sin(th), -Mathf.Cos(th), Mathf.Sin(ph) * Mathf.Sin(th)) * radius;
            }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    Vector3 p00 = P(i, j), p10 = P(i + 1, j), p11 = P(i + 1, j + 1), p01 = P(i, j + 1);
                    if (i > 0) OutTri(b, p00, p10, p11, c, color);
                    if (i < lat - 1) OutTri(b, p00, p11, p01, c, color);
                    else OutTri(b, p00, p10, p01, c, color);
                }
        }

        /// <summary>Punta hacia abajo: abanico desde (0, <paramref name="tipY"/>) hasta el anillo de radio <paramref name="radius"/> en <paramref name="y"/>.</summary>
        private static void Spike(LowPolyMesh b, Matrix4x4 m, float radius, float y, float tipY, int sides, Color color)
        {
            Vector3 P(int i) { float a = i * Mathf.PI * 2f / sides; return m.MultiplyPoint3x4(new Vector3(Mathf.Cos(a) * radius, y, Mathf.Sin(a) * radius)); }
            Vector3 tip = m.MultiplyPoint3x4(new Vector3(0f, tipY, 0f)), inside = m.MultiplyPoint3x4(new Vector3(0f, y, 0f));
            for (int i = 0; i < sides; i++) OutTri(b, tip, P(i), P(i + 1), inside, color);
        }

        /// <summary>Toro vertical (plano XY) de radio <paramref name="radius"/> y tubo <paramref name="tube"/>: el aro de arriba.</summary>
        private static void Torus(LowPolyMesh b, Vector3 c, float radius, float tube, int segments, int sides, Color color)
        {
            Vector3 Ring(int s) { float a = Mathf.PI * 2f * s / segments; return c + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * radius; }
            Vector3 P(int s, int k)
            {
                float a = Mathf.PI * 2f * s / segments, t = Mathf.PI * 2f * k / sides;
                Vector3 out1 = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                return c + out1 * (radius + Mathf.Cos(t) * tube) + Vector3.forward * (Mathf.Sin(t) * tube);
            }
            for (int s = 0; s < segments; s++)
                for (int k = 0; k < sides; k++)
                {
                    Vector3 mid = (Ring(s) + Ring(s + 1)) * 0.5f;
                    OutTri(b, P(s, k), P(s + 1, k), P(s + 1, k + 1), mid, color);
                    OutTri(b, P(s, k), P(s + 1, k + 1), P(s, k + 1), mid, color);
                }
        }

        /// <summary>Triangulo con la cara de frente (normal de Unity) mirando lejos de <paramref name="inside"/>.</summary>
        private static void OutTri(LowPolyMesh b, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 inside, Color color)
        {
            Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
            if (n.sqrMagnitude < 1e-14f) return;
            if (Vector3.Dot(n, (p0 + p1 + p2) / 3f - inside) >= 0f) b.Tri(p0, p1, p2, color);
            else b.Tri(p0, p2, p1, color);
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

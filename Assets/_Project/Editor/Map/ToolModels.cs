using UnityEditor;
using UnityEngine;
using SpellSimulator.Core;
using SpellSimulator.World;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// plumas19 (Tamara: «que sean todas plumas, mucho más lindas»): los cinco grosores son plumas de mojar (SM_Pluma_Fina, _Media,
    /// _Gruesa, _Cincel, _Cartel, de Tools/Blender/WHA/plumas19.py) con un tubito de tinta que se vacía (InkIndicator con el pivote
    /// abajo: PhysicalTool lo escala con la tinta). Si falta el FBX nuevo queda el de antes y, si falta ese, la malla por código.
    /// Modelos de las herramientas y el tintero (lowpoly, en metros). Reemplazan los cilindros escalados: pluma de
    /// plumin con un cristal que muestra la tinta, pincel con virola y cerdas, goma con envoltorio, trapo doblado y
    /// tinteros (FIJO de piedra / PORTATIL de vidrio con corcho, ver MakeInkwell). Eje Y a lo largo de la herramienta: la punta de la pluma y el pincel mira a -Y;
    /// la de la goma y el trapo, a +Y (igual que antes, para no tocar el agarre).
    /// </summary>
    public static class ToolModels
    {
        private static readonly Color Gold = new Color(0.9f, 0.72f, 0.3f);
        private static readonly Color Silver = new Color(0.75f, 0.77f, 0.82f);

        public static void Apply(Material body)
        {
            EnsureTierTemplates();
            foreach (var tool in Object.FindObjectsByType<PhysicalTool>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                switch (BaseName(tool.name))
                {
                    case "Pen": Pen(tool.gameObject, body); break;
                    case "Pencil": Pencil(tool.gameObject, body); break;
                    case "Brush": Brush(tool.gameObject, body); break;
                    case "FlatBrush": FlatBrush(tool.gameObject, body); break;
                    case "BigBrush": BigBrush(tool.gameObject, body); break;
                    case "Eraser": Eraser(tool.gameObject, body); break;
                    case "Rag": Rag(tool.gameObject, body); break;
                }
            }
            // El tintero plantilla del campo (del que se clonan los de la torre) es FIJO; el resto conserva su configuracion.
            var template = GameObject.Find("Inkwell");
            if (template != null && template.GetComponent<World.Inkwell>() != null) MakeInkwell(template, body, InkKind.Normal, false);
            foreach (var well in Object.FindObjectsByType<World.Inkwell>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (well.gameObject != template) Inkwell(well.gameObject, body, well.Kind, well.Portable);
        }

        // ---------------------------------------------------------------- cinco modelos de pluma/pincel

        /// <summary>Nombre sin el sufijo «_alto_indice» de los clones de las mesas (Pen_85_3 = Pen).</summary>
        private static string BaseName(string n) => System.Text.RegularExpressions.Regex.Replace(n, @"_\d+_\d+$", "");

        /// <summary>Nombre de la herramienta de plantilla de cada indice de BrushRules.Catalog (0 pluma fina ... 4 brocha).</summary>
        public static readonly string[] TierNames = { "Pen", "Pencil", "Brush", "FlatBrush", "BigBrush" };

        /// <summary>
        /// Lapiz, pincel plano y brocha son clones de la pluma / el pincel del campo (mismo PhysicalTool) con BrushTier: asi existen como
        /// plantillas para las mesas y el restocker. Si ya estan, no se recrean.
        /// </summary>
        private static void EnsureTierTemplates()
        {
            var pen = GameObject.Find("Pen");
            var brush = GameObject.Find("Brush");
            Ensure("Pencil", pen, 1);
            Ensure("FlatBrush", brush != null ? brush : pen, 3);
            Ensure("BigBrush", brush != null ? brush : pen, 4);
            if (brush != null) Ensure("Brush", brush, 2);
        }

        private static void Ensure(string name, GameObject source, int tier)
        {
            if (source == null) return;
            var go = GameObject.Find(name);
            if (go == null)
            {
                go = Object.Instantiate(source, source.transform.position + new Vector3(0.05f * tier, 0f, 0.15f), source.transform.rotation);
                go.name = name;
                var respawn = go.GetComponent<Respawnable>();
                if (respawn != null) Object.DestroyImmediate(respawn);
                go.AddComponent<Respawnable>();
                Undo.RegisterCreatedObjectUndo(go, name);
            }
            var component = go.GetComponent<BrushTier>();
            if (component == null) component = go.AddComponent<BrushTier>();
            component.Configure(tier);
            EditorUtility.SetDirty(component);
        }

        /// <summary>Lapiz de madera hexagonal (8 mm): cuerpo naranja con bandas, punta de grafito, virola de plata y goma rosa.</summary>
        private static void Pencil(GameObject go, Material body)
        {
            if (FromKit(go, body, "SM_Pluma_Media", "ToolPencil", 0.011f, 0.226f, -0.006f, new Vector3(0f, -0.118f, 0f), level: true)) return;
            if (FromKit(go, body, "SM_ToolPencil", "ToolPencil", 0.011f, 0.226f, -0.006f, new Vector3(0f, -0.118f, 0f))) return;
            var b = new LowPolyMesh();
            var paint = new Color(0.93f, 0.6f, 0.18f);
            b.Frustum(Matrix4x4.identity, 0.0007f, 0.0028f, -0.118f, -0.106f, 6, new Color(0.2f, 0.2f, 0.24f), false);         // grafito
            b.Frustum(Matrix4x4.identity, 0.0028f, 0.0074f, -0.106f, -0.082f, 6, new Color(0.88f, 0.7f, 0.46f), false);        // madera afilada
            b.Frustum(Matrix4x4.identity, 0.0074f, 0.0074f, -0.082f, 0.07f, 6, paint, false);                                  // cuerpo hexagonal
            foreach (float y in new[] { -0.082f, 0.05f })
                b.Frustum(Matrix4x4.identity, 0.0079f, 0.0079f, y, y + 0.006f, 6, new Color(0.62f, 0.2f, 0.16f), false);       // bandas
            b.Frustum(Matrix4x4.identity, 0.0078f, 0.0078f, 0.07f, 0.09f, 8, Silver, false);                                    // virola
            b.Frustum(Matrix4x4.identity, 0.008f, 0.008f, 0.076f, 0.0795f, 8, new Color(0.55f, 0.57f, 0.62f), false);           // surco
            b.Frustum(Matrix4x4.identity, 0.0068f, 0.0064f, 0.09f, 0.106f, 8, new Color(0.93f, 0.62f, 0.66f), true);            // goma
            Setup(go, body, b, "ToolPencil", 0.011f, 0.226f, -0.006f, new Vector3(0f, -0.118f, 0f));
            var window = new LowPolyMesh();
            window.Frustum(Matrix4x4.identity, 0.0081f, 0.0081f, -0.03f, 0.02f, 6, Color.white, false);
            AddIndicator(go, window, "ToolPencilInk");
        }

        /// <summary>Pincel redondo (20 mm): cerdas con panza, virola de plata y mango laqueado verde azulado con un anillo dorado.</summary>
        private static void Brush(GameObject go, Material body)
        {
            if (FromKit(go, body, "SM_Pluma_Gruesa", "ToolBrush", 0.011f, 0.272f, -0.004f, new Vector3(0f, -0.14f, 0f), level: true)) return;
            if (FromKit(go, body, "SM_ToolBrush", "ToolBrush", 0.011f, 0.272f, -0.004f, new Vector3(0f, -0.14f, 0f))) return;
            var b = new LowPolyMesh();
            var lacquer = new Color(0.16f, 0.45f, 0.5f);
            var hair = new Color(0.22f, 0.09f, 0.08f);
            b.Frustum(Matrix4x4.identity, 0.0004f, 0.0092f, -0.14f, -0.09f, 8, hair, false);          // cerdas hasta la panza
            b.Frustum(Matrix4x4.identity, 0.0092f, 0.0078f, -0.09f, -0.068f, 8, hair, false);         // panza
            b.Frustum(Matrix4x4.identity, 0.0078f, 0.0074f, -0.068f, -0.03f, 8, Silver, false);       // virola
            b.Frustum(Matrix4x4.identity, 0.0066f, 0.0056f, -0.03f, 0.12f, 8, lacquer, false);        // mango
            b.Frustum(Matrix4x4.identity, 0.0068f, 0.0068f, 0.0f, 0.007f, 8, Gold, false);            // anillo
            b.Frustum(Matrix4x4.identity, 0.0058f, 0.0036f, 0.12f, 0.132f, 8, Gold, true);
            Setup(go, body, b, "ToolBrush", 0.011f, 0.272f, -0.004f, new Vector3(0f, -0.14f, 0f));
            var window = new LowPolyMesh();
            window.Frustum(Matrix4x4.identity, 0.0094f, 0.0094f, -0.125f, -0.075f, 8, Color.white, false);
            AddIndicator(go, window, "ToolBrushInk");
        }

        /// <summary>Pincel plano (40 mm): cerdas planas claras, virola rectangular y mango azul laqueado.</summary>
        private static void FlatBrush(GameObject go, Material body)
        {
            if (FromKit(go, body, "SM_Pluma_Cincel", "ToolFlatBrush", 0.019f, 0.31f, 0.006f, new Vector3(0f, -0.144f, 0f), level: true)) return;
            if (FromKit(go, body, "SM_ToolFlatBrush", "ToolFlatBrush", 0.019f, 0.31f, 0.006f, new Vector3(0f, -0.144f, 0f))) return;
            var b = new LowPolyMesh();
            var lacquer = new Color(0.22f, 0.36f, 0.68f);
            var bristle = new Color(0.9f, 0.82f, 0.62f);
            b.Box(Matrix4x4.TRS(new Vector3(0f, -0.112f, 0f), Quaternion.identity, Vector3.one), new Vector3(0.036f, 0.044f, 0.009f), bristle);
            b.Box(Matrix4x4.TRS(new Vector3(0f, -0.139f, 0f), Quaternion.identity, Vector3.one), new Vector3(0.032f, 0.01f, 0.006f), new Color(0.3f, 0.2f, 0.16f));
            b.Box(Matrix4x4.TRS(new Vector3(0f, -0.072f, 0f), Quaternion.identity, Vector3.one), new Vector3(0.04f, 0.034f, 0.014f), Silver);
            b.Frustum(Matrix4x4.identity, 0.0105f, 0.0085f, -0.056f, -0.04f, 8, Silver, false);       // cuello
            b.Frustum(Matrix4x4.identity, 0.0085f, 0.0068f, -0.04f, 0.15f, 8, lacquer, false);        // mango
            b.Frustum(Matrix4x4.identity, 0.0088f, 0.0088f, 0.04f, 0.048f, 8, Gold, false);
            b.Frustum(Matrix4x4.identity, 0.007f, 0.004f, 0.15f, 0.162f, 8, Gold, true);
            Setup(go, body, b, "ToolFlatBrush", 0.019f, 0.31f, 0.006f, new Vector3(0f, -0.144f, 0f));
            var window = new LowPolyMesh();
            window.Box(Matrix4x4.TRS(new Vector3(0f, -0.112f, 0f), Quaternion.identity, Vector3.one), new Vector3(0.038f, 0.034f, 0.011f), Color.white);
            AddIndicator(go, window, "ToolFlatBrushInk");
        }

        /// <summary>Brocha (80 mm): cabeza ancha de cerdas, virola de metal con remaches y mango grueso laqueado rojo.</summary>
        private static void BigBrush(GameObject go, Material body)
        {
            if (FromKit(go, body, "SM_Pluma_Cartel", "ToolBigBrush", 0.038f, 0.34f, 0.028f, new Vector3(0f, -0.145f, 0f), level: true)) return;
            if (FromKit(go, body, "SM_ToolBigBrush", "ToolBigBrush", 0.038f, 0.34f, 0.028f, new Vector3(0f, -0.145f, 0f))) return;
            var b = new LowPolyMesh();
            var lacquer = new Color(0.74f, 0.24f, 0.26f);
            var bristle = new Color(0.92f, 0.84f, 0.62f);
            b.Box(Matrix4x4.TRS(new Vector3(0f, -0.108f, 0f), Quaternion.identity, Vector3.one), new Vector3(0.078f, 0.058f, 0.018f), bristle);
            b.Box(Matrix4x4.TRS(new Vector3(0f, -0.14f, 0f), Quaternion.identity, Vector3.one), new Vector3(0.07f, 0.01f, 0.014f), new Color(0.35f, 0.26f, 0.18f));
            b.Box(Matrix4x4.TRS(new Vector3(0f, -0.05f, 0f), Quaternion.identity, Vector3.one), new Vector3(0.084f, 0.046f, 0.024f), Silver);
            foreach (float x in new[] { -0.03f, 0.03f })
                b.Frustum(Matrix4x4.TRS(new Vector3(x, -0.05f, -0.0125f), Quaternion.Euler(-90f, 0f, 0f), Vector3.one), 0.0045f, 0.0045f, 0f, 0.003f, 6, Gold, true); // remaches
            b.Frustum(Matrix4x4.identity, 0.016f, 0.0125f, -0.03f, -0.005f, 8, Silver, false);        // cuello
            b.Frustum(Matrix4x4.identity, 0.0125f, 0.0095f, -0.005f, 0.18f, 8, lacquer, false);       // mango grueso
            b.Frustum(Matrix4x4.identity, 0.0132f, 0.0132f, 0.06f, 0.07f, 8, Gold, false);
            b.Frustum(Matrix4x4.identity, 0.0098f, 0.0098f, 0.18f, 0.196f, 8, new Color(0.45f, 0.14f, 0.16f), true);
            Setup(go, body, b, "ToolBigBrush", 0.038f, 0.34f, 0.028f, new Vector3(0f, -0.145f, 0f));
            var window = new LowPolyMesh();
            window.Box(Matrix4x4.TRS(new Vector3(0f, -0.108f, 0f), Quaternion.identity, Vector3.one), new Vector3(0.08f, 0.046f, 0.02f), Color.white);
            AddIndicator(go, window, "ToolBigBrushInk");
        }

        // ---------------------------------------------------------------- piezas

        private static void Pen(GameObject go, Material body)
        {
            // Pluma clásica de mojar (elección de Tamara; la de Coco queda como easter egg, ver Docs/Arte/modelos_escritura.md).
            if (FromKit(go, body, "SM_Pluma_Fina", "ToolPen", 0.011f, 0.205f, 0.001f, new Vector3(0f, -0.1f, 0f), level: true)) return;
            if (FromKit(go, body, "SM_ToolDipPen", "ToolPen", 0.011f, 0.205f, 0.001f, new Vector3(0f, -0.1f, 0f))) return;
            var b = new LowPolyMesh();
            var wood = new Color(0.27f, 0.13f, 0.32f);
            b.Frustum(Matrix4x4.identity, 0.0012f, 0.0055f, -0.1f, -0.078f, 6, Silver, false);              // plumin
            b.Frustum(Matrix4x4.identity, 0.0068f, 0.0068f, -0.078f, -0.056f, 8, Gold, false);               // virola
            b.Frustum(Matrix4x4.identity, 0.0065f, 0.0088f, -0.056f, 0.088f, 8, wood, false);                // cuerpo
            foreach (float y in new[] { -0.056f, 0.01f, 0.07f })
                b.Frustum(Matrix4x4.identity, 0.0092f, 0.0092f, y, y + 0.004f, 8, Gold, false);              // anillos
            b.Frustum(Matrix4x4.identity, 0.0088f, 0.0035f, 0.088f, 0.102f, 8, Gold, true);                  // remate
            Setup(go, body, b, "ToolPen", 0.011f, 0.205f, 0.001f, new Vector3(0f, -0.1f, 0f));

            // Cristal de tinta (se tiñe segun lo que queda).
            var window = new LowPolyMesh();
            window.Frustum(Matrix4x4.identity, 0.0098f, 0.0098f, -0.03f, 0.02f, 8, Color.white, false);
            AddIndicator(go, window, "ToolPenInk");
        }

        private static void Eraser(GameObject go, Material body)
        {
            if (FromKit(go, body, "SM_ToolEraser", "ToolEraser", 0.022f, 0.085f, 0.001f, new Vector3(0f, 0.044f, 0f), false)) return;
            var b = new LowPolyMesh();
            var pink = new Color(0.93f, 0.62f, 0.66f);
            b.Frustum(Matrix4x4.identity, 0.02f, 0.02f, -0.04f, 0.03f, 8, pink, false, true);
            b.Frustum(Matrix4x4.identity, 0.0212f, 0.0212f, -0.04f, 0.0f, 8, new Color(0.9f, 0.88f, 0.8f), false); // envoltorio
            b.Frustum(Matrix4x4.identity, 0.0214f, 0.0214f, -0.025f, -0.017f, 8, new Color(0.3f, 0.4f, 0.65f), false);
            b.Frustum(Matrix4x4.identity, 0.02f, 0.015f, 0.03f, 0.042f, 8, pink, true);
            Setup(go, body, b, "ToolEraser", 0.022f, 0.085f, 0.001f, new Vector3(0f, 0.044f, 0f));
        }

        private static void Rag(GameObject go, Material body)
        {
            if (FromKit(go, body, "SM_ToolRag", "ToolRag", 0.055f, 0.06f, 0.025f, new Vector3(0f, 0.05f, 0f), false)) return;
            var b = new LowPolyMesh();
            var cloth = new Color(0.92f, 0.87f, 0.74f);
            b.Box(Matrix4x4.TRS(new Vector3(0f, 0.01f, 0f), Quaternion.identity, Vector3.one), new Vector3(0.11f, 0.02f, 0.09f), cloth);
            b.Box(Matrix4x4.TRS(new Vector3(0f, 0.026f, 0f), Quaternion.Euler(0f, 22f, 0f), Vector3.one), new Vector3(0.1f, 0.02f, 0.08f), Color.Lerp(cloth, Color.white, 0.2f));
            b.Box(Matrix4x4.TRS(new Vector3(0f, 0.04f, 0f), Quaternion.Euler(0f, -14f, 0f), Vector3.one), new Vector3(0.08f, 0.018f, 0.07f), cloth);
            b.Box(Matrix4x4.TRS(new Vector3(0f, 0.0105f, 0.046f), Quaternion.identity, Vector3.one), new Vector3(0.11f, 0.012f, 0.004f), new Color(0.3f, 0.45f, 0.7f));
            Setup(go, body, b, "ToolRag", 0.055f, 0.06f, 0.025f, new Vector3(0f, 0.05f, 0f));
        }

        // ---------------------------------------------------------------- tinteros

        private static readonly Color StoneLight = new Color(0.68f, 0.64f, 0.57f);
        private static readonly Color StoneDark = new Color(0.48f, 0.45f, 0.41f);
        private static readonly Color Brass = new Color(0.78f, 0.6f, 0.28f);
        private static readonly Color Glaze = new Color(0.16f, 0.13f, 0.2f);
        private static readonly Color GlassTint = new Color(0.74f, 0.84f, 0.88f);
        private static readonly Color CorkColor = new Color(0.66f, 0.49f, 0.31f);
        private static readonly Color Leather = new Color(0.45f, 0.27f, 0.15f);
        private static readonly Color LeatherDark = new Color(0.32f, 0.18f, 0.1f);
        private static readonly Color Quill = new Color(0.95f, 0.93f, 0.86f);

        private const string GlowMaterialPath = "Assets/_Project/Materials/InkwellGlow.mat";

        /// <summary>
        /// Configura un tintero (clase y familia, via SerializedObject porque los campos son privados) y le arma el modelo:
        /// FIJO = mueble pesado de piedra, kinematico; PORTATIL = frasco chico con corcho y etiqueta de cuero, con fisica.
        /// </summary>
        public static void MakeInkwell(GameObject go, Material body, InkKind kind, bool portable)
        {
            var well = go.GetComponent<World.Inkwell>();
            if (well != null)
            {
                var so = new SerializedObject(well);
                so.FindProperty("kind").enumValueIndex = (int)kind;
                so.FindProperty("portable").boolValue = portable;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            Inkwell(go, body, kind, portable);
        }

        private static void Inkwell(GameObject go, Material body, InkKind kind, bool portable)
        {
            var old = go.transform.Find("InkwellGlow");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            if (portable) PortableInkwell(go, body, kind);
            else FixedInkwell(go, body, kind);
        }

        /// <summary>
        /// Tintero FIJO: pedestal octogonal de piedra (dos escalones con fleje y remaches de laton), un tintero grande de
        /// ceramica esmaltada con boca de laton y la tinta a ras, y una pluma de ganso clavada. ~20 cm de ancho: se lee como mueble.
        /// </summary>
        private static void FixedInkwell(GameObject go, Material body, InkKind kind)
        {
            // FBX de Escritura/ (zócalo, olla esmaltada, boca con tinta, portaplumas y pluma de ganso); si falta, la malla por código.
            // Primero el liviano (370 triángulos en vez de 1812, livianos.py): es mobiliario, nadie lo tiene en la mano.
            string model = "SM_InkwellFixed" + kind;
            if (HasKit(model + "_Liviano")) model += "_Liviano";
            if (ReadKit(model, out var kit, out _)) { FinishFixedInkwell(go, body, kit, kind); return; }
            var b = new LowPolyMesh();
            Matrix4x4 id = Matrix4x4.identity;
            Color ink = InkKindInfo.Color(kind);
            b.Frustum(id, 0.1f, 0.096f, 0f, 0.026f, 8, StoneDark, true, true);                // zocalo
            b.Frustum(id, 0.0975f, 0.0975f, 0.016f, 0.021f, 8, Brass, false);                 // fleje
            b.Frustum(id, 0.084f, 0.078f, 0.026f, 0.042f, 8, StoneLight, true);              // escalon
            b.Frustum(id, 0.056f, 0.066f, 0.042f, 0.074f, 8, Glaze, false);                  // panza del tintero
            b.Frustum(id, 0.066f, 0.05f, 0.074f, 0.09f, 8, Glaze, false);                    // hombro
            b.Frustum(id, 0.054f, 0.054f, 0.09f, 0.098f, 8, Brass, true);                    // boca de laton
            b.Frustum(id, 0.043f, 0.043f, 0.098f, 0.1f, 8, ink, true);                       // tinta a ras
            // Cuatro remaches de laton en el zocalo.
            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 22.5f) * Mathf.Deg2Rad;
                var at = new Vector3(Mathf.Cos(a) * 0.099f, 0.008f, Mathf.Sin(a) * 0.099f);
                b.Box(Matrix4x4.TRS(at, Quaternion.Euler(0f, -i * 90f - 22.5f, 0f), Vector3.one), new Vector3(0.006f, 0.008f, 0.012f), Brass);
            }
            // Pluma de ganso clavada en la tinta, inclinada hacia afuera.
            Matrix4x4 quill = Matrix4x4.TRS(new Vector3(0.012f, 0.094f, 0.004f), Quaternion.Euler(8f, 0f, -18f), Vector3.one);
            b.Frustum(quill, 0.0028f, 0.0018f, 0f, 0.17f, 5, Quill, true);
            b.Box(quill * Matrix4x4.TRS(new Vector3(0.008f, 0.12f, 0f), Quaternion.Euler(0f, 0f, -4f), Vector3.one), new Vector3(0.016f, 0.1f, 0.0025f), Quill);
            b.Box(quill * Matrix4x4.TRS(new Vector3(-0.005f, 0.13f, 0f), Quaternion.Euler(0f, 0f, 3f), Vector3.one), new Vector3(0.01f, 0.08f, 0.0022f), Color.Lerp(Quill, StoneLight, 0.35f));
            FinishFixedInkwell(go, body, b, kind);
        }

        /// <summary>Malla, collider (0,2 m de alto aunque la pluma del FBX suba a 0,26) y cuerpo kinematico del tintero fijo.</summary>
        private static void FinishFixedInkwell(GameObject go, Material body, LowPolyMesh b, InkKind kind)
        {
            var rb = go.GetComponent<Rigidbody>();
            SetMesh(go, body, b, "InkwellFixed" + kind);
            var capsule = go.GetComponent<CapsuleCollider>();
            if (capsule != null)
            {
                capsule.direction = 1;
                capsule.radius = 0.1f;
                capsule.height = 0.2f;
                capsule.center = new Vector3(0f, 0.1f, 0f);
            }
            if (rb != null)
            {
                rb.mass = 12f;
                rb.isKinematic = true;   // mobiliario: no se empuja con fisica
            }
        }

        /// <summary>
        /// Tintero PORTATIL: frasco chico redondeado (la mitad de abajo muestra la tinta de su clase), corcho y una etiqueta
        /// de cuero colgada del cuello. Se distinguen sin color: Poderosa = anillos emisivos + banda dorada + estrella en la
        /// etiqueta; Resistente = ondas grabadas en el vidrio y una gota sobre el corcho; Normal = liso.
        /// </summary>
        private static void PortableInkwell(GameObject go, Material body, InkKind kind)
        {
            Color ink = InkKindInfo.Color(kind);
            // FBX de Escritura/ (Normal redondo, Poderoso octogonal con oro, Resistente calabaza); si falta, la malla por código.
            if (ReadKit("SM_InkwellPortable" + kind, out var kit, out _)) { FinishPortableInkwell(go, body, kit, kind, ink); return; }
            var b = new LowPolyMesh();
            Matrix4x4 id = Matrix4x4.identity;
            Color glass = Color.Lerp(GlassTint, ink, 0.18f);
            b.Frustum(id, 0.026f, 0.034f, 0f, 0.008f, 10, ink, false, true);                 // base redondeada
            b.Frustum(id, 0.034f, 0.036f, 0.008f, 0.04f, 10, ink, false);                     // tinta
            b.Frustum(id, 0.036f, 0.031f, 0.04f, 0.054f, 10, glass, false);                   // vidrio vacio
            b.Frustum(id, 0.031f, 0.015f, 0.054f, 0.064f, 10, glass, false);                  // hombro
            b.Frustum(id, 0.013f, 0.013f, 0.064f, 0.075f, 8, glass, false);                   // cuello
            b.Frustum(id, 0.0165f, 0.0165f, 0.073f, 0.078f, 8, glass, true);                  // labio
            b.Frustum(id, 0.0145f, 0.0128f, 0.078f, 0.097f, 8, CorkColor, true);              // corcho
            b.Frustum(id, 0.0142f, 0.0142f, 0.066f, 0.069f, 8, LeatherDark, false);           // cordon
            // Etiqueta de cuero colgando del cordon (al costado +X).
            Matrix4x4 tag = Matrix4x4.TRS(new Vector3(0.039f, 0.046f, 0f), Quaternion.Euler(0f, 0f, 6f), Vector3.one);
            b.Box(Matrix4x4.TRS(new Vector3(0.026f, 0.063f, 0f), Quaternion.Euler(0f, 0f, -52f), Vector3.one), new Vector3(0.0025f, 0.02f, 0.0025f), LeatherDark);
            b.Box(tag, new Vector3(0.004f, 0.026f, 0.02f), Leather);

            switch (kind)
            {
                case InkKind.Powerful:
                    b.Frustum(id, 0.0168f, 0.0168f, 0.0705f, 0.0735f, 8, Gold, false);        // banda dorada en el cuello
                    // Estrella de cuatro puntas en la etiqueta.
                    b.Box(tag * Matrix4x4.TRS(new Vector3(0.0025f, 0f, 0f), Quaternion.Euler(45f, 0f, 0f), Vector3.one), new Vector3(0.002f, 0.012f, 0.004f), Gold);
                    b.Box(tag * Matrix4x4.TRS(new Vector3(0.0025f, 0f, 0f), Quaternion.Euler(-45f, 0f, 0f), Vector3.one), new Vector3(0.002f, 0.012f, 0.004f), Gold);
                    break;
                case InkKind.Resistant:
                    // Ondas grabadas: dos aros finos claros sobre la tinta.
                    Color wave = Color.Lerp(ink, Color.white, 0.6f);
                    b.Frustum(id, 0.0368f, 0.0368f, 0.017f, 0.0195f, 10, wave, false);
                    b.Frustum(id, 0.0368f, 0.0368f, 0.027f, 0.0295f, 10, wave, false);
                    // Gota sobre el corcho (bulbo + punta) y otra gotita en la etiqueta.
                    b.Frustum(id, 0.006f, 0.0075f, 0.097f, 0.101f, 6, ink, false);
                    b.Frustum(id, 0.0075f, 0f, 0.101f, 0.115f, 6, ink, false);
                    b.Frustum(tag * Matrix4x4.Translate(new Vector3(0.0028f, -0.004f, 0f)), 0.0045f, 0f, 0f, 0.01f, 5, wave, false, true);
                    break;
            }
            FinishPortableInkwell(go, body, b, kind, ink);
        }

        /// <summary>Malla, anillos emisivos (solo Poderosa), collider y fisica del tintero portatil.</summary>
        private static void FinishPortableInkwell(GameObject go, Material body, LowPolyMesh b, InkKind kind, Color ink)
        {
            var rb = go.GetComponent<Rigidbody>();
            SetMesh(go, body, b, "InkwellPortable" + kind);
            if (kind == InkKind.Powerful) AddGlowRing(go, ink);
            var capsule = go.GetComponent<CapsuleCollider>();
            if (capsule != null)
            {
                capsule.direction = 1;
                capsule.radius = 0.037f;
                capsule.height = 0.1f;
                capsule.center = new Vector3(0f, 0.05f, 0f);
            }
            if (rb != null)
            {
                rb.mass = 0.3f;
                rb.isKinematic = false;
            }
        }

        /// <summary>Destello de la tinta poderosa: dos anillos con material emisivo alrededor de la panza (hijo sin collider).</summary>
        private static void AddGlowRing(GameObject go, Color ink)
        {
            var ring = new LowPolyMesh();
            Color c = Color.Lerp(ink, Color.white, 0.25f);
            ring.Frustum(Matrix4x4.identity, 0.0372f, 0.0372f, 0.03f, 0.036f, 10, c, false);
            ring.Frustum(Matrix4x4.identity, 0.0372f, 0.0372f, 0.012f, 0.0155f, 10, c, false);
            var child = new GameObject("InkwellGlow");
            child.transform.SetParent(go.transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = MapBuilder.SaveMesh(ring.Build("InkwellGlowRing"));
            var renderer = child.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(GlowMaterialPath) ?? CreateGlowMaterial(ink);
        }

        private static Material CreateGlowMaterial(Color ink)
        {
            Color bright = Color.Lerp(ink, Color.white, 0.3f);
            return SimpleLitMaterials.Create(GlowMaterialPath, "InkwellGlow", bright, bright * 2.2f);   // auditoría M3: Simple Lit emisivo
        }

        // ---------------------------------------------------------------- FBX del kit de escritura (KI-191)

        /// <summary>
        /// Arma la herramienta con su FBX de Escritura/ (mismo origen y ejes que la malla por codigo, ver Docs/Arte/modelos_escritura.md:
        /// colliders y RaycastTool no cambian). El hijo InkIndicator del FBX pasa a ser la ventana de tinta. False (y queda la malla por
        /// codigo) si falta el FBX o, cuando <paramref name="needsInk"/>, su InkIndicator.
        /// </summary>
        private static bool FromKit(GameObject go, Material body, string model, string meshName, float radius, float height, float centerY, Vector3 tip, bool needsInk = true, bool level = false)
        {
            if (!ReadKit(model, out var b, out var window)) return false;
            if (needsInk && window == null)
            {
                Debug.LogWarning($"[ToolModels] {model} no trae InkIndicator: queda la malla por codigo");
                return false;
            }
            Setup(go, body, b, meshName, radius, height, centerY, tip);
            if (window != null) AddIndicator(go, window, meshName + "Ink", level);
            AddResting(go, model, meshName);
            return true;
        }

        /// <summary>
        /// Malla liviana para cuando nadie tiene la herramienta en la mano (FBX <c>*_Reposo</c>, Tools/Blender/WHA/livianos.py): queda puesta
        /// en la escena y <see cref="RestingModel"/> pone la completa mientras alguien la sostiene. Sin ese FBX queda siempre la completa.
        /// </summary>
        private static void AddResting(GameObject go, string model, string meshName)
        {
            var resting = go.GetComponent<RestingModel>();
            if (!HasKit(model + "_Reposo") || !ReadKit(model + "_Reposo", out var light, out _))
            {
                if (resting != null) Object.DestroyImmediate(resting);
                return;
            }
            if (resting == null) resting = go.AddComponent<RestingModel>();
            var filter = go.GetComponent<MeshFilter>();
            Mesh inHand = filter.sharedMesh;
            filter.sharedMesh = MapBuilder.SaveMesh(light.Build(meshName + "_Reposo"));
            resting.Configure(filter.sharedMesh, inHand);
            EditorUtility.SetDirty(resting);
        }

        private static bool HasKit(string model) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{WhaProps.Folder}/{WhaProps.Writing}{model}.fbx") != null;

        /// <summary>
        /// Lee un FBX de Escritura/ en espacio de su raiz: todas las piezas visibles en <paramref name="body"/> (color de vertice o del
        /// material, detalle segun el material como WhaProps) y la pieza InkIndicator, en blanco, en <paramref name="window"/>.
        /// Quedan afuera los cascos _Tinta (el contorno lo da el pase InkOutline) y los F_/COL_/SLOT_.
        /// </summary>
        private static bool ReadKit(string model, out LowPolyMesh body, out LowPolyMesh window)
        {
            body = null;
            window = null;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>($"{WhaProps.Folder}/{WhaProps.Writing}{model}.fbx");
            if (go == null)
            {
                Debug.LogWarning($"[ToolModels] sin {model}.fbx: queda la malla por codigo");
                return false;
            }
            var parts = new LowPolyMesh();
            LowPolyMesh ink = null;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                string n = mf.name;
                if (n.EndsWith("_Tinta", System.StringComparison.Ordinal) || n.StartsWith("F_", System.StringComparison.Ordinal)
                    || n.StartsWith("COL_", System.StringComparison.Ordinal) || n.StartsWith("SLOT_", System.StringComparison.Ordinal)) continue;
                var mesh = mf.sharedMesh;
                if (mesh == null) continue;
                if (!mesh.isReadable)
                {
                    Debug.LogWarning($"[ToolModels] {model} no es legible (reimportar, WhaModelImportRules): queda la malla por codigo");
                    return false;
                }
                bool isInk = n == "InkIndicator";
                LowPolyMesh target = isInk ? (ink ??= new LowPolyMesh()) : parts;
                Matrix4x4 toRoot = go.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                var v = mesh.vertices;
                var vc = mesh.colors;
                bool painted = vc != null && vc.Length == v.Length;
                var renderer = mf.GetComponent<MeshRenderer>();
                var mats = renderer != null ? renderer.sharedMaterials : new Material[0];
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var mat = s < mats.Length ? mats[s] : null;
                    Color baseColor = mat != null && mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor")
                                    : mat != null && mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.gray;
                    var t = mesh.GetTriangles(s);
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        Color c = isInk ? Color.white : painted ? vc[t[i]] : baseColor;
                        c.a = 1f;
                        if (!isInk) target.SetDetail(WhaProps.DetailFor(mat != null ? mat.name : "", c));
                        target.Tri(toRoot.MultiplyPoint3x4(v[t[i]]), toRoot.MultiplyPoint3x4(v[t[i + 1]]), toRoot.MultiplyPoint3x4(v[t[i + 2]]), c);
                    }
                    target.ClearDetail();
                }
            }
            body = parts;
            window = ink;
            return true;
        }

        // ---------------------------------------------------------------- utilidades

        private static void SetMesh(GameObject go, Material body, LowPolyMesh model, string name)
        {
            go.transform.localScale = Vector3.one;
            go.GetComponent<MeshFilter>().sharedMesh = MapBuilder.SaveMesh(model.Build(name));
            go.GetComponent<MeshRenderer>().sharedMaterial = body;
        }

        private static void Setup(GameObject go, Material body, LowPolyMesh model, string name, float radius, float height, float centerY, Vector3 tip)
        {
            SetMesh(go, body, model, name);
            var capsule = go.GetComponent<CapsuleCollider>();
            if (capsule != null)
            {
                capsule.direction = 1;
                capsule.radius = radius;
                capsule.height = height;
                capsule.center = new Vector3(0f, centerY, 0f);
            }
            var rayOrigin = go.transform.Find("RaycastTool");
            if (rayOrigin != null) rayOrigin.localPosition = tip;
        }

        /// <summary>
        /// Ventana de tinta (se tiñe por MaterialPropertyBlock). Con <paramref name="level"/> es la columna de un tubito: el pivote va
        /// abajo de todo y PhysicalTool.inkLevel la escala en Y con la tinta que queda (plumas19).
        /// </summary>
        private static void AddIndicator(GameObject go, LowPolyMesh model, string name, bool level = false)
        {
            var old = go.transform.Find("InkIndicator");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var child = new GameObject("InkIndicator");
            child.transform.SetParent(go.transform, false);
            var mesh = model.Build(name);
            if (level)
            {
                var v = mesh.vertices;
                float bottom = float.MaxValue;
                for (int i = 0; i < v.Length; i++) bottom = Mathf.Min(bottom, v[i].y);
                for (int i = 0; i < v.Length; i++) v[i].y -= bottom;
                mesh.vertices = v;
                mesh.RecalculateBounds();
                child.transform.localPosition = new Vector3(0f, bottom, 0f);
            }
            child.AddComponent<MeshFilter>().sharedMesh = MapBuilder.SaveMesh(mesh);
            // Material claro tenible por MaterialPropertyBlock (el del lapiz original).
            var renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/InkIndicator.mat") ?? CreateIndicatorMaterial();
            var tool = go.GetComponent<PhysicalTool>();
            var so = new SerializedObject(tool);
            so.FindProperty("inkIndicator").objectReferenceValue = renderer;
            so.FindProperty("inkLevel").objectReferenceValue = level ? child.transform : null;
            so.ApplyModifiedProperties();
        }

        private static Material CreateIndicatorMaterial()
        {
            // Auditoría M3: Simple Lit mate (PhysicalTool lo tiñe por MaterialPropertyBlock en _BaseColor).
            return SimpleLitMaterials.Create(SimpleLitMaterials.InkIndicatorPath, "InkIndicator", new Color(0.12f, 0.08f, 0.06f));
        }
    }
}

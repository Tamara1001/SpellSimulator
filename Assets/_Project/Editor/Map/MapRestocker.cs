using TMPro;
using UnityEditor;
using UnityEngine;
using SpellSimulator.Canvas;
using SpellSimulator.Core;
using SpellSimulator.World;
using ValleyShape = SpellSimulator.World.Map.ValleyShape;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Cuatro puestos al aire libre en la entrada del Archivo (Docs/Archivo/ARCHIVO_PLAN.md): la «Tienda de plumas» (cinco lapiceros con plumas
    /// reales de cada tamaño), el «Almacen de lienzos» (nueve pilas de lienzos reales), el puesto de tintas (frascos portatiles) y el de sellos
    /// (estampas S, M y L). Todo lo que se exhibe es un objeto real que se agarra y se repone (<see cref="DisplayStock"/>, <see cref="CanvasPile"/>).
    /// La logica de sacar pinceles y lienzos a medida sigue en un solo <see cref="CanvasRestocker"/> (raiz «Restocker»). La estructura de cada puesto es un FBX WHA (Muebles/SM_Tienda_*) con colliders de primitiva; el jugador se para del lado -Z de cada puesto
    /// (marco local: frente -Z, fondo +Z) y los puestos se giran para mirar hacia la torre.
    /// </summary>
    public static class MapRestocker
    {
        private const string RootName = "Restocker";
        private static readonly Quaternion Lying = Quaternion.Euler(90f, 0f, 0f);

        /// <summary>Centro del Archivo en el mundo (XZ). Ver ValleyShape (Archivo r 9) y Docs/MAPA_FLUJO_PLAN.md §18.</summary>
        public static readonly Vector2 ArchiveCenter = ValleyShape.ArchiveCenter;
        /// <summary>
        /// Bazar sur (Docs/MAPA_TIENDAS_PLAN.md, aprobado 2026-12-06): arco de r 18,6 m al sur del Archivo,
        /// detras de la calle del bazar (el camino fuego-tierra), con el frente de cada puesto mirando al centro. De oeste a este: taller
        /// (WorkshopLayout, a -123,8), plumas, lienzos, tintas, sellos y runas.
        /// </summary>
        private static readonly Vector2 PenShopLocal = new Vector2(-4.72f, -17.99f);
        private static readonly Vector2 CanvasShopLocal = new Vector2(0.68f, -18.59f);
        private static readonly Vector2 InkShopLocal = new Vector2(6.02f, -17.60f);
        private static readonly Vector2 StampShopLocal = new Vector2(9.30f, -16.11f);
        private static readonly Vector2 RuneShopLocal = new Vector2(12.23f, -14.02f);
        private const float PenShopYaw = 14.7f, CanvasShopYaw = -2.1f, InkShopYaw = -18.9f, StampShopYaw = -30f;
        private const float RuneShopYaw = -41.1f;

        /// <summary>Pose en el mundo de la tienda de runas (misma cuenta que Shop).</summary>
        public static Vector3 RuneShopPosition => MapBuilder.Ground(ArchiveCenter.x + RuneShopLocal.x, ArchiveCenter.y + RuneShopLocal.y);
        public static Quaternion RuneShopRotation => Quaternion.Euler(0f, 180f + RuneShopYaw, 0f);
        /// <summary>Donde van las runas sueltas, la placa de presion y el pedestal del oro: delante de la tienda de runas (entre el puesto y la calle).</summary>
        public static Vector3 RuneDemoPosition { get { Vector3 p = RuneShopPosition + RuneShopRotation * new Vector3(0f, 0f, -2.6f); return MapBuilder.Ground(p.x, p.z); } }
        /// <summary>Giro del grupo de runas sueltas: +Z local hacia el centro del Archivo (el frente del puesto).</summary>
        public static Quaternion RuneDemoRotation => RuneShopRotation * Quaternion.Euler(0f, 180f, 0f);

        private const float CounterTop = 0.93f;

        private static TMP_FontAsset SignFont => SpellSimulator.EditorTools.FontBuilder.LoadBookFont();

        private struct Palette
        {
            public Material wood, darkWood, plank, metal, brass, cream, board, cloudA, cloudB, lantern, leather, teal, green, blue, signBoard;
        }

        // Material estilizado (StylizedLit) y malla de la linterna de Coco para el farol de cada puesto.
        private static Material litMaterial;
        private static Mesh ShopLanternMesh;

        public static void Build(Transform map, Vector3 towerOrigin, Material material)
        {
            litMaterial = material;
            ShopLanternMesh = null;
            PaintedPrimitives.Reset();
            var old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            var paper = GameObject.Find("PaperCanvas");
            PhysicalTool pen = null;
            foreach (var t in Object.FindObjectsByType<PhysicalTool>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.Kind == PhysicalTool.ToolKind.Pen && t.GetComponentInParent<CanvasRestocker>() == null) { pen = t; break; }
            if (paper == null || pen == null)
            {
                Debug.LogWarning("[MapRestocker] faltan PaperCanvas o una pluma de plantilla: no se arman los puestos.");
                return;
            }

            var p = new Palette
            {
                wood = CanvasFrameMaterials.Solid("ShopWoodV2", new Color(0.46f, 0.31f, 0.19f)),   // madera del Archivo (columnas y vigas), no mas amarillenta
                darkWood = CanvasFrameMaterials.Solid("ShopDarkWoodV2", new Color(0.30f, 0.20f, 0.12f)),
                plank = CanvasFrameMaterials.Solid("ShopPlankV2", new Color(0.58f, 0.42f, 0.26f)),
                metal = CanvasFrameMaterials.Solid("ShopMetal", new Color(0.62f, 0.62f, 0.66f)),
                brass = CanvasFrameMaterials.Solid("ShopBrass", new Color(0.86f, 0.66f, 0.25f)),
                cream = CanvasFrameMaterials.Solid("ShopCream", new Color(0.95f, 0.9f, 0.76f)),
                board = CanvasFrameMaterials.Solid("ShopBoard", new Color(0.16f, 0.26f, 0.22f)),
                cloudA = CanvasFrameMaterials.Solid("ShopClothRed", new Color(0.72f, 0.24f, 0.28f)),
                cloudB = CanvasFrameMaterials.Solid("ShopClothCreamV2", new Color(0.95f, 0.91f, 0.80f)),
                lantern = CanvasFrameMaterials.Solid("ShopLantern", new Color(1f, 0.82f, 0.4f)),
                leather = CanvasFrameMaterials.Solid("CanvasCoverLeather", new Color(0.36f, 0.2f, 0.26f)),
                teal = CanvasFrameMaterials.Solid("ShopTeal", new Color(0.2f, 0.55f, 0.62f)),
                green = CanvasFrameMaterials.Solid("ShopGreen", new Color(0.3f, 0.66f, 0.36f)),
                blue = CanvasFrameMaterials.Solid("ShopClothBlue", new Color(0.24f, 0.4f, 0.7f)),
                signBoard = CanvasFrameMaterials.Solid("ShopSignBoard", CanvasDesigns.SignBoard),   // textos24: madera clara de los carteles
            };

            var root = new GameObject(RootName);
            root.transform.SetParent(map, false);
            root.transform.position = MapBuilder.Ground(ArchiveCenter.x, ArchiveCenter.y);
            var component = root.AddComponent<CanvasRestocker>();

            Transform penShop = Shop(root.transform, "Tienda de plumas", PenShopLocal, PenShopYaw);
            Transform canvasShop = Shop(root.transform, "Almacen de lienzos", CanvasShopLocal, CanvasShopYaw);
            Transform inkShop = Shop(root.transform, "Puesto de tintas", InkShopLocal, InkShopYaw);
            Transform stampShop = Shop(root.transform, "Puesto de sellos", StampShopLocal, StampShopYaw);
            Transform runeShop = Shop(root.transform, "Tienda de runas", RuneShopLocal, RuneShopYaw);
            ClearVegetation(map, penShop.position, canvasShop.position, inkShop.position, stampShop.position, runeShop.position);

            // Una plantilla desactivada por pincel del catalogo, clonada de la herramienta del campo con su modelo propio (sin Respawnable).
            var penTemplates = new PhysicalTool[BrushRules.Catalog.Length];
            var tipDepths = new float[penTemplates.Length];
            for (int i = 0; i < penTemplates.Length; i++)
            {
                var source = GameObject.Find(ToolModels.TierNames[Mathf.Min(i, ToolModels.TierNames.Length - 1)]);
                if (source == null || !source.TryGetComponent(out PhysicalTool _))
                {
                    Debug.LogWarning("[MapRestocker] falta la herramienta de plantilla " + ToolModels.TierNames[i] + ": no se arman los puestos.");
                    Object.DestroyImmediate(root);
                    return;
                }
                var clone = Object.Instantiate(source, root.transform);
                clone.name = ToolModels.TierNames[i] + "Template";
                foreach (var r in clone.GetComponentsInChildren<Respawnable>(true)) Object.DestroyImmediate(r);
                if (!clone.TryGetComponent(out BrushTier tier)) tier = clone.AddComponent<BrushTier>();
                tier.Configure(i);
                clone.transform.localPosition = Vector3.zero;
                clone.SetActive(false);
                penTemplates[i] = clone.GetComponent<PhysicalTool>();
                var tip = clone.transform.Find("RaycastTool");
                tipDepths[i] = tip != null ? Mathf.Max(0.05f, -tip.localPosition.y) : 0.1f;
            }

            // ---- Tienda de plumas: cinco lapiceros, cada uno con sus plumas reales (se agarran y se reponen) ----
            // Toldos: crema con un acento apagado por puesto (el color viene en cada FBX).
            Frame(penShop, "Plumas", "PLUMAS", p);   // plumas19: ya no hay pinceles
            TMP_Text brushReadout = Note(penShop, "Shop_Note_Pens", "<b>Agarrá la que quieras</b>\nse repone sola");
            Color[] cupColors =
            {
                new Color(0.78f, 0.3f, 0.3f), new Color(0.3f, 0.5f, 0.78f), new Color(0.35f, 0.65f, 0.4f), new Color(0.85f, 0.65f, 0.25f), new Color(0.6f, 0.38f, 0.7f),
            };
            int[] cupCounts = { 5, 5, 5, 4, 3 };
            for (int i = 0; i < BrushRules.Catalog.Length; i++)
            {
                BrushSpec b = BrushRules.Catalog[i];
                float x = -1.0f + i * 0.5f;
                PenCup(penShop, i, penTemplates[i], tipDepths[i], cupCounts[Mathf.Min(i, cupCounts.Length - 1)], new Vector3(x, CounterTop, -0.2f), cupColors[i % cupColors.Length]);
                Plaque(penShop, p, $"Plaque{i}", new Vector3(x, 0.62f, -0.556f), $"{b.name}\n{Mathf.RoundToInt(b.widthMeters * 1000f)} mm", 0.44f);
            }
            Transform brushOut = Anchor(penShop, "BrushOutput", new Vector3(0f, CounterTop + 0.14f, -0.42f), Quaternion.identity);

            // ---- Almacen de lienzos ----
            const float canvasShopWidth = 6.5f, canvasCounterWidth = 3.9f;
            Frame(canvasShop, "Lienzos", "LIENZOS Y LIBRETAS", p, canvasShopWidth, canvasCounterWidth);
            Note(canvasShop, "Shop_Note_Canvas", "<b>Agarrá el que quieras</b>\nse repone solo");
            PaperRolls(canvasShop, p);
            Piles(canvasShop, component, p, canvasShopWidth, canvasCounterWidth);
            Transform canvasOut = Anchor(canvasShop, "CanvasOutput", new Vector3(-0.6f, 1.3f, -0.95f), Quaternion.Euler(0f, 180f, 0f));

            // ---- Puesto de tintas: frascos portatiles reales (E los guarda como cartucho de 5 usos) ----
            var wellSource = GameObject.Find("Inkwell");
            if (wellSource != null && wellSource.TryGetComponent(out MeshRenderer wellRenderer))
                InkStall(inkShop, p, root.transform, wellSource, wellRenderer.sharedMaterial);

            // ---- Puesto de sellos: estampas vacias S, M, L, XL y XXL ----
            StampStall(stampShop, p, root.transform);
            RuneStall(runeShop, p, root.transform, material);
            // El portico «TIENDAS» sobre el camino sur se saco (KI-199, Tamara): la flecha «Tiendas» del poste del Archivo alcanza.

            component.Configure(penTemplates, paper, p.leather, brushOut, canvasOut, null, brushReadout);
            EditorUtility.SetDirty(component);
            Undo.RegisterCreatedObjectUndo(root, RootName);
        }

        // ---------------------------------------------------------------- estructura comun del puesto

        private static Transform Shop(Transform root, string name, Vector2 local, float yaw)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            Vector3 world = MapBuilder.Ground(ArchiveCenter.x + local.x, ArchiveCenter.y + local.y);
            // El frente del puesto es -Z local; con guinada 180 el frente mira a +Z mundo (hacia la torre, de donde llega el jugador).
            go.transform.SetPositionAndRotation(world, Quaternion.Euler(0f, 180f + yaw, 0f));
            return go.transform;
        }

        /// <summary>
        /// Mostrador, trastienda, postes, toldo y cartel (malla SM_Tienda_<paramref name="model"/>, que tiene que medir lo mismo que
        /// <paramref name="width"/>), sus colliders, el farol y el texto del cartel.
        /// </summary>
        private static void Frame(Transform shop, string model, string title, Palette p, float width = 2.8f, float counterWidth = -1f,
            System.Func<string, Color, Color> recolor = null, string meshName = null)
        {
            if (counterWidth < 0f) counterWidth = width - 0.2f;
            Mesh mesh = WhaProps.PiecesMesh(WhaProps.Furniture + "SM_Tienda_" + model, "Shop_Frame_" + (meshName ?? model), recolor);
            MapBuilder.Place("Frame", shop, mesh, litMaterial, shop.position, shop.rotation);

            Blocker(shop, PrimitiveType.Cube, "Counter", new Vector3(0f, 0.45f, -0.3f), new Vector3(counterWidth, 0.9f, 0.5f));
            Blocker(shop, PrimitiveType.Cube, "CounterTop", new Vector3(0f, 0.915f, -0.3f), new Vector3(counterWidth + 0.12f, 0.03f, 0.62f));
            Blocker(shop, PrimitiveType.Cube, "BackWall", new Vector3(0f, 1.2f, 0.5f), new Vector3(width, 2.4f, 0.08f));

            foreach (float x in new[] { -(width * 0.5f - 0.02f), width * 0.5f - 0.02f })
            {
                Blocker(shop, PrimitiveType.Cylinder, "PostFront", new Vector3(x, 1.2f, -0.62f), new Vector3(0.1f, 1.2f, 0.1f));
                Blocker(shop, PrimitiveType.Cylinder, "PostBack", new Vector3(x, 1.35f, 0.5f), new Vector3(0.1f, 1.35f, 0.1f));
            }

            // Si el mostrador no ocupa todo el frente (bahias laterales), postes extra que las separan.
            if (counterWidth < width - 0.5f)
                foreach (float x in new[] { -(counterWidth * 0.5f + 0.06f), counterWidth * 0.5f + 0.06f })
                    Blocker(shop, PrimitiveType.Cylinder, "PostBay", new Vector3(x, 1.2f, -0.62f), new Vector3(0.1f, 1.2f, 0.1f));

            // Farol: cadena y esfera calida (sin luz real: cuesta en Quest).
            // Linterna de Coco (modelo WHA, A2) con su cadena, en el material estilizado del mapa.
            ShopLanternMesh ??= WhaProps.CocoLanternMesh("Shop_Lantern", 0.3f, TowerBuilder.LanternGlow, 0.12f);
            MapBuilder.Place("Lantern", shop, ShopLanternMesh, litMaterial, shop.TransformPoint(new Vector3(width * 0.5f - 0.4f, 1.98f, -0.55f)), shop.rotation);

            // Nombre sobre el cartel colgante del modelo (tablero oscuro de 1,5 x 0,3 con marco de latón, cara a z -0,82). textos24: como los
            // demás carteles, tinta oscura sobre una cara de madera clara (antes letras doradas sobre la madera oscura).
            Part(shop, PrimitiveType.Cube, "SignFace", p.signBoard, new Vector3(0f, 1.94f, -0.824f), new Vector3(1.42f, 0.24f, 0.008f));
            Text(shop, "SignText", new Vector3(0f, 1.94f, -0.832f), "<b>" + title + "</b>", 0.095f, CanvasDesigns.SignInk, null, new Vector2(1.34f, 0.2f));
        }

        /// <summary>Solo el collider de una pieza solida del puesto (lo que se ve es la malla «Frame»).</summary>
        private static void Blocker(Transform parent, PrimitiveType type, string name, Vector3 local, Vector3 size)
        {
            var go = Part(parent, type, name, null, local, size, solid: true);
            Object.DestroyImmediate(go.GetComponent<MeshRenderer>());
            Object.DestroyImmediate(go.GetComponent<MeshFilter>());
        }

        // ---------------------------------------------------------------- tienda de plumas

        /// <summary>
        /// Un lapicero de ceramica con <paramref name="count"/> plumas REALES paradas (punta abajo, inclinadas hacia afuera): se agarran como cualquier pluma y el
        /// hueco repone otra (<see cref="DisplayStock"/>). Cuanto mas grueso el pincel, mas grande el lapicero.
        /// </summary>
        private static void PenCup(Transform shop, int index, PhysicalTool template, float tipDepth, int count, Vector3 baseLocal, Color cupColor)
        {
            var cup = new GameObject("Cup" + index);
            cup.transform.SetParent(shop, false);
            cup.transform.localPosition = baseLocal;
            Material cupMat = CanvasFrameMaterials.Solid("ShopCup" + index, cupColor);
            Material cream = CanvasFrameMaterials.Solid("ShopCream", new Color(0.95f, 0.9f, 0.76f));
            Material dark = CanvasFrameMaterials.Solid("ShopCupInside", new Color(0.12f, 0.08f, 0.07f));
            float rc = 0.09f + 0.018f * index;
            Part(cup.transform, PrimitiveType.Cylinder, "Body", cupMat, new Vector3(0f, 0.085f, 0f), new Vector3(rc * 2f, 0.085f, rc * 2f));
            Part(cup.transform, PrimitiveType.Cylinder, "Band", cream, new Vector3(0f, 0.065f, 0f), new Vector3(rc * 2f + 0.006f, 0.012f, rc * 2f + 0.006f));
            Part(cup.transform, PrimitiveType.Cylinder, "Rim", cream, new Vector3(0f, 0.172f, 0f), new Vector3(rc * 2f + 0.014f, 0.003f, rc * 2f + 0.014f));
            Part(cup.transform, PrimitiveType.Cylinder, "Mouth", dark, new Vector3(0f, 0.1745f, 0f), new Vector3(rc * 2f - 0.02f, 0.002f, rc * 2f - 0.02f));

            const float tilt = 7f;
            float ring = rc * 0.55f;
            var slots = new Transform[count];
            for (int k = 0; k < count; k++)
            {
                float a = (k / (float)count + index * 0.07f) * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                slots[k] = Anchor(cup.transform, "Slot" + k, dir * ring + new Vector3(0f, 0.04f + tipDepth * Mathf.Cos(tilt * Mathf.Deg2Rad), 0f),
                    Quaternion.AngleAxis(tilt, Vector3.Cross(Vector3.up, dir)));
            }
            var stock = cup.AddComponent<DisplayStock>();
            stock.Configure(template.gameObject, slots);
            EditorUtility.SetDirty(stock);
        }

        // ---------------------------------------------------------------- puesto de tintas

        /// <summary>Tres bandejas de frascos (normal, poderosa, resistente): cada frasco es un tintero portatil real; con E se guarda como cartucho y se repone.</summary>
        private static void InkStall(Transform shop, Palette p, Transform templateParent, GameObject wellSource, Material body)
        {
            Frame(shop, "Tintas", "TINTAS", p);
            Note(shop, "Shop_Note_Ink", "<b>Agarrá un frasco</b>\nse guarda como cartucho");
            // Estante del fondo con frascos grandes de adorno.
            Part(shop, PrimitiveType.Cube, "JarShelf", p.darkWood, new Vector3(0f, 1.3f, 0.38f), new Vector3(2.3f, 0.04f, 0.2f));
            Part(shop, PrimitiveType.Cube, "JarBracketL", p.darkWood, new Vector3(-1.05f, 1.22f, 0.4f), new Vector3(0.04f, 0.14f, 0.16f));
            Part(shop, PrimitiveType.Cube, "JarBracketR", p.darkWood, new Vector3(1.05f, 1.22f, 0.4f), new Vector3(0.04f, 0.14f, 0.16f));
            for (int i = 0; i < 9; i++)
            {
                Color c = InkKindInfo.Color((InkKind)(i % 3));
                float x = -1.0f + i * 0.25f;
                Part(shop, PrimitiveType.Cylinder, "Jar" + i, CanvasFrameMaterials.Solid("ShopJarInk" + (i % 3), c), new Vector3(x, 1.38f, 0.38f), new Vector3(0.1f, 0.06f, 0.1f));
                Part(shop, PrimitiveType.Cylinder, "JarNeck" + i, p.cream, new Vector3(x, 1.45f, 0.38f), new Vector3(0.04f, 0.02f, 0.04f));
            }

            string[] labels = { "Tinta\nla de siempre", "Poderosa\n×2,5 de potencia", "Resistente\nsirve bajo el agua" };
            for (int kind = 0; kind < 3; kind++)
            {
                var template = Object.Instantiate(wellSource, templateParent);
                template.name = "Ink" + (InkKind)kind + "Template";
                foreach (var r in template.GetComponentsInChildren<Respawnable>(true)) Object.DestroyImmediate(r);
                ToolModels.MakeInkwell(template, body, (InkKind)kind, true);
                template.transform.localPosition = Vector3.zero;
                template.SetActive(false);

                float x = -0.85f + kind * 0.85f;
                Transform[] slots = Tray(shop, p, "InkTray" + kind, x, 0.62f, 3, 0.19f);
                var stockOwner = new GameObject("InkStock" + kind);
                stockOwner.transform.SetParent(shop, false);
                var stock = stockOwner.AddComponent<DisplayStock>();
                stock.Configure(template, slots);
                EditorUtility.SetDirty(stock);
                Plaque(shop, p, "InkPlaque" + kind, new Vector3(x, 0.62f, -0.556f), labels[kind], 0.7f);
            }
        }

        // ---------------------------------------------------------------- puesto de sellos

        /// <summary>Sellos S, M y L en el mostrador y XL y XXL en peanas delante del mostrador.</summary>
        private static void StampStall(Transform shop, Palette p, Transform templateParent)
        {
            // SM_Tienda_Sellos mide 6,4 m (distribucion anterior al bazar sur); este puesto mide 2,8: mismo modelo que el de runas con toldo ocre.
            var ochre = new Color(0.8f, 0.62f, 0.3f);
            Frame(shop, "Runas", "SELLOS", p, recolor: (material, color) => material.StartsWith("WHA_ClothSlate") ? ochre : color, meshName: "Sellos");
            // textos24: la T es de PC; en VR el grimorio cuelga del cinturón (DeviceText cambia el texto en el juego).
            Note(shop, "Shop_Note_Stamps", "<b>Se cargan con un glifo</b>\ndesde el grimorio [T]", "<b>Se cargan con un glifo</b>\ndesde el grimorio del cinturón");
            (string id, string label, float x, int count, float spacing, float width)[] rows =
            {
                ("Stamp_S_0", "Sello S\n8 cm", -0.92f, 3, 0.14f, 0.52f),
                ("Stamp_M_1", "Sello M\n20 cm", -0.12f, 2, 0.3f, 0.76f),
                ("Stamp_L_2", "Sello L\n34 cm", 0.78f, 1, 0.3f, 0.5f),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                var source = GameObject.Find(rows[i].id);
                if (source == null) { Debug.LogWarning("[MapRestocker] falta la estampa " + rows[i].id + ": el puesto de sellos queda incompleto."); continue; }
                var template = Object.Instantiate(source, templateParent);
                template.name = "Stamp" + i + "Template";
                foreach (var r in template.GetComponentsInChildren<Respawnable>(true)) Object.DestroyImmediate(r);
                template.transform.localPosition = Vector3.zero;
                template.SetActive(false);
                Object.DestroyImmediate(source);

                Transform[] slots = Tray(shop, p, "StampTray" + i, rows[i].x, rows[i].width, rows[i].count, rows[i].spacing);
                var stockOwner = new GameObject("StampStock" + i);
                stockOwner.transform.SetParent(shop, false);
                var stock = stockOwner.AddComponent<DisplayStock>();
                stock.Configure(template, slots);
                EditorUtility.SetDirty(stock);
                Plaque(shop, p, "StampPlaque" + i, new Vector3(rows[i].x, 0.62f, -0.556f), rows[i].label, 0.5f);
            }

            (string id, string label, Vector3 daisPos, Vector3 daisSize, Vector3 plaquePos)[] floorStamps =
            {
                ("Stamp_XL_3", "Sello XL\n70 cm", new Vector3(-1.0f, 0.06f, -1.6f), new Vector3(1.0f, 0.12f, 1.0f), new Vector3(-1.0f, 0.3f, -2.15f)),
                ("Stamp_XXL_4", "Sello XXL\n140 cm", new Vector3(0.7f, 0.06f, -2.0f), new Vector3(1.6f, 0.12f, 1.6f), new Vector3(0.7f, 0.3f, -2.85f)),
            };
            for (int k = 0; k < floorStamps.Length; k++)
            {
                var source = GameObject.Find(floorStamps[k].id);
                if (source == null) { Debug.LogWarning("[MapRestocker] falta la estampa " + floorStamps[k].id + ": el puesto de sellos queda incompleto."); continue; }
                var template = Object.Instantiate(source, templateParent);
                template.name = "Stamp" + (3 + k) + "Template";
                foreach (var r in template.GetComponentsInChildren<Respawnable>(true)) Object.DestroyImmediate(r);
                template.transform.localPosition = Vector3.zero;
                template.SetActive(false);
                Object.DestroyImmediate(source);

                // La peana se apoya en el terreno bajo SU huella (el piso del bazar tiene pendiente: a la altura del pivote del puesto
                // quedaba enterrada, y el sello XL/XXL con ella; KI-185): arriba, 0,12 m sobre el punto mas alto; abajo, bajo el mas bajo.
                (float low, float high) = GroundUnder(shop, floorStamps[k].daisPos, floorStamps[k].daisSize);
                float daisTop = high + floorStamps[k].daisSize.y, daisBottom = low - 0.05f;
                Vector3 daisPos = new Vector3(floorStamps[k].daisPos.x, (daisTop + daisBottom) * 0.5f, floorStamps[k].daisPos.z);
                Vector3 daisSize = new Vector3(floorStamps[k].daisSize.x, daisTop - daisBottom, floorStamps[k].daisSize.z);
                Part(shop, PrimitiveType.Cube, "StampDais" + k, p.darkWood, daisPos, daisSize, null, true);
                Transform slot = Anchor(shop, "StampDais" + k + "_Slot", new Vector3(floorStamps[k].daisPos.x, daisTop + 0.001f, floorStamps[k].daisPos.z), Quaternion.identity);
                var stockOwner = new GameObject("StampStock" + (3 + k));
                stockOwner.transform.SetParent(shop, false);
                var stock = stockOwner.AddComponent<DisplayStock>();
                stock.Configure(template, new[] { slot });
                EditorUtility.SetDirty(stock);
                float plaqueGround = GroundUnder(shop, floorStamps[k].plaquePos, new Vector3(0.6f, 0f, 0.02f)).high;
                Plaque(shop, p, "StampPlaque" + (3 + k), floorStamps[k].plaquePos + Vector3.up * plaqueGround, floorStamps[k].label, 0.6f);
            }
        }

        // ---------------------------------------------------------------- tienda de runas

        /// <summary>Runas de piedra, metal y oro en bandejas: 3 de piedra, 2 de metal y 1 de oro; se dibujan, se golpean y se reponen solas.</summary>
        private static void RuneStall(Transform shop, Palette p, Transform templateParent, Material material)
        {
            Frame(shop, "Runas", "RUNAS", p);
            Note(shop, "Shop_Note_Runes", "<b>Dibujale un glifo y golpeala</b>\nse repone sola");
            (RuneKind kind, string label, float x, int count, float spacing, float width)[] rows =
            {
                (RuneKind.Stone, "Runa de piedra\n26 cm", -0.85f, 3, 0.3f, 0.95f),
                (RuneKind.Metal, "Runa de metal\n30 cm", 0.05f, 2, 0.36f, 0.75f),
                (RuneKind.Gold, "Runa de oro\n18 cm", 0.8f, 1, 0.3f, 0.4f),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                var template = MapContraptions.CreateRune(rows[i].kind, "Rune" + i + "Template", shop.position, material);
                if (template == null) { Debug.LogWarning("[MapRestocker] no se pudo crear la runa " + rows[i].kind + ": la tienda de runas queda incompleta."); continue; }
                template.transform.SetParent(templateParent, true);
                foreach (var r in template.GetComponentsInChildren<Respawnable>(true)) Object.DestroyImmediate(r);
                template.transform.localPosition = Vector3.zero;
                template.SetActive(false);

                Transform[] slots = Tray(shop, p, "RuneTray" + i, rows[i].x, rows[i].width, rows[i].count, rows[i].spacing);
                var stockOwner = new GameObject("RuneStock" + i);
                stockOwner.transform.SetParent(shop, false);
                var stock = stockOwner.AddComponent<DisplayStock>();
                stock.Configure(template, slots);
                EditorUtility.SetDirty(stock);
                Plaque(shop, p, "RunePlaque" + i, new Vector3(rows[i].x, 0.62f, -0.556f), rows[i].label, 0.5f);
            }
        }

        /// <summary>Bandeja baja de madera sobre el mostrador con <paramref name="count"/> huecos en fila; devuelve los huecos.</summary>
        private static Transform[] Tray(Transform shop, Palette p, string name, float x, float width, int count, float spacing)
        {
            const float height = 0.05f;
            Part(shop, PrimitiveType.Cube, name, p.darkWood, new Vector3(x, CounterTop + height * 0.5f, -0.3f), new Vector3(width, height, 0.36f));
            Part(shop, PrimitiveType.Cube, name + "_Inlay", p.cream, new Vector3(x, CounterTop + height + 0.001f, -0.3f), new Vector3(width - 0.06f, 0.002f, 0.3f));
            var slots = new Transform[count];
            for (int k = 0; k < count; k++)
                slots[k] = Anchor(shop, name + "_Slot" + k, new Vector3(x + (k - (count - 1) * 0.5f) * spacing, CounterTop + height + 0.002f, -0.3f), Quaternion.identity);
            return slots;
        }

        // ---------------------------------------------------------------- almacen de lienzos

        private static void PaperRolls(Transform shop, Palette p)
        {
            // Estante a la izquierda con rollos de papel (se ve el circulo de la punta) y cintas de colores.
            Part(shop, PrimitiveType.Cube, "RollShelf", p.darkWood, new Vector3(-0.85f, 1.3f, 0.34f), new Vector3(1.1f, 0.04f, 0.3f));
            Color[] ribbons = { new Color(0.78f, 0.3f, 0.3f), new Color(0.3f, 0.5f, 0.78f), new Color(0.85f, 0.65f, 0.25f), new Color(0.35f, 0.65f, 0.4f) };
            for (int i = 0; i < 4; i++)
            {
                float x = -1.2f + i * 0.23f;
                Part(shop, PrimitiveType.Cylinder, "Roll" + i, p.cream, new Vector3(x, 1.43f, 0.34f), new Vector3(0.19f, 0.15f, 0.19f), euler: new Vector3(90f, 0f, 0f));
                Part(shop, PrimitiveType.Cylinder, "RollBand" + i, CanvasFrameMaterials.Solid("ShopRibbon" + i, ribbons[i]), new Vector3(x, 1.43f, 0.34f), new Vector3(0.2f, 0.025f, 0.2f), euler: new Vector3(90f, 0f, 0f));
            }
            // Cajon inferior con rollos asomando.
            Part(shop, PrimitiveType.Cube, "RollCrate", p.wood, new Vector3(-0.95f, 1.0f, 0.3f), new Vector3(0.9f, 0.14f, 0.3f));
            for (int i = 0; i < 3; i++)
                Part(shop, PrimitiveType.Cylinder, "CrateRoll" + i, p.cream, new Vector3(-1.2f + i * 0.25f, 1.1f, 0.3f), new Vector3(0.16f, 0.13f, 0.16f), euler: new Vector3(90f, 0f, 0f));
        }

        /// <summary>Las nueve pilas: tres libretas (8 hojas) y cuatro hojas sueltas sobre el mostrador, y las dos hojas L en peanas del piso, en las bahias laterales bajo el toldo.</summary>
        private static void Piles(Transform shop, CanvasRestocker owner, Palette p, float width, float counterWidth)
        {
            CanvasSpec[] counter =
            {
                CanvasSpec.Notebook(CanvasSize.S), CanvasSpec.Notebook(CanvasSize.M), CanvasSpec.Notebook(CanvasSize.L),
                CanvasSpec.Sheet(CanvasSize.S, CanvasShape.Square), CanvasSpec.Sheet(CanvasSize.S, CanvasShape.Rect),
                CanvasSpec.Sheet(CanvasSize.M, CanvasShape.Square), CanvasSpec.Sheet(CanvasSize.M, CanvasShape.Rect),
            };
            const float gap = 0.13f;
            float total = -gap;
            foreach (CanvasSpec s in counter) total += CanvasRules.Dimensions(s).x + gap;
            float x = -total * 0.5f;
            for (int i = 0; i < counter.Length; i++)
            {
                float w = CanvasRules.Dimensions(counter[i]).x;
                Pile(shop, owner, p, "Pile" + i, counter[i], new Vector3(x + w * 0.5f, CounterTop, -0.3f), 0.1f, true);
                x += w + gap;
            }
            float sideX = counterWidth * 0.5f + (width - counterWidth) * 0.25f; // centro de cada bahia, bajo el mismo toldo
            Pile(shop, owner, p, "PileLSquare", CanvasSpec.Sheet(CanvasSize.L, CanvasShape.Square), new Vector3(-sideX, 0f, -0.1f), 0.12f, false);
            Pile(shop, owner, p, "PileLRect", CanvasSpec.Sheet(CanvasSize.L, CanvasShape.Rect), new Vector3(sideX, 0f, -0.1f), 0.12f, false);
        }

        /// <summary>Una peana con pila de papel (o de libretas) y el lienzo real de exhibicion flotando encima; rotulo al frente.</summary>
        private static void Pile(Transform shop, CanvasRestocker owner, Palette p, string name, CanvasSpec spec, Vector3 baseLocal, float footHeight, bool onCounter)
        {
            Vector2 d = CanvasRules.Dimensions(spec);
            var pile = new GameObject(name);
            pile.transform.SetParent(shop, false);
            pile.transform.localPosition = baseLocal;
            bool notebook = spec.kind == CanvasKind.Notebook;
            Material stackMat = notebook ? p.leather : p.cream;
            Part(pile.transform, PrimitiveType.Cube, "Foot", p.darkWood, new Vector3(0f, footHeight * 0.5f, 0f), new Vector3(d.x + 0.06f, footHeight, 0.3f));
            float stackHeight = notebook ? 0.09f : 0.06f;
            if (spec.shape == CanvasShape.Round)
                Part(pile.transform, PrimitiveType.Cylinder, "Stack", stackMat, new Vector3(0f, footHeight + stackHeight * 0.5f, 0f), new Vector3(d.x, stackHeight * 0.5f, d.x));
            else
                Part(pile.transform, PrimitiveType.Cube, "Stack", stackMat, new Vector3(0f, footHeight + stackHeight * 0.5f, 0f), new Vector3(d.x, stackHeight, 0.24f));
            if (!notebook) Part(pile.transform, PrimitiveType.Cube, "StackEdge", p.blue, new Vector3(0f, footHeight + stackHeight * 0.5f, -0.121f), new Vector3(d.x, stackHeight * 0.3f, 0.004f));

            const float hover = 0.14f;
            float centerY = footHeight + stackHeight + hover + d.y * 0.5f;
            Transform anchor = Anchor(pile.transform, "DisplayAnchor", new Vector3(0f, centerY, 0f), Quaternion.identity);
            string label = (notebook ? "Libreta " : "Hoja ") + spec.size + (spec.shape == CanvasShape.Rect && !notebook ? " rect." : "") + $"\n{Mathf.RoundToInt(d.x * 100f)}×{Mathf.RoundToInt(d.y * 100f)} cm";
            if (onCounter)
                Plaque(shop, p, name + "_Plaque", new Vector3(baseLocal.x, 0.62f, -0.556f), label, Mathf.Max(0.42f, d.x + 0.06f));
            else
                Plaque(pile.transform, p, name + "_Plaque", new Vector3(0f, 0.2f, -0.24f), label, 0.6f);
            var comp = pile.AddComponent<CanvasPile>();
            comp.Configure(owner, anchor, spec);
            EditorUtility.SetDirty(comp);
        }

        private static void Plaque(Transform shop, Palette p, string name, Vector3 local, string text, float width)
        {
            bool twoLines = text.Contains("\n");
            float h = twoLines ? 0.2f : 0.14f;
            Part(shop, PrimitiveType.Cube, name, p.signBoard, local, new Vector3(width, h, 0.012f));
            Text(shop, name + "_Text", local + new Vector3(0f, 0f, -0.008f), text, twoLines ? 0.065f : 0.1f, CanvasDesigns.SignInk, null, new Vector2(width - 0.03f, h - 0.02f));
        }

        /// <summary>
        /// textos24: nota del fondo del puesto como un cartel de madera (estándar de CanvasDesigns.Sign): tablero claro contra la pared del
        /// fondo (de 1,55 a 2,05 m: sobre los rollos de papel y los frascos, bajo los cajoncitos del modelo), ícono de <see cref="SignIconMath"/> por el nombre a la izquierda y texto en Lora con los renglones escritos. Si se pasa
        /// <paramref name="vrText"/>, el texto cambia según el dispositivo (<see cref="DeviceText"/>). Devuelve el texto (la tienda de plumas
        /// lo usa para mostrar la pluma elegida).
        /// </summary>
        private static TMP_Text Note(Transform shop, string name, string text, string vrText = null)
        {
            const float w = 1.6f, h = 0.5f, depth = 0.03f, wallFront = 0.46f;
            var b = new LowPolyMesh();
            if (TowerBuilder.HasFurniture("SM_Cartel_Tienda")) WhaProps.BakePieces(b, WhaProps.Furniture + "SM_Cartel_Tienda", Matrix4x4.identity);
            else b.Box(Matrix4x4.identity, new Vector3(w, h, depth), CanvasDesigns.SignBoard);
            Mesh mesh = MapBuilder.SaveMesh(b.Build("Shop_NoteBoard"));
            var board = MapBuilder.Place(name, shop, mesh, litMaterial, shop.TransformPoint(new Vector3(0f, 1.8f, wallFront - depth * 0.5f)), shop.rotation);
            board.isStatic = false;
            const float faceZ = -depth * 0.5f;
            float iconWidth = SignIcons.Add(board, litMaterial, Vector3.zero, w, h, faceZ);
            float textWidth = w - 0.08f - (iconWidth > 0f ? iconWidth - 0.04f : 0f);
            TMP_Text label = Text(board.transform, "Label", new Vector3(iconWidth > 0f ? (iconWidth - 0.04f) * 0.5f : 0f, 0f, faceZ - 0.004f), text, 0.075f,
                CanvasDesigns.SignInk, null, new Vector2(textWidth, h - 0.08f));
            if (!string.IsNullOrEmpty(vrText)) board.AddComponent<DeviceText>().Setup(label, text, vrText);
            return label;
        }

        private static GameObject Part(Transform parent, PrimitiveType type, string name, Material material, Vector3 local, Vector3 size, Vector3? euler = null, bool solid = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = size;
            // Auditoría M3: un URP Lit liso pasa a color de vértice sobre el material del estilo (Stylized.mat), como el resto del mapa.
            Mesh painted = PaintedPrimitives.IsPlainColor(material) ? PaintedPrimitives.For(type, material) : null;
            if (painted != null)
            {
                go.GetComponent<MeshFilter>().sharedMesh = painted;
                go.GetComponent<MeshRenderer>().sharedMaterial = litMaterial;
            }
            else go.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (!solid) { var c = go.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c); }
            return go;
        }

        /// <summary>
        /// Altura del terreno (minima y maxima, en y local de <paramref name="shop"/>) bajo una huella de <paramref name="size"/> (x, z)
        /// centrada en <paramref name="local"/>: centro y cuatro esquinas.
        /// </summary>
        private static (float low, float high) GroundUnder(Transform shop, Vector3 local, Vector3 size)
        {
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < 5; i++)
            {
                float sx = i == 0 ? 0f : (i & 1) == 0 ? -0.5f : 0.5f, sz = i == 0 ? 0f : i < 3 ? -0.5f : 0.5f;
                Vector3 w = shop.TransformPoint(new Vector3(local.x + sx * size.x, 0f, local.z + sz * size.z));
                float y = MapBuilder.Ground(w.x, w.z).y - shop.position.y;
                low = Mathf.Min(low, y);
                high = Mathf.Max(high, y);
            }
            return (low, high);
        }

        private static Transform Anchor(Transform parent, string name, Vector3 local, Quaternion rotation)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = rotation;
            return go.transform;
        }

        /// <summary>
        /// textos24: todos los textos de los puestos con el formato de los carteles: Lora, renglones escritos (NoWrap) y tamaño automático
        /// hasta <paramref name="fontSize"/> (m de em), con los controles entre corchetes en rojo tinta (<c>ControlScheme.ToRich</c>).
        /// </summary>
        private static TMP_Text Text(Transform parent, string name, Vector3 local, string text, float fontSize, Color color, Quaternion? rotation, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            var label = go.AddComponent<TextMeshPro>();
            if (SignFont != null) label.font = SignFont;
            label.rectTransform.sizeDelta = size;
            label.enableAutoSizing = true;
            label.fontSizeMax = fontSize * 10f;
            label.fontSizeMin = Mathf.Min(0.2f, fontSize * 10f);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.spriteAsset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(InfoIconsBuilder.SpriteAssetPath);
            label.text = SpellSimulator.UI.ControlScheme.ToRich(text);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return label;
        }

        /// <summary>Saca arboles y peñascos que caigan dentro de los puestos (radio 2,6 m alrededor de cada uno).</summary>
        private static void ClearVegetation(Transform map, params Vector3[] shops)
        {
            foreach (string groupName in new[] { "Trees", "Rocks" })
            {
                Transform group = map.Find(groupName);
                if (group == null) continue;
                for (int i = group.childCount - 1; i >= 0; i--)
                {
                    Vector3 pos = group.GetChild(i).position;
                    foreach (Vector3 at in shops)
                    {
                        if (new Vector2(pos.x - at.x, pos.z - at.z).magnitude >= 2.6f) continue;
                        Object.DestroyImmediate(group.GetChild(i).gameObject);
                        break;
                    }
                }
            }
        }
    }
}

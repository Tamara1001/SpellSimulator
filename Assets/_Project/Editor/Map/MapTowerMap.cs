using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using SpellSimulator.UI;
using SpellSimulator.World.Map;
using Object = UnityEngine.Object;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Genera los tableros con el mapa del valle (mapa-nexo20, Tamara 2026-12-09): el del Nexo y los de <see cref="MapBoardSites"/>
    /// (salida de la torre, lago y Archivo), todos iguales salvo la cruz roja «Estás aquí», que va donde se para quien lo lee.
    /// Estilo de cartografía ilustrada sobre pergamino: borde envejecido, recuadro doble de tinta, valle y lago lavados con
    /// contorno de tinta, montañas sombreadas, bosques, caminos punteados, rosa de los vientos y el título en una cinta.
    /// Cada zona del catálogo (Data/WorldZones.json) es un sello de lacre numerado; cada portal muestra su sigilo en dorado
    /// (el mismo símbolo que tiene grabado en el mundo) y en la leyenda su código completo (sigilo + signos). Textos en Lora,
    /// sin ayudas obvias: lo apuntado muestra solo nombre y uso (<see cref="TowerMap"/>).
    /// mapa31: todo lo fijo va pintado en una textura (<see cref="MapBoardPaint"/>, <see cref="TexturePath"/>) sobre una sola malla por
    /// tablero; lo que cambia es la capa <see cref="MapBoardOverlay"/> (marcador apuntado, latido, fila encendida) y el texto Info.
    /// La vista completa (Tab, PC) la da SurfaceFocus.ShowPanel.
    /// </summary>
    public static class MapTowerMap
    {
        /// <summary>Nombre del tablero del Nexo (los demás, en <see cref="MapBoardSites"/>).</summary>
        public const string RootName = "TowerMap";

        /// <summary>Altura del centro del cuadro sobre el suelo.</summary>
        public const float CenterHeight = 1.6f;

        /// <summary>Medidas exteriores del marco (m).</summary>
        public const float Width = MapProjection.BoardWidth, Height = MapProjection.BoardHeight;

        /// <summary>Textura con el dibujo de todos los tableros y material que la usa (los escribe este generador).</summary>
        public const string TexturePath = "Assets/_Project/Art/Textures/Map/tex_mapa_valle.png";
        public const string MaterialPath = "Assets/_Project/Materials/Stylized_MapaValle.mat";
        private const string FontPath = "Assets/_Project/Resources/Fonts/Lora SDF.asset";

        private const float FrameBar = MapProjection.FrameBar, FrameDepth = 0.088f;
        private const float ColumnX = MapProjection.ColumnX, ColumnWidth = MapProjection.ColumnWidth;

        /// <summary>Panel de lo apuntado: centro Y y alto (debajo de la cinta del título, encima de la leyenda).</summary>
        private const float InfoY = 0.335f, InfoHeight = 0.15f;

        private const float InfoFontSize = 0.21f;

        private static readonly Color Wood = new Color(0.42f, 0.26f, 0.14f);
        private static readonly Color WoodDark = new Color(0.3f, 0.18f, 0.1f);

        /// <summary>
        /// Construye todos los tableros como hijos de <paramref name="map"/> (reemplaza los anteriores) y devuelve el del Nexo.
        /// <paramref name="towerOrigin"/> queda por compatibilidad con MapBuilder.
        /// </summary>
        public static TowerMap Build(Transform map, Material material, Vector3 towerOrigin)
        {
            WorldZoneCatalog.Zone[] zones = LoadResolvedZones();
            WorldZoneCatalog.Zone[] portals = LoadResolvedPortals();
            Material painted = PaintedMaterial(material, PaintTexture(zones, portals));

            // torre24: tablero retirado (el de la salida de la torre); si quedó de un Build anterior, se borra.
            Transform retired = map.Find("TowerMap_TowerExit");
            if (retired != null) Object.DestroyImmediate(retired.gameObject);
            TowerMap first = null;
            for (int i = 0; i < MapBoardSites.All.Length; i++)
            {
                MapBoardSite site = MapBoardSites.All[i];
                Transform old = map.Find(site.ObjectName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                TowerMap board = BuildBoard(map, painted, site, i, zones, portals);
                if (first == null) first = board;
            }
            return first;
        }

        private static TowerMap BuildBoard(Transform map, Material material, MapBoardSite site, int index,
            WorldZoneCatalog.Zone[] zones, WorldZoneCatalog.Zone[] portals)
        {
            // +Z se aleja de quien lo lee: el frente (−Z) mira al lector y el texto de TMP se lee desde ahí.
            Vector2 away = MapBoardSites.Outward(site);
            Vector3 position = MapBuilder.Ground(site.Position.x, site.Position.y) + Vector3.up * CenterHeight;
            Vector2 here = MapProjection.WorldToTable(site.Viewer.x, site.Viewer.y);
            Mesh mesh = MapBuilder.SaveMesh(BoardMesh(index, here).Build(site.ObjectName + "_Board"));
            var board = MapBuilder.Place(site.ObjectName, map, mesh, material, position, Quaternion.LookRotation(new Vector3(away.x, 0f, away.y)));
            // No estático: la malla ya es una sola y así no se copia en el lote estático.
            board.isStatic = false;
            var collider = board.AddComponent<BoxCollider>();
            // Solo hasta la cara del pergamino: las cajas de los marcadores sobresalen y el rayo las toca antes que al cuadro.
            collider.center = new Vector3(0f, 0f, MapProjection.FaceZ * 0.5f);
            collider.size = new Vector3(Width, Height, -MapProjection.FaceZ);

            var towerMap = board.AddComponent<TowerMap>();
            towerMap.Setup(zones, null, null);   // sin malla: el dibujo está en la textura
            towerMap.SetupPortals(portals, null, null);
            board.AddComponent<SpellSimulator.Learning.MapStageHighlighter>();   // etapa sugerida que late (paso 9, D32)

            // «Estás aquí» va pintado en el parche de este tablero; el objeto queda para ubicarlo (harness).
            var mark = new GameObject("Here").transform;
            mark.SetParent(board.transform, false);
            mark.localPosition = new Vector3(here.x, here.y, MapProjection.FaceZ);

            // Texto de lo apuntado: lo único que se escribe en Play.
            float columnZ = MapProjection.FaceZ - 0.003f - MapProjection.TextLift;
            var info = Text(board.transform, "Info", new Vector3(ColumnX, InfoY, columnZ), new Vector2(ColumnWidth, InfoHeight),
                InfoFontSize, MapBoardPaint.Ink, "", TextAlignmentOptions.TopLeft, true);
            towerMap.SetPanels(info, null);
            towerMap.SetOverlay(MapBoardOverlay.Create(board.transform, material));

            EditorUtility.SetDirty(towerMap);
            Debug.Log($"[Mapa] tablero {site.ObjectName}: {zones.Length} zonas y {portals.Length} portales, en {position.x:F1}, {position.y:F1}, {position.z:F1}");
            return towerMap;
        }

        /// <summary>Lee Data/WorldZones.json y reemplaza x/z por la posición resuelta (ValleyShape o sitio de MapStructures).</summary>
        public static WorldZoneCatalog.Zone[] LoadResolvedZones() => Resolve(LoadCatalog()?.zones);

        /// <summary>Portales del catálogo con la posición de su estructura resuelta (el símbolo se corre con PortalSymbolOffset).</summary>
        public static WorldZoneCatalog.Zone[] LoadResolvedPortals() => Resolve(LoadCatalog()?.portals);

        private static WorldZoneCatalog LoadCatalog()
        {
            if (File.Exists(WorldZoneCatalog.AssetPath)) return WorldZoneCatalog.Parse(File.ReadAllText(WorldZoneCatalog.AssetPath));
            Debug.LogWarning($"[Mapa] no existe {WorldZoneCatalog.AssetPath}: el mapa queda sin zonas.");
            return null;
        }

        private static WorldZoneCatalog.Zone[] Resolve(WorldZoneCatalog.Zone[] list)
        {
            if (list == null) return Array.Empty<WorldZoneCatalog.Zone>();
            foreach (WorldZoneCatalog.Zone zone in list)
            {
                if (string.IsNullOrEmpty(zone.origin)) continue;
                if (WorldZoneCatalog.TryResolveShape(zone.origin, out Vector2 p) || MapStructures.TryGetSite(zone.origin, out p, out _))
                {
                    zone.x = p.x;
                    zone.z = p.y;
                }
                else Debug.LogWarning($"[Mapa] zona «{zone.id}»: origen «{zone.origin}» desconocido, se usa ({zone.x}, {zone.z}).");
            }
            return list;
        }

        // ---------------------------------------------------------------- textura y material

        /// <summary>
        /// Pinta el dibujo si cambió algo (la firma va en el .meta; pintar tarda del orden de medio minuto de CPU) y reescribe el PNG
        /// solo si se ve distinto, para no ensuciar el repositorio. Sin abrir Unity: Tools/Offline/mapa_textura.mjs.
        /// </summary>
        private static Texture2D PaintTexture(WorldZoneCatalog.Zone[] zones, WorldZoneCatalog.Zone[] portals)
        {
            MapBoardPaint.Entry[] zoneEntries = Entries(zones, false), portalEntries = Entries(portals, true);
            string signature = MapBoardPaint.Signature(zoneEntries, portalEntries, MapBoardSites.All, Directory.GetCurrentDirectory());
            var importer = AssetImporter.GetAtPath(TexturePath);
            if (importer != null && importer.userData == signature) return AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);

            byte[] rgb = MapBoardPaint.Render(zoneEntries, portalEntries, MapBoardSites.All, SdfFontSheet.Parse(File.ReadAllText(FontPath)));
            if (!SamePicture(rgb))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(TexturePath));
                File.WriteAllBytes(TexturePath, FlatPainter.EncodePng(rgb, MapBoardAtlas.Size));
                AssetDatabase.ImportAsset(TexturePath, ImportAssetOptions.ForceSynchronousImport);
                Debug.Log($"[Mapa] {TexturePath} repintada: cambió el dibujo del mapa.");
            }
            importer = AssetImporter.GetAtPath(TexturePath);
            if (importer != null)
            {
                importer.userData = signature;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(TexturePath);
        }

        private static MapBoardPaint.Entry[] Entries(WorldZoneCatalog.Zone[] list, bool portals)
        {
            var entries = new MapBoardPaint.Entry[list.Length];
            for (int i = 0; i < list.Length; i++)
            {
                entries[i] = new MapBoardPaint.Entry { Name = list[i].name, World = list[i].Position, Color = list[i].ParsedColor };
                if (portals && !MapStructures.PortalCodeStrokes(list[i].id, entries[i].Code))
                    Debug.LogWarning($"[Mapa] el portal {list[i].id} no tiene código de glifos: queda sin símbolo.");
            }
            return entries;
        }

        /// <summary>¿El PNG guardado es el mismo dibujo? Tolera el redondeo distinto de otra PC (menos de 1 cada 20.000 píxeles).</summary>
        private static bool SamePicture(byte[] rgb)
        {
            if (!File.Exists(TexturePath)) return false;
            var old = new Texture2D(2, 2, TextureFormat.RGB24, false, true);
            try
            {
                if (!old.LoadImage(File.ReadAllBytes(TexturePath)) || old.width != MapBoardAtlas.Size || old.height != MapBoardAtlas.Size) return false;
                Color32[] pixels = old.GetPixels32();
                int different = 0;
                for (int i = 0; i < pixels.Length; i++)
                    if (Mathf.Abs(pixels[i].r - rgb[i * 3]) + Mathf.Abs(pixels[i].g - rgb[i * 3 + 1]) + Mathf.Abs(pixels[i].b - rgb[i * 3 + 2]) > 24) different++;
                return different < pixels.Length / 20000;
            }
            finally
            {
                Object.DestroyImmediate(old);
            }
        }

        /// <summary>Copia del material sin tinta con la textura del mapa por UV0 (UV0.z = 1; la madera sigue con color de vértice).</summary>
        private static Material PaintedMaterial(Material source, Texture2D texture)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (m == null)
            {
                m = new Material(source);
                AssetDatabase.CreateAsset(m, MaterialPath);
            }
            else
            {
                m.shader = source.shader;
                m.CopyPropertiesFromMaterial(source);
            }
            m.SetShaderPassEnabled("SRPDefaultUnlit", false);
            m.EnableKeyword("_UV_TEX");
            m.SetFloat("_UvTexOn", 1f);
            m.SetTexture("_UvTex", texture);
            MapBuilder.ApplyCelLook(m);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ---------------------------------------------------------------- tablero

        /// <summary>
        /// El tablero entero en una malla de 114 triángulos: marco, respaldo, postes y alero de madera (color de vértice) y la cara con
        /// la textura. La cara es una grilla de 3 × 3 cuyo cuadro del medio usa el parche «Estás aquí» de este tablero.
        /// </summary>
        internal static LowPolyMesh BoardMesh(int index, Vector2 here)
        {
            var b = new LowPolyMesh();
            float innerH = Height - 2f * FrameBar, barZ = -0.002f - FrameDepth * 0.5f;
            b.Box(Matrix4x4.Translate(new Vector3(0f, Height * 0.5f - FrameBar * 0.5f, barZ)), new Vector3(Width, FrameBar, FrameDepth), Wood, WoodDark);
            b.Box(Matrix4x4.Translate(new Vector3(0f, -Height * 0.5f + FrameBar * 0.5f, barZ)), new Vector3(Width, FrameBar, FrameDepth), Wood);
            b.Box(Matrix4x4.Translate(new Vector3(-Width * 0.5f + FrameBar * 0.5f, 0f, barZ)), new Vector3(FrameBar, innerH, FrameDepth), Wood);
            b.Box(Matrix4x4.Translate(new Vector3(Width * 0.5f - FrameBar * 0.5f, 0f, barZ)), new Vector3(FrameBar, innerH, FrameDepth), Wood);
            // Respaldo, dos postes bien enterrados (el suelo puede tener pendiente) y un alero: los tableros están al aire libre.
            b.Box(Matrix4x4.Translate(new Vector3(0f, 0f, 0.02f)), new Vector3(Width, Height, 0.04f), WoodDark);
            float postTop = Height * 0.5f + 0.16f, postBottom = -CenterHeight - 0.8f;
            foreach (float px in new[] { -1f, 1f })
                b.Box(Matrix4x4.Translate(new Vector3(px * (Width * 0.5f + 0.07f), (postTop + postBottom) * 0.5f, 0f)),
                    new Vector3(0.12f, postTop - postBottom, 0.12f), Wood, WoodDark);
            b.Box(Matrix4x4.TRS(new Vector3(0f, postTop + 0.03f, -0.06f), Quaternion.Euler(-14f, 0f, 0f), Vector3.one),
                new Vector3(Width + 0.5f, 0.05f, 0.42f), WoodDark);
            Face(b, index, here);
            return b;
        }

        /// <summary>Cara del pergamino en 9 cuadros que comparten bordes (sin costuras); el del medio sale del parche del tablero.</summary>
        internal static void Face(LowPolyMesh b, int index, Vector2 here)
        {
            MapBoardAtlas.Region face = MapBoardAtlas.Face(), patch = MapBoardAtlas.Patch(index, here);
            Vector2 c = MapBoardAtlas.PatchCenter(here);
            float[] xs = { -MapBoardAtlas.HalfWidth, c.x - MapBoardAtlas.PatchHalfWidth, c.x + MapBoardAtlas.PatchHalfWidth, MapBoardAtlas.HalfWidth };
            float[] ys = { -MapBoardAtlas.HalfHeight, c.y - MapBoardAtlas.PatchHalfHeight, c.y + MapBoardAtlas.PatchHalfHeight, MapBoardAtlas.HalfHeight };
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    MapBoardAtlas.Region from = i == 1 && j == 1 ? patch : face;
                    Vector2 a = new Vector2(xs[i], ys[j]), d = new Vector2(xs[i + 1], ys[j + 1]);
                    Vector2 up = new Vector2(a.x, d.y), right = new Vector2(d.x, a.y);
                    FaceTri(b, from, a, up, d);      // horario visto desde −Z
                    FaceTri(b, from, a, d, right);
                }
        }

        private static void FaceTri(LowPolyMesh b, MapBoardAtlas.Region from, Vector2 p0, Vector2 p1, Vector2 p2)
        {
            Vector4 Uv(Vector2 p) { Vector2 uv = from.ToUv(p); return new Vector4(uv.x, uv.y, 1f, 0f); }
            Vector3 At(Vector2 p) => new Vector3(p.x, p.y, MapProjection.FaceZ);
            b.Tri(At(p0), At(p1), At(p2), Color.white, Uv(p0), Uv(p1), Uv(p2));
        }

        // ---------------------------------------------------------------- texto

        /// <summary>
        /// Texto 3D en Lora, de tamaño fijo (sin autosize) y sin sombras. La posición tiene que dejarlo ≥ 6 mm por delante de lo
        /// que tiene detrás (TMP con ZTest LEqual parpadea si queda coplanar; no se usa ZTest Always).
        /// </summary>
        private static TextMeshPro Text(Transform parent, string name, Vector3 local, Vector2 size, float fontSize, Color color,
            string text, TextAlignmentOptions alignment, bool wrap)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<TextMeshPro>();
            TMP_FontAsset lora = UiFonts.Book;
            if (lora != null) label.font = lora;
            label.rectTransform.localPosition = local;
            label.rectTransform.localRotation = Quaternion.identity;
            label.rectTransform.localScale = Vector3.one;
            label.rectTransform.sizeDelta = size;
            label.enableAutoSizing = false;
            label.fontSize = fontSize;
            label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Truncate;
            label.alignment = alignment;
            label.color = color;
            label.text = text;
            var renderer = label.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            return label;
        }
    }
}

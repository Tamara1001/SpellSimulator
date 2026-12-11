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
    /// Capas sobre el pergamino (nada coplanar): borde y recuadro → lavados → tinta → acentos rojos, todo dentro de
    /// <see cref="MapProjection.PaintTop"/>; los textos van ≥ 6 mm por delante de lo que tienen detrás, sin sombras ni ZTest Always.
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

        private const float FrameBar = MapProjection.FrameBar, FrameDepth = 0.088f;
        private const float ColumnX = MapProjection.ColumnX, ColumnWidth = MapProjection.ColumnWidth;

        /// <summary>Panel de lo apuntado: centro Y y alto (debajo de la cinta del título, encima de la leyenda).</summary>
        private const float InfoY = 0.335f, InfoHeight = 0.15f;

        /// <summary>Cinta del título: centro Y y alto.</summary>
        private const float RibbonY = 0.452f, RibbonHeight = 0.058f, RibbonDepth = 0.003f;

        private const float TitleFontSize = 0.34f, InfoFontSize = 0.21f, NumberFontSize = 0.22f, HereFontSize = 0.17f;
        private const float LegendFontSize = 0.25f, LegendChipFontSize = 0.17f, LegendHeaderFontSize = 0.24f;

        // Capas de la pintura (z del frente de cada capa, desde la cara del pergamino hacia la habitación).
        private const float EdgeFront = 0.0016f, FrameLineFront = 0.003f, WashValley = 0.003f, WashHill = 0.004f, WashWater = 0.005f;
        private const float InkFlat = 0.007f, InkFront = 0.008f, AccentFront = 0.009f, HereFront = 0.010f;

        /// <summary>Ancho de las líneas de tinta (m) y del trazo de los glifos en el mapa y en la leyenda.</summary>
        private const float InkLine = 0.0022f, GlyphLineMap = 0.0026f, GlyphLineLegend = 0.0022f;

        // Paleta: pergamino, tinta sepia, lavados de acuarela, lacre, dorado y rojo.
        private static readonly Color Wood = new Color(0.42f, 0.26f, 0.14f);
        private static readonly Color WoodDark = new Color(0.3f, 0.18f, 0.1f);
        private static readonly Color Parchment = new Color(0.94f, 0.87f, 0.70f);
        private static readonly Color ParchmentAged = new Color(0.86f, 0.74f, 0.52f);
        private static readonly Color Burnt = new Color(0.56f, 0.38f, 0.21f);
        private static readonly Color Ink = new Color(0.2f, 0.13f, 0.07f);
        private static readonly Color InkSoft = new Color(0.42f, 0.3f, 0.18f);
        private static readonly Color MountainShade = new Color(0.74f, 0.62f, 0.46f);
        private static readonly Color ValleyWash = new Color(0.79f, 0.83f, 0.6f);
        private static readonly Color HillWash = new Color(0.84f, 0.82f, 0.6f);
        private static readonly Color WaterWash = new Color(0.62f, 0.77f, 0.84f);
        private static readonly Color WaterInk = new Color(0.2f, 0.36f, 0.5f);
        private static readonly Color Forest = new Color(0.4f, 0.5f, 0.3f);
        private static readonly Color PathInk = new Color(0.47f, 0.32f, 0.17f);
        private static readonly Color Gold = new Color(0.86f, 0.68f, 0.3f);
        private static readonly Color GoldInk = new Color(0.52f, 0.37f, 0.12f);
        private static readonly Color Roundel = new Color(0.17f, 0.12f, 0.08f);
        private static readonly Color Red = new Color(0.66f, 0.13f, 0.1f);
        private static readonly Color RibbonColor = new Color(0.6f, 0.17f, 0.13f);
        private static readonly Color RibbonDark = new Color(0.42f, 0.11f, 0.09f);
        private static readonly Color LegendBar = new Color(0.95f, 0.8f, 0.42f);
        private static readonly Color Light = new Color(0.97f, 0.94f, 0.86f);

        /// <summary>Mallas ya guardadas en este Build (los tableros comparten marco, pintura, marcadores y leyenda).</summary>
        private static readonly Dictionary<string, Mesh> saved = new Dictionary<string, Mesh>();

        /// <summary>
        /// Construye todos los tableros como hijos de <paramref name="map"/> (reemplaza los anteriores) y devuelve el del Nexo.
        /// <paramref name="towerOrigin"/> queda por compatibilidad con MapBuilder.
        /// </summary>
        public static TowerMap Build(Transform map, Material material, Vector3 towerOrigin)
        {
            saved.Clear();
            WorldZoneCatalog.Zone[] zones = LoadResolvedZones();
            WorldZoneCatalog.Zone[] portals = LoadResolvedPortals();
            var codes = new List<List<List<Vector2>>>[portals.Length];
            for (int i = 0; i < portals.Length; i++)
            {
                codes[i] = new List<List<List<Vector2>>>();
                if (!MapStructures.PortalCodeStrokes(portals[i].id, codes[i]))
                    Debug.LogWarning($"[Mapa] el portal {portals[i].id} no tiene código de glifos: queda sin símbolo.");
            }

            Mesh boardMesh = Save("TowerMap_Board", () => BoardMesh(zones, portals));
            var markerMeshes = new Mesh[zones.Length];
            for (int i = 0; i < zones.Length; i++)
            {
                Color c = zones[i].ParsedColor;
                markerMeshes[i] = Save($"TowerMap_Marker_{zones[i].id}", () => SealMesh(c, MapProjection.MarkerRadius, MapProjection.MarkerDepth, 14));
            }
            var portalMeshes = new Mesh[portals.Length];
            for (int i = 0; i < portals.Length; i++)
            {
                var code = codes[i];
                portalMeshes[i] = Save($"TowerMap_Portal_{portals[i].id}", () => PortalRoundelMesh(code));
            }
            Mesh hereMesh = Save("TowerMap_Here", HereMesh);

            // torre24: tablero retirado (el de la salida de la torre); si quedó de un Build anterior, se borra.
            Transform retired = map.Find("TowerMap_TowerExit");
            if (retired != null) Object.DestroyImmediate(retired.gameObject);
            TowerMap first = null;
            foreach (MapBoardSite site in MapBoardSites.All)
            {
                Transform old = map.Find(site.ObjectName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                TowerMap board = BuildBoard(map, material, site, boardMesh, hereMesh, zones, markerMeshes, portals, portalMeshes, codes);
                if (first == null) first = board;
            }
            saved.Clear();
            return first;
        }

        private static TowerMap BuildBoard(Transform map, Material material, MapBoardSite site, Mesh boardMesh, Mesh hereMesh,
            WorldZoneCatalog.Zone[] zones, Mesh[] markerMeshes, WorldZoneCatalog.Zone[] portals, Mesh[] portalMeshes,
            List<List<List<Vector2>>>[] codes)
        {
            // +Z se aleja de quien lo lee: el frente (−Z) mira al lector y el texto de TMP se lee desde ahí.
            Vector2 away = MapBoardSites.Outward(site);
            Vector3 position = MapBuilder.Ground(site.Position.x, site.Position.y) + Vector3.up * CenterHeight;
            var board = MapBuilder.Place(site.ObjectName, map, boardMesh, material, position, Quaternion.LookRotation(new Vector3(away.x, 0f, away.y)));
            // No estático: los marcadores crecen al apuntarlos (TowerMap) y no deben quedar fusionados con static batching.
            board.isStatic = false;
            var collider = board.AddComponent<BoxCollider>();
            // Solo hasta la cara del pergamino: los marcadores sobresalen y el rayo los toca antes que al cuadro.
            collider.center = new Vector3(0f, 0f, MapProjection.FaceZ * 0.5f);
            collider.size = new Vector3(Width, Height, -MapProjection.FaceZ);

            var towerMap = board.AddComponent<TowerMap>();
            towerMap.Setup(zones, markerMeshes, material);
            towerMap.SetupPortals(portals, portalMeshes, material);
            board.AddComponent<SpellSimulator.Learning.MapStageHighlighter>();   // etapa sugerida que late (paso 9, D32)

            // Número de cada sello, claro sobre lacres oscuros y al revés.
            float numberZ = -(MapProjection.MarkerDepth + MapProjection.TextLift);
            float side = MapProjection.MarkerRadius * 2f;
            for (int i = 0; i < zones.Length; i++)
                Text(towerMap.GetMarker(i).transform, "Number", new Vector3(0f, 0f, numberZ), new Vector2(side, side),
                    NumberFontSize, ContrastText(zones[i].ParsedColor), $"<b>{i + 1}</b>", TextAlignmentOptions.Center, false);

            // «Estás aquí»: cruz roja donde se para quien lee este tablero.
            float fz = MapProjection.FaceZ;
            float mapTextZ = fz - MapProjection.PaintTop - MapProjection.TextLift;
            Vector2 here = MapProjection.WorldToTable(site.Viewer.x, site.Viewer.y);
            var cross = MapBuilder.Place("Here", board.transform, hereMesh, material, board.transform.position, board.transform.rotation);
            cross.transform.localPosition = new Vector3(here.x, here.y, 0f);
            cross.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            float labelY = here.y - 0.032f < MapProjection.TableCenter.y - MapProjection.TableSide * 0.5f + 0.02f ? here.y + 0.032f : here.y - 0.032f;
            Text(board.transform, "YouAreHere", new Vector3(here.x, labelY, mapTextZ), new Vector2(0.2f, 0.035f),
                HereFontSize, Red, "<b><i>Estás aquí</i></b>", TextAlignmentOptions.Center, false);
            Vector2 compass = CompassAt();
            Text(board.transform, "North", new Vector3(compass.x, compass.y + CompassRadius + 0.016f, mapTextZ), new Vector2(0.05f, 0.03f),
                HereFontSize, Ink, "<b>N</b>", TextAlignmentOptions.Center, false);

            // Columna: título en la cinta, lo apuntado y la leyenda.
            Text(board.transform, "Title", new Vector3(ColumnX, RibbonY, fz - RibbonDepth - MapProjection.TextLift), new Vector2(ColumnWidth * 0.8f, RibbonHeight),
                TitleFontSize, Light, "<b>El Valle</b>", TextAlignmentOptions.Center, false);
            float columnZ = fz - FrameLineFront - MapProjection.TextLift;
            var info = Text(board.transform, "Info", new Vector3(ColumnX, InfoY, columnZ), new Vector2(ColumnWidth, InfoHeight),
                InfoFontSize, Ink, "", TextAlignmentOptions.TopLeft, true);
            GameObject[] bars = BuildLegend(board.transform, zones, portals, codes, material);
            towerMap.SetPanels(info, bars);

            EditorUtility.SetDirty(towerMap);
            Debug.Log($"[Mapa] tablero {site.ObjectName}: {zones.Length} zonas y {portals.Length} portales, en {position.x:F1}, {position.y:F1}, {position.z:F1}");
            return towerMap;
        }

        /// <summary>Guarda la malla una sola vez por Build (los tableros la comparten).</summary>
        private static Mesh Save(string name, Func<LowPolyMesh> make)
        {
            if (saved.TryGetValue(name, out Mesh mesh)) return mesh;
            mesh = MapBuilder.SaveMesh(make().Build(name));
            saved[name] = mesh;
            return mesh;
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

        // ---------------------------------------------------------------- leyenda

        /// <summary>
        /// Una fila por zona (sello de lacre con su número y el nombre), el título «Portales» y una fila por portal (su código de
        /// glifos en dorado oscuro y el nombre). Cada fila tiene una barra dorada apagada que TowerMap enciende en la fila apuntada
        /// o marcada. Capas: pergamino → barra (2 mm) → sello y glifos (4 mm) → textos a 6 mm. Devuelve las barras.
        /// </summary>
        private static GameObject[] BuildLegend(Transform board, WorldZoneCatalog.Zone[] zones, WorldZoneCatalog.Zone[] portals,
            List<List<List<Vector2>>>[] codes, Material material)
        {
            int rows = MapProjection.LegendRows(zones.Length, portals.Length);
            float rowH = MapProjection.LegendRowHeight(rows);
            float k = rowH / MapProjection.LegendMaxRowHeight;
            float fz = MapProjection.FaceZ;
            float nameZ = fz - MapProjection.LegendBarDepth - MapProjection.TextLift;
            float chipTextZ = fz - MapProjection.LegendChipDepth - MapProjection.TextLift;
            float chipX = MapProjection.LegendChipX, nameLeft = MapProjection.LegendNameLeft;
            float columnRight = ColumnX + ColumnWidth * 0.5f;
            float glyph = rowH * 0.62f, glyphStep = glyph * 1.12f;

            Mesh barMesh = Save("TowerMap_LegendBar", () => BarMesh(ColumnWidth, rowH * 0.94f));
            var holder = new GameObject("Legend").transform;
            holder.SetParent(board, false);
            var bars = new GameObject[zones.Length + portals.Length];

            for (int e = 0; e < bars.Length; e++)
            {
                bool portal = e >= zones.Length;
                int pi = e - zones.Length;
                WorldZoneCatalog.Zone entry = portal ? portals[pi] : zones[e];
                float y = MapProjection.LegendRowCenterY(MapProjection.LegendRowOf(e, zones.Length), rowH);
                var row = new GameObject(portal ? $"Row_Portal_{entry.id}" : $"Row_{e + 1}_{entry.id}").transform;
                row.SetParent(holder, false);

                var bar = new GameObject("Highlight");
                bar.transform.SetParent(row, false);
                bar.transform.localPosition = new Vector3(ColumnX, y, fz);
                bar.AddComponent<MeshFilter>().sharedMesh = barMesh;
                var barRenderer = bar.AddComponent<MeshRenderer>();
                barRenderer.sharedMaterial = material;
                barRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                bar.SetActive(false);
                bars[e] = bar;

                float textLeft = nameLeft;
                Mesh chipMesh;
                if (portal)
                {
                    var code = codes[pi];
                    int n = Mathf.Max(1, code.Count);
                    float left = chipX - MapProjection.LegendChipRadius;
                    chipMesh = Save($"TowerMap_Chip_portal_{entry.id}", () => LegendCodeMesh(code, left - chipX, glyph, glyphStep));
                    textLeft = left + n * glyphStep + 0.01f;
                }
                else
                {
                    Color c = entry.ParsedColor;
                    chipMesh = Save($"TowerMap_Chip_{entry.id}", () => SealMesh(c, MapProjection.LegendChipRadius, MapProjection.LegendChipDepth, 12));
                }
                var chip = new GameObject("Chip");
                chip.transform.SetParent(row, false);
                chip.transform.localPosition = new Vector3(chipX, y, fz);
                chip.AddComponent<MeshFilter>().sharedMesh = chipMesh;
                var chipRenderer = chip.AddComponent<MeshRenderer>();
                chipRenderer.sharedMaterial = material;
                chipRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (!portal)
                {
                    float side = MapProjection.LegendChipRadius * 2f;
                    Text(row, "Number", new Vector3(chipX, y, chipTextZ), new Vector2(side, side), LegendChipFontSize * k,
                        ContrastText(entry.ParsedColor), $"<b>{e + 1}</b>", TextAlignmentOptions.Center, false);
                }

                float nameWidth = columnRight - textLeft;
                Text(row, "Name", new Vector3(textLeft + nameWidth * 0.5f, y, nameZ), new Vector2(nameWidth, rowH),
                    LegendFontSize * k * (portal ? 0.92f : 1f), Ink, entry.name, TextAlignmentOptions.MidlineLeft, false);
            }

            if (portals.Length > 0)
            {
                float y = MapProjection.LegendRowCenterY(zones.Length, rowH);
                Text(holder, "PortalsHeader", new Vector3(ColumnX, y, nameZ), new Vector2(ColumnWidth, rowH),
                    LegendHeaderFontSize * k, Red, "<b><i>Portales</i></b>", TextAlignmentOptions.Midline, false);
            }
            return bars;
        }

        /// <summary>Texto claro sobre colores oscuros y oscuro sobre claros.</summary>
        private static Color ContrastText(Color c) => 0.299f * c.r + 0.587f * c.g + 0.114f * c.b > 0.6f ? Ink : Light;

        // ---------------------------------------------------------------- tablero

        /// <summary>Marco, pergamino envejecido, divisorias y la pintura del valle en una sola malla (marco del cuadro).</summary>
        private static LowPolyMesh BoardMesh(WorldZoneCatalog.Zone[] zones, WorldZoneCatalog.Zone[] portals)
        {
            var b = new LowPolyMesh();
            float fz = MapProjection.FaceZ;

            // Pergamino desde el respaldo (2 mm de aire) hasta la cara FaceZ, y marco de madera que sobresale 2 cm más.
            float innerW = Width - 2f * FrameBar, innerH = Height - 2f * FrameBar;
            b.Box(Matrix4x4.Translate(new Vector3(0f, 0f, (fz - 0.002f) * 0.5f)), new Vector3(innerW + 0.004f, innerH + 0.004f, -fz - 0.002f), Parchment);
            float barZ = -0.002f - FrameDepth * 0.5f;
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

            AgedEdge(b, innerW * 0.5f, innerH * 0.5f, fz);
            FrameLines(b, fz);
            Ribbon(b, fz);
            PaintValley(b, fz, zones, portals);
            return b;
        }

        /// <summary>Borde del pergamino oscurecido: una banda quemada al filo y otra envejecida hacia adentro.</summary>
        private static void AgedEdge(LowPolyMesh b, float hw, float hh, float fz)
        {
            const float burnt = 0.011f, aged = 0.022f;
            float z = fz - EdgeFront * 0.5f, d = EdgeFront;
            Band(b, hw, hh, burnt, z, d, Burnt);
            Band(b, hw - burnt, hh - burnt, aged, z, d, ParchmentAged);
        }

        /// <summary>Marco rectangular hueco (4 cajas que no se pisan) de ancho <paramref name="w"/>, por dentro del rectángulo ±hw × ±hh.</summary>
        private static void Band(LowPolyMesh b, float hw, float hh, float w, float z, float depth, Color color)
        {
            b.Box(Matrix4x4.Translate(new Vector3(0f, hh - w * 0.5f, z)), new Vector3(hw * 2f, w, depth), color);
            b.Box(Matrix4x4.Translate(new Vector3(0f, -hh + w * 0.5f, z)), new Vector3(hw * 2f, w, depth), color);
            b.Box(Matrix4x4.Translate(new Vector3(-hw + w * 0.5f, 0f, z)), new Vector3(w, hh * 2f - 2f * w, depth), color);
            b.Box(Matrix4x4.Translate(new Vector3(hw - w * 0.5f, 0f, z)), new Vector3(w, hh * 2f - 2f * w, depth), color);
        }

        /// <summary>Recuadro doble de tinta alrededor del mapa, doble filete entre el mapa y la columna y filete bajo lo apuntado.</summary>
        private static void FrameLines(LowPolyMesh b, float fz)
        {
            Vector2 c = MapProjection.TableCenter;
            float half = MapProjection.TableSide * 0.5f;
            float z = fz - FrameLineFront + 0.0005f;
            foreach (float off in new[] { 0.006f, 0.012f })
            {
                float w = off == 0.006f ? InkLine * 0.7f : InkLine * 1.4f, s = half + off;
                Line(b, c + new Vector2(-s, s), c + new Vector2(s, s), w, z, 0.001f, Ink);
                Line(b, c + new Vector2(-s, -s), c + new Vector2(s, -s), w, z, 0.001f, Ink);
                Line(b, c + new Vector2(-s, -s + w * 0.5f), c + new Vector2(-s, s - w * 0.5f), w, z, 0.001f, Ink);
                Line(b, c + new Vector2(s, -s + w * 0.5f), c + new Vector2(s, s - w * 0.5f), w, z, 0.001f, Ink);
            }
            float x = c.x + half + 0.021f;
            Line(b, new Vector2(x, -half), new Vector2(x, half), InkLine * 0.7f, z, 0.001f, Ink);
            Line(b, new Vector2(x + 0.005f, -half), new Vector2(x + 0.005f, half), InkLine * 0.7f, z, 0.001f, Ink);
            // Filete con un rombito al medio, entre lo apuntado y la leyenda.
            float ry = MapProjection.LegendTop + 0.01f, rw = ColumnWidth * 0.42f;
            Line(b, new Vector2(ColumnX - rw, ry), new Vector2(ColumnX - 0.012f, ry), InkLine * 0.7f, z, 0.001f, Ink);
            Line(b, new Vector2(ColumnX + 0.012f, ry), new Vector2(ColumnX + rw, ry), InkLine * 0.7f, z, 0.001f, Ink);
            Flat(b, new Vector2(ColumnX - 0.008f, ry), new Vector2(ColumnX, ry + 0.005f), new Vector2(ColumnX + 0.008f, ry), fz - FrameLineFront, Ink);
            Flat(b, new Vector2(ColumnX - 0.008f, ry), new Vector2(ColumnX + 0.008f, ry), new Vector2(ColumnX, ry - 0.005f), fz - FrameLineFront, Ink);
        }

        /// <summary>Cinta del título arriba de la columna: banda roja con las puntas plegadas detrás.</summary>
        private static void Ribbon(LowPolyMesh b, float fz)
        {
            float w = ColumnWidth * 0.82f, h = RibbonHeight;
            b.Box(Matrix4x4.Translate(new Vector3(ColumnX, RibbonY, fz - RibbonDepth * 0.5f)), new Vector3(w, h, RibbonDepth), RibbonColor);
            foreach (float sx in new[] { -1f, 1f })
            {
                // Punta: un poco más abajo y detrás de la banda, con la muesca en V hecha con dos triángulos.
                float x0 = ColumnX + sx * (w * 0.5f - 0.01f), x1 = ColumnX + sx * (w * 0.5f + 0.035f);
                float top = RibbonY + h * 0.32f, bottom = RibbonY - h * 0.68f, mid = (top + bottom) * 0.5f, zt = fz - RibbonDepth * 0.4f;
                Flat(b, new Vector2(x0, top), new Vector2(x1, top), new Vector2(x1 - sx * 0.016f, mid), zt, RibbonDark);
                Flat(b, new Vector2(x0, top), new Vector2(x1 - sx * 0.016f, mid), new Vector2(x0, bottom), zt, RibbonDark);
                Flat(b, new Vector2(x0, bottom), new Vector2(x1 - sx * 0.016f, mid), new Vector2(x1, bottom), zt, RibbonDark);
            }
        }

        /// <summary>
        /// Pintura del valle: lavados (pradera, loma, lago y arroyo) con contorno de tinta, montañas sombreadas, bosques,
        /// caminos punteados y la rosa de los vientos. Todo de frente hacia −Z y en capas separadas.
        /// </summary>
        private static void PaintValley(LowPolyMesh b, float fz, WorldZoneCatalog.Zone[] zones, WorldZoneCatalog.Zone[] portals)
        {
            float s = MapProjection.Scale;
            Vector2 valley = MapProjection.WorldToTable(0f, 0f);
            float rValley = ValleyShape.PlayableRadius * s;
            Vector2 compass = CompassAt();

            // Lavados.
            Ellipse(b, valley, Vector2.one * rValley, fz - WashValley, ValleyWash, 64, 0.004f);
            Vector2 hill = MapProjection.WorldToTable(ValleyShape.TowerCenter.x, ValleyShape.TowerCenter.y);
            Ellipse(b, hill, Vector2.one * ValleyShape.HillRadius * s, fz - WashHill, HillWash, 32, 0f);
            Vector2 lake = MapProjection.WorldToTable(ValleyShape.LakeCenter.x, ValleyShape.LakeCenter.y);
            Ellipse(b, lake, ValleyShape.LakeRadii * s, fz - WashWater, WaterWash, 40, 0f);
            Strip(b, ValleyShape.FallFoot, ValleyShape.RiverEnd, ValleyShape.RiverHalfWidth * 2f * s, fz - WashWater + 0.0005f, 0.001f, WaterWash);

            // Contornos de tinta (solo lo que cae dentro del recuadro) y olas en el lago.
            float inkZ = fz - InkFront + 0.0005f;
            Ring(b, valley, Vector2.one * rValley, 72, InkLine, inkZ, InkSoft);
            Ring(b, hill, Vector2.one * ValleyShape.HillRadius * s, 36, InkLine * 0.7f, inkZ, InkSoft);
            Ring(b, lake, ValleyShape.LakeRadii * s, 44, InkLine, inkZ, WaterInk);
            for (int i = 0; i < 3; i++)
            {
                Vector2 w = lake + new Vector2((i - 1) * 0.03f, (i % 2 == 0 ? 0.012f : -0.012f));
                Line(b, w + new Vector2(-0.009f, 0f), w + new Vector2(-0.003f, 0.003f), InkLine * 0.6f, inkZ, 0.001f, WaterInk);
                Line(b, w + new Vector2(-0.003f, 0.003f), w + new Vector2(0.003f, 0f), InkLine * 0.6f, inkZ, 0.001f, WaterInk);
                Line(b, w + new Vector2(0.003f, 0f), w + new Vector2(0.009f, 0.003f), InkLine * 0.6f, inkZ, 0.001f, WaterInk);
            }

            // Montañas sombreadas en el borde (fuera del valle y lejos de la rosa).
            Vector2 c = MapProjection.TableCenter;
            float side = MapProjection.TableSide;
            const float step = 0.062f;
            int n = 0;
            for (float x = c.x - side * 0.5f + 0.04f; x <= c.x + side * 0.5f - 0.04f; x += step)
                for (float y = c.y - side * 0.5f + 0.03f; y <= c.y + side * 0.5f - 0.06f; y += step, n++)
                {
                    var p = new Vector2(x + ((n * 7) % 5 - 2) * 0.004f, y + ((n * 3) % 4 - 1.5f) * 0.004f);
                    if (Vector2.Distance(p, valley) < rValley + 0.03f || Vector2.Distance(p, compass) < CompassRadius + 0.05f) continue;
                    Mountain(b, p, 0.9f + (n % 3) * 0.12f, fz);
                }

            // Bosques: arbolitos donde crecen árboles de verdad, sin tapar sellos ni portales.
            var avoid = new List<Vector2>();
            foreach (WorldZoneCatalog.Zone z in zones) avoid.Add(MapProjection.WorldToTable(z.x, z.z));
            foreach (WorldZoneCatalog.Zone z in portals) avoid.Add(MapProjection.PortalToTable(z.x, z.z));
            int t = 0;
            for (float wx = -ValleyShape.PlayableRadius; wx <= ValleyShape.PlayableRadius; wx += 6.5f)
                for (float wz = -ValleyShape.PlayableRadius; wz <= ValleyShape.PlayableRadius; wz += 6.5f, t++)
                {
                    float jx = wx + ((t * 13) % 7 - 3) * 0.6f, jz = wz + ((t * 5) % 7 - 3) * 0.6f;
                    if (t % 4 != 0 || !ValleyShape.CanPlantTree(jx, jz)) continue;   // entrega: un cuarto de los arbolitos (estaba recargado)
                    Vector2 p = MapProjection.WorldToTable(jx, jz);
                    if (!MapProjection.InsideTable(p, 0.012f) || Near(p, avoid, MapProjection.MarkerRadius + 0.016f)) continue;
                    Tree(b, p, fz);
                }

            // Caminos punteados.
            foreach (Vector2[] path in ValleyShape.Paths)
                for (int i = 0; i + 1 < path.Length; i++)
                    Dashed(b, path[i], path[i + 1], fz);

            Compass(b, compass, fz);
        }

        private static bool Near(Vector2 p, List<Vector2> points, float distance)
        {
            foreach (Vector2 q in points) if ((p - q).sqrMagnitude < distance * distance) return true;
            return false;
        }

        /// <summary>Montaña de grabado: ladera izquierda sombreada, contorno de tinta y dos rayas de sombreado.</summary>
        private static void Mountain(LowPolyMesh b, Vector2 p, float k, float fz)
        {
            float w = 0.026f * k, h = 0.036f * k;
            Vector2 top = p + new Vector2(0f, h), left = p + new Vector2(-w, 0f), right = p + new Vector2(w, 0f), foot = p + new Vector2(w * 0.1f, 0f);
            Flat(b, left, top, foot, fz - InkFlat, MountainShade);
            float z = fz - InkFront + 0.0005f;
            Line(b, left, top, InkLine * 0.8f, z, 0.001f, Ink);
            Line(b, top, right, InkLine * 0.8f, z, 0.001f, Ink);
            Line(b, left + new Vector2(w * 0.35f, h * 0.12f), left + new Vector2(w * 0.55f, h * 0.45f), InkLine * 0.5f, z, 0.001f, InkSoft);
            Line(b, left + new Vector2(w * 0.65f, h * 0.1f), left + new Vector2(w * 0.8f, h * 0.38f), InkLine * 0.5f, z, 0.001f, InkSoft);
        }

        /// <summary>Arbolito: copa redonda y tronco de tinta.</summary>
        private static void Tree(LowPolyMesh b, Vector2 p, float fz)
        {
            Line(b, p + new Vector2(0f, -0.007f), p, InkLine * 0.6f, fz - InkFront + 0.0005f, 0.001f, Ink);
            Ellipse(b, p + new Vector2(0f, 0.002f), new Vector2(0.0058f, 0.0062f), fz - InkFlat, Forest, 10, 0f);
        }

        /// <summary>Tramo de camino punteado (rayitas de tinta), recortado al recuadro.</summary>
        private static void Dashed(LowPolyMesh b, Vector2 worldFrom, Vector2 worldTo, float fz)
        {
            const float dash = 0.008f, gap = 0.0055f;
            Vector2 a = MapProjection.WorldToTable(worldFrom.x, worldFrom.y), c = MapProjection.WorldToTable(worldTo.x, worldTo.y);
            float length = Vector2.Distance(a, c);
            if (length < 1e-5f) return;
            Vector2 dir = (c - a) / length;
            float z = fz - InkFront + 0.0005f;
            for (float d = 0f; d < length; d += dash + gap)
            {
                Vector2 p0 = a + dir * d, p1 = a + dir * Mathf.Min(length, d + dash);
                if (!MapProjection.InsideTable(p0, 0.004f) || !MapProjection.InsideTable(p1, 0.004f)) continue;
                Line(b, p0, p1, InkLine * 1.2f, z, 0.001f, PathInk);
            }
        }

        private const float CompassRadius = 0.034f;

        /// <summary>Rosa de los vientos de 8 puntas (la del norte en rojo) con un aro de tinta.</summary>
        private static void Compass(LowPolyMesh b, Vector2 c, float fz)
        {
            float z = fz - AccentFront;
            Ring(b, c, Vector2.one * CompassRadius * 0.62f, 32, InkLine * 0.6f, fz - InkFront + 0.0005f, Ink);
            for (int i = 0; i < 8; i++)
            {
                float a = (90f - i * 45f) * Mathf.Deg2Rad;
                bool main = i % 2 == 0;
                float len = main ? CompassRadius : CompassRadius * 0.55f, wid = main ? 0.0075f : 0.005f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), perp = new Vector2(-dir.y, dir.x);
                Vector2 tip = c + dir * len;
                Color dark = i == 0 ? Red : Ink, light = i == 0 ? new Color(0.85f, 0.4f, 0.32f) : Light;
                float zi = main ? z : z + 0.0005f;   // las puntas cortas quedan detrás de las largas
                Flat(b, c, tip, c + perp * wid, zi, dark);
                Flat(b, c, c - perp * wid, tip, zi, light);
            }
        }

        // ---------------------------------------------------------------- marcadores

        /// <summary>Sello de lacre: disco del color de la zona con el borde más oscuro e irregular, de z = 0 local hacia −Z.</summary>
        private static LowPolyMesh SealMesh(Color color, float radius, float depth, int sides)
        {
            var b = new LowPolyMesh();
            Matrix4x4 m = Matrix4x4.Rotate(Quaternion.Euler(-90f, 0f, 0f));   // +Y del cilindro → −Z (hacia quien mira)
            Color rim = color * 0.62f; rim.a = 1f;
            b.Frustum(m, radius + 0.0035f, radius + 0.002f, 0f, depth - 0.003f, sides, rim);
            b.Frustum(m * Matrix4x4.Rotate(Quaternion.Euler(0f, 180f / sides, 0f)), radius, radius * 0.94f, 0f, depth, sides, color);
            return b;
        }

        /// <summary>
        /// Símbolo de un portal en el mapa: medallón oscuro con aro dorado y el sigilo del portal (el mismo de sus anillos y de su
        /// escalón) en dorado encima. Sin código, un rombo dorado.
        /// </summary>
        private static LowPolyMesh PortalRoundelMesh(List<List<List<Vector2>>> code)
        {
            var b = new LowPolyMesh();
            Matrix4x4 m = Matrix4x4.Rotate(Quaternion.Euler(-90f, 0f, 0f));
            float r = MapProjection.PortalRadius + 0.004f, depth = MapProjection.MarkerDepth - 0.004f;
            b.Frustum(m, r + 0.0025f, r + 0.0025f, 0f, depth - 0.001f, 24, Gold);
            b.Frustum(m, r, r, 0f, depth, 24, Roundel);
            if (code.Count > 0) InkGlyph(b, code[0], Vector2.zero, r * 1.45f, -depth - 0.0005f, GlyphLineMap, Gold);
            else b.Frustum(m, r * 0.5f, r * 0.5f, depth, depth + 0.001f, 4, Gold);
            return b;
        }

        /// <summary>Código del portal en la leyenda: sus glifos en fila (sigilo primero), en dorado oscuro sobre el pergamino.</summary>
        private static LowPolyMesh LegendCodeMesh(List<List<List<Vector2>>> code, float left, float size, float step)
        {
            var b = new LowPolyMesh();
            float z = -MapProjection.LegendChipDepth;
            for (int i = 0; i < code.Count; i++)
                InkGlyph(b, code[i], new Vector2(left + step * (i + 0.5f), 0f), size, z, GlyphLineLegend, GoldInk);
            if (code.Count == 0)
            {
                Matrix4x4 m = Matrix4x4.Translate(new Vector3(left + step * 0.5f, 0f, 0f)) * Matrix4x4.Rotate(Quaternion.Euler(-90f, 0f, 0f));
                b.Frustum(m, size * 0.4f, size * 0.4f, 0f, MapProjection.LegendChipDepth, 4, GoldInk);
            }
            return b;
        }

        /// <summary>«Estás aquí»: cruz roja con un punto al centro, alrededor del origen local (la pone cada tablero en su lugar).</summary>
        private static LowPolyMesh HereMesh()
        {
            var b = new LowPolyMesh();
            float fz = MapProjection.FaceZ, z = fz - HereFront + 0.0005f;
            const float arm = 0.011f, w = 0.0042f;
            Line(b, new Vector2(-arm, -arm), new Vector2(arm, arm), w, z, 0.001f, Red);
            Line(b, new Vector2(-arm, arm), new Vector2(arm, -arm), w, z + 0.0002f, 0.0006f, Red);
            return b;
        }

        /// <summary>Barra de resaltado de una fila: dorada, de 2 mm, con un filete rojo a la izquierda, de z = 0 hacia −Z.</summary>
        private static LowPolyMesh BarMesh(float width, float height)
        {
            var b = new LowPolyMesh();
            float d = MapProjection.LegendBarDepth;
            b.Box(Matrix4x4.Translate(new Vector3(0f, 0f, -d * 0.5f)), new Vector3(width, height, d), LegendBar);
            const float accent = 0.006f;
            b.Box(Matrix4x4.Translate(new Vector3(-width * 0.5f + accent * 0.5f, 0f, -d * 0.5f - 0.0005f)), new Vector3(accent, height, d + 0.001f), Red);
            return b;
        }

        // ---------------------------------------------------------------- primitivas de dibujo

        /// <summary>
        /// Glifo de tinta en el plano del cuadro: plantilla en [0, 1] (Y arriba) centrada en <paramref name="center"/>, de lado
        /// <paramref name="size"/>, con trazos de <paramref name="line"/> m y el frente en <paramref name="zFront"/>. Sin espejar:
        /// el cuadro se mira desde −Z, con +X a la derecha.
        /// </summary>
        private static void InkGlyph(LowPolyMesh b, List<List<Vector2>> strokes, Vector2 center, float size, float zFront, float line, Color color)
        {
            const float relief = 0.001f;
            float z = zFront + relief * 0.5f, minSegment = size * 0.07f;
            foreach (List<Vector2> stroke in strokes)
            {
                if (stroke == null || stroke.Count == 0) continue;
                Vector2 prev = center + (stroke[0] - new Vector2(0.5f, 0.5f)) * size;
                if (stroke.Count == 1)
                {
                    b.Box(Matrix4x4.Translate(new Vector3(prev.x, prev.y, z)), new Vector3(line * 1.6f, line * 1.6f, relief), color);
                    continue;
                }
                for (int i = 1; i < stroke.Count; i++)
                {
                    Vector2 p = center + (stroke[i] - new Vector2(0.5f, 0.5f)) * size;
                    if ((p - prev).magnitude < minSegment && i < stroke.Count - 1) continue;
                    Line(b, prev, p, line, z, relief, color);
                    prev = p;
                }
            }
        }

        /// <summary>Raya recta en el plano del cuadro (caja fina de <paramref name="depth"/> centrada en <paramref name="z"/>), con las puntas redondeadas por el largo extra.</summary>
        private static void Line(LowPolyMesh b, Vector2 a, Vector2 c, float width, float z, float depth, Color color)
        {
            Vector2 d = c - a;
            if (d.sqrMagnitude < 1e-10f) return;
            Vector2 mid = (a + c) * 0.5f;
            b.Box(Matrix4x4.TRS(new Vector3(mid.x, mid.y, z), Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg), Vector3.one),
                new Vector3(d.magnitude + width * 0.6f, width, depth), color);
        }

        /// <summary>Triángulo plano en z, con el frente hacia −Z sin importar el orden en que vengan los puntos.</summary>
        private static void Flat(LowPolyMesh b, Vector2 p0, Vector2 p1, Vector2 p2, float z, Color color)
        {
            // Visto desde −Z (x a la derecha, y arriba), el frente es el sentido horario: área con signo negativa.
            float area = (p1.x - p0.x) * (p2.y - p0.y) - (p2.x - p0.x) * (p1.y - p0.y);
            if (area > 0f) (p1, p2) = (p2, p1);
            b.Tri(new Vector3(p0.x, p0.y, z), new Vector3(p1.x, p1.y, z), new Vector3(p2.x, p2.y, z), color);
        }

        /// <summary>Elipse plana en z (abanico de frente hacia −Z); con clampMargin > 0 se recorta al área del mapa.</summary>
        private static void Ellipse(LowPolyMesh b, Vector2 center, Vector2 radii, float z, Color color, int sides, float clampMargin)
        {
            Vector3 P(int i)
            {
                float a = i * Mathf.PI * 2f / sides;
                var p = center + new Vector2(Mathf.Cos(a) * radii.x, Mathf.Sin(a) * radii.y);
                if (clampMargin > 0f) p = MapProjection.ClampToTable(p, clampMargin);
                return new Vector3(p.x, p.y, z);
            }
            Vector3 c = new Vector3(center.x, center.y, z);
            // Sentido horario visto desde −Z (normal hacia la habitación): centro, siguiente, actual.
            for (int i = 0; i < sides; i++) b.Tri(c, P(i + 1), P(i), color);
        }

        /// <summary>Contorno de una elipse en tinta; los tramos que salen del recuadro no se dibujan.</summary>
        private static void Ring(LowPolyMesh b, Vector2 center, Vector2 radii, int sides, float width, float z, Color color)
        {
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector2 p0 = center + new Vector2(Mathf.Cos(a0) * radii.x, Mathf.Sin(a0) * radii.y);
                Vector2 p1 = center + new Vector2(Mathf.Cos(a1) * radii.x, Mathf.Sin(a1) * radii.y);
                if (!MapProjection.InsideTable(p0, 0.003f) || !MapProjection.InsideTable(p1, 0.003f)) continue;
                Line(b, p0, p1, width, z, 0.001f, color);
            }
        }

        /// <summary>Tira plana entre dos puntos del mundo, recortada al área del mapa; z es el centro del espesor.</summary>
        private static void Strip(LowPolyMesh b, Vector2 worldFrom, Vector2 worldTo, float width, float z, float depth, Color color)
        {
            Vector2 a = MapProjection.ClampToTable(MapProjection.WorldToTable(worldFrom.x, worldFrom.y), 0.004f);
            Vector2 c = MapProjection.ClampToTable(MapProjection.WorldToTable(worldTo.x, worldTo.y), 0.004f);
            Line(b, a, c, width, z, depth, color);
        }

        /// <summary>Lugar de la rosa de los vientos: esquina de arriba a la izquierda del mapa, en la montaña.</summary>
        private static Vector2 CompassAt() =>
            MapProjection.TableCenter + new Vector2(-MapProjection.TableSide * 0.5f + 0.06f, MapProjection.TableSide * 0.5f - 0.075f);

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

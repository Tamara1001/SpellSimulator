using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests
{
    /// <summary>Tableros del mapa en una textura (mapa31): reparto de la textura, capa que se mueve y presupuesto de triángulos.</summary>
    public class MapBoardPaintedTests
    {
        private static List<(string name, RectInt rect)> Painted()
        {
            var all = new List<(string, RectInt)>
            {
                ("cara", MapBoardAtlas.Face().Pixels), ("leyenda encendida", MapBoardAtlas.LitLegend().Pixels), ("crema", MapBoardAtlas.Swatch),
            };
            for (int i = 0; i < MapBoardSites.All.Length; i++) all.Add(($"parche {i}", Patch(i).Pixels));
            return all;
        }

        private static Vector2 Here(int i) => MapProjection.WorldToTable(MapBoardSites.All[i].Viewer.x, MapBoardSites.All[i].Viewer.y);
        private static MapBoardAtlas.Region Patch(int i) => MapBoardAtlas.Patch(i, Here(i));

        [Test]
        public void Textura_LasZonasEntranYNoSePisan()
        {
            Assert.LessOrEqual(MapBoardSites.All.Length, MapBoardAtlas.MaxPatches);
            var all = Painted();
            for (int i = 0; i < all.Count; i++)
            {
                RectInt r = all[i].rect;
                Assert.IsTrue(r.xMin >= 0 && r.yMin >= 0 && r.xMax <= MapBoardAtlas.Size && r.yMax <= MapBoardAtlas.Size, $"{all[i].name} se sale: {r}");
                for (int j = 0; j < i; j++) Assert.IsFalse(r.Overlaps(all[j].rect), $"{all[i].name} pisa {all[j].name}");
            }
        }

        [Test]
        public void Textura_CadaZonaTieneSobranteParaLosMipmaps()
        {
            float w = MapBoardAtlas.HalfWidth, h = MapBoardAtlas.HalfHeight, half = MapProjection.ColumnWidth * 0.5f;
            AssertInside(MapBoardAtlas.Face(), new Vector2(-w, -h), new Vector2(w, h));
            AssertInside(MapBoardAtlas.LitLegend(), new Vector2(MapProjection.ColumnX - half, MapProjection.LegendBottom),
                new Vector2(MapProjection.ColumnX + half, MapProjection.LegendTop));
            var p = new Vector2(MapBoardAtlas.PatchHalfWidth, MapBoardAtlas.PatchHalfHeight);
            for (int i = 0; i < MapBoardSites.All.Length; i++)
            {
                Vector2 c = MapBoardAtlas.PatchCenter(Here(i));
                AssertInside(Patch(i), c - p, c + p);
            }
        }

        private static void AssertInside(MapBoardAtlas.Region region, Vector2 min, Vector2 max)
        {
            const float margin = MapBoardAtlas.Bleed - 1f;
            foreach (Vector2 corner in new[] { min, max, new Vector2(min.x, max.y), new Vector2(max.x, min.y) })
            {
                Vector2 px = region.ToPixel(corner);
                Assert.IsTrue(px.x >= region.Pixels.xMin + margin && px.x <= region.Pixels.xMax - margin
                    && px.y >= region.Pixels.yMin + margin && px.y <= region.Pixels.yMax - margin, $"{corner} cae en {px}, fuera de {region.Pixels}");
            }
        }

        [Test]
        public void Parche_QuedaAdentroDeLaCaraYTapaLaCruzYElRotulo()
        {
            for (int i = 0; i < MapBoardSites.All.Length; i++)
            {
                Vector2 here = Here(i), c = MapBoardAtlas.PatchCenter(here), label = MapBoardAtlas.HereLabel(here);
                Assert.Less(Mathf.Abs(c.x) + MapBoardAtlas.PatchHalfWidth, MapBoardAtlas.HalfWidth);
                Assert.Less(Mathf.Abs(c.y) + MapBoardAtlas.PatchHalfHeight, MapBoardAtlas.HalfHeight);
                Assert.Less(Mathf.Abs(here.y - c.y) + 0.012f, MapBoardAtlas.PatchHalfHeight, "la cruz");
                Assert.Less(Mathf.Abs(label.y - c.y) + 0.012f, MapBoardAtlas.PatchHalfHeight, "el rótulo");
            }
        }

        [Test]
        public void Cara_EnNueveCuadrosDentroDelPresupuesto()
        {
            for (int i = 0; i < MapBoardSites.All.Length; i++)
            {
                var b = new LowPolyMesh();
                MapTowerMap.Face(b, i, Here(i));
                Assert.AreEqual(18, b.TriangleCount);
            }
            // 8 cajas (marco, respaldo, postes y alero) + la cara, por tablero.
            Assert.Less(MapBoardSites.All.Length * (8 * 12 + 18), 600);
        }

        [Test]
        public void Columna_EntraEnLaHojaClaraConMargen()
        {
            const float margin = 0.008f;
            Assert.LessOrEqual(MapProjection.ColumnX + MapProjection.ColumnWidth * 0.5f, MapProjection.SheetHalfWidth - margin);
            Assert.GreaterOrEqual(MapProjection.LegendBottom, -MapProjection.SheetHalfHeight + margin);
            // 16 zonas, el título «Portales» y 5 portales: el sello con su borde no pisa al vecino.
            float rowH = MapProjection.LegendRowHeight(MapProjection.LegendRows(16, 5));
            Assert.Less(MapProjection.LegendChipRadius * (1f + 0.0035f / MapProjection.MarkerRadius) * 2f, rowH);
            Assert.Greater(rowH, 0.03f);
        }

        [Test]
        public void Arroyo_SeCortaEnElRecuadro()
        {
            var center = new Vector2(-0.2f, 0f);
            Vector2[] strip = { new Vector2(-1f, -0.4f), new Vector2(-0.5f, -0.1f), new Vector2(-0.52f, -0.07f), new Vector2(-1.02f, -0.37f) };
            Vector2[] cut = MapBoardPaint.ClipToSquare(strip, center, 0.48f);
            Assert.GreaterOrEqual(cut.Length, 4);
            foreach (Vector2 p in cut) Assert.LessOrEqual(Mathf.Max(Mathf.Abs(p.x - center.x), Mathf.Abs(p.y - center.y)), 0.48f + 1e-5f);
            CollectionAssert.Contains(cut, strip[1]);
            Assert.AreEqual(0, MapBoardPaint.ClipToSquare(new[] { new Vector2(2f, 2f), new Vector2(3f, 2f), new Vector2(3f, 3f) }, center, 0.48f).Length);
        }

        [Test]
        public void Capa_MiraAlLectorYRespetaElLugarReservado()
        {
            var s = new MapOverlayShapes(3);
            Assert.IsTrue(s.AddHalo(new Vector2(0.1f, 0.2f), 1.2f, MapOverlayShapes.HaloLift));
            Assert.IsTrue(s.AddDisc(new Vector2(0.1f, 0.2f), 1.2f, MapOverlayShapes.HoverLift));
            Assert.IsTrue(s.AddDisc(new Vector2(-0.3f, 0.1f), 1f, MapOverlayShapes.DiscLift));
            Assert.IsTrue(s.AddRow(2, 0.03f));
            Assert.AreEqual((3 * 12 + 2) * 3, s.IndexCount);
            for (int i = 0; i < s.IndexCount; i += 3)
            {
                Vector3 a = s.Vertices[s.Triangles[i]], b = s.Vertices[s.Triangles[i + 1]], c = s.Vertices[s.Triangles[i + 2]];
                Assert.Less(Vector3.Cross(b - a, c - a).z, 0f, $"triángulo {i / 3} de espaldas");
            }
            for (int i = 0; i < s.VertexCount; i++) Assert.Less(s.Vertices[i].z, MapProjection.FaceZ, "tiene que quedar delante del pergamino");
            Assert.IsFalse(s.AddDisc(Vector2.zero, 1f, MapOverlayShapes.DiscLift), "sin lugar, no dibuja");
            Assert.IsFalse(s.AddRow(0, 0.03f));
            s.Clear();
            Assert.IsTrue(s.VertexCount == 0 && s.IndexCount == 0);
        }

        [Test]
        public void Capa_ElDiscoEstiraLaPinturaQueTieneDebajo()
        {
            var s = new MapOverlayShapes(1);
            var center = new Vector2(-0.2f, 0.15f);
            s.AddDisc(center, 1.5f, MapOverlayShapes.DiscLift);
            for (int i = 0; i < MapOverlayShapes.Sides; i++)
            {
                Vector2 at = s.Vertices[i];
                Vector2 uv = MapBoardAtlas.Face().ToUv(center + (at - center) / 1.5f);
                Assert.AreEqual(uv.x, s.Uvs[i].x, 1e-5f);
                Assert.AreEqual(uv.y, s.Uvs[i].y, 1e-5f);
                Assert.AreEqual(1f, s.Uvs[i].z);
            }
        }

        [Test]
        public void Capa_LaFilaSaleDeLaColumnaEncendida()
        {
            const int rows = 22;
            float h = MapProjection.LegendRowHeight(rows);
            RectInt px = MapBoardAtlas.LitLegend().Pixels;
            var s = new MapOverlayShapes(1);
            for (int row = 0; row < rows; row++)
            {
                s.Clear();
                Assert.IsTrue(s.AddRow(row, h));
                for (int i = 0; i < 4; i++)
                {
                    Vector2 p = (Vector2)s.Uvs[i] * MapBoardAtlas.Size;
                    Assert.IsTrue(p.x > px.xMin && p.x < px.xMax && p.y > px.yMin && p.y < px.yMax, $"fila {row}: {p}");
                }
            }
        }
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using SpellSimulator.EditorTools.Map;
using SpellSimulator.World.Map;

namespace SpellSimulator.Tests
{
    /// <summary>Tableros del mapa (mapa-nexo20): dónde van, que no pisen caminos ni agua ni estructuras y que su «Estás aquí» entre en el dibujo.</summary>
    public class MapBoardSitesTests
    {
        [Test]
        public void ElPrimero_EsElDelNexo_ConSuNombreDeSiempre()
        {
            Assert.GreaterOrEqual(MapBoardSites.All.Length, 3, "el del Nexo y al menos dos más");
            Assert.AreEqual("TowerMap", MapBoardSites.All[0].ObjectName);
            Assert.AreEqual(SpawnRules.MapBoard, MapBoardSites.All[0].Position);
            Assert.AreEqual(ValleyShape.Spawn, MapBoardSites.All[0].Viewer);
            var names = new HashSet<string>();
            foreach (MapBoardSite s in MapBoardSites.All) Assert.IsTrue(names.Add(s.ObjectName), $"nombre repetido: {s.ObjectName}");
        }

        [Test]
        public void CadaTablero_SeLeeDeCerca_SinPisarCaminosAguaNiLaTorre()
        {
            foreach (MapBoardSite s in MapBoardSites.All)
            {
                Vector2 p = s.Position;
                Assert.That(Vector2.Distance(p, s.Viewer), Is.InRange(1.5f, 6f), $"{s.ObjectName}: el lector queda lejos");
                Assert.Greater(ValleyShape.PathDistance(p.x, p.y), ValleyShape.PathWidth * 0.5f + 0.9f, $"{s.ObjectName}: pisa un camino");
                Assert.IsFalse(ValleyShape.CanPlantTree(p.x, p.y), $"{s.ObjectName}: podría crecer un árbol encima");
                Assert.Greater(ValleyShape.Height(p.x, p.y), ValleyShape.WaterLevel + 0.4f, $"{s.ObjectName}: queda en el agua");
                Assert.Less(p.magnitude, ValleyShape.PlayableRadius - 5f, $"{s.ObjectName}: fuera del valle");
                Assert.Greater(Vector2.Distance(p, ValleyShape.TowerCenter), TowerBuilder.OuterRadius + 1.2f, $"{s.ObjectName}: dentro de la torre");
                Assert.IsTrue(MapProjection.InsideTable(MapProjection.WorldToTable(s.Viewer.x, s.Viewer.y), 0.02f),
                    $"{s.ObjectName}: «Estás aquí» cae fuera del dibujo");
            }
        }

        [Test]
        public void LosTableros_EstanRepartidos_YLejosDeLasEstructuras()
        {
            MapBoardSite[] all = MapBoardSites.All;
            for (int i = 0; i < all.Length; i++)
                for (int j = i + 1; j < all.Length; j++)
                    // 9 m: el de la salida de la torre y el del Nexo están a ~10 m, pero son dos lugares distintos (puerta / cruce).
                    Assert.Greater(Vector2.Distance(all[i].Position, all[j].Position), 9f, $"{all[i].ObjectName} y {all[j].ObjectName} están muy juntos");
            var sites = new List<WorldZoneCatalog.Zone>(MapTowerMap.LoadResolvedZones());
            sites.AddRange(MapTowerMap.LoadResolvedPortals());
            foreach (MapBoardSite s in all)
                foreach (WorldZoneCatalog.Zone z in sites)
                {
                    if (z.id == "tower") continue;   // el de la salida está al pie de la torre, a propósito (se mide contra el muro arriba)
                    Assert.Greater(Vector2.Distance(s.Position, z.Position), 5f, $"{s.ObjectName} queda encima de {z.id}");
                }
        }

        [Test]
        public void Outward_VaDelLectorAlTablero()
        {
            var site = new MapBoardSite("t", new Vector2(3f, 0f), new Vector2(0f, 0f));
            Assert.AreEqual(Vector2.right, MapBoardSites.Outward(site));
        }
    }
}

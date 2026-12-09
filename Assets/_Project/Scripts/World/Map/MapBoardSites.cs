using UnityEngine;

namespace SpellSimulator.World.Map
{
    /// <summary>
    /// Dónde hay un tablero con el mapa del valle (mapa-nexo20, Tamara 2026-12-09: el del Nexo y 2 o 3 más en puntos clave, del
    /// mismo estilo). Cada uno se lee parado en <see cref="MapBoardSite.Viewer"/>: el frente del tablero mira hacia ahí y la cruz
    /// roja «Estás aquí» del dibujo va en ese punto. Lógica pura (tests: MapBoardSitesTests); lo usa el generador MapTowerMap.
    /// Elegidos según el flujo del mapa (Docs/MAPA_FLUJO_PLAN.md): se sale de la torre-tutorial, se llega al Nexo y desde ahí
    /// se va al lago (oeste) o al Archivo (sur), el segundo centro del valle.
    /// </summary>
    public readonly struct MapBoardSite
    {
        /// <summary>Nombre del objeto en la escena (el del Nexo conserva «TowerMap»: lo buscan el smoke y la línea base).</summary>
        public readonly string ObjectName;

        /// <summary>Pie del tablero (XZ del mundo).</summary>
        public readonly Vector2 Position;

        /// <summary>Desde dónde se lo lee (XZ del mundo): el frente mira hacia acá y acá va «Estás aquí».</summary>
        public readonly Vector2 Viewer;

        public MapBoardSite(string objectName, Vector2 position, Vector2 viewer)
        {
            ObjectName = objectName; Position = position; Viewer = viewer;
        }
    }

    public static class MapBoardSites
    {
        /// <summary>
        /// Los tableros, el del Nexo primero.
        /// - Nexo: el de siempre, junto al cruce de caminos (<see cref="SpawnRules.MapBoard"/>); se lee desde el nexo.
        /// - Salida de la torre: en la meseta, a la izquierda de quien sale por la puerta (al sur), a 2 m del muro.
        /// - Lago: sobre el camino Nexo → orilla este, a 3,7 m del camino (lado norte) y a 1,3 radios del lago: en seco.
        /// - Archivo: junto al arco norte, donde termina la columna vertebral que baja del Nexo.
        /// </summary>
        public static readonly MapBoardSite[] All =
        {
            new MapBoardSite("TowerMap", SpawnRules.MapBoard, ValleyShape.Spawn),
            new MapBoardSite("TowerMap_TowerExit", new Vector2(2.6f, 8f), new Vector2(0f, 7.2f)),
            new MapBoardSite("TowerMap_Lake", new Vector2(-16.5f, -8f), new Vector2(-15.8f, -11.6f)),
            new MapBoardSite("TowerMap_Archive", new Vector2(-2.6f, -36.2f), new Vector2(0.6f, -37.4f)),
        };

        /// <summary>Hacia dónde mira la espalda del tablero (+Z local): del lector hacia el tablero, en el plano.</summary>
        public static Vector2 Outward(MapBoardSite site)
        {
            Vector2 d = site.Position - site.Viewer;
            return d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.up;
        }
    }
}

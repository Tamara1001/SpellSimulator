using UnityEngine;
using SpellSimulator.World;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Comportamiento de las baldosas WHA (Docs/WHA_MODELOS.md): a cada baldosa del <see cref="WhaTilePath"/> que coloca ARTE
    /// (<see cref="MapWhaTiles"/>) le agrega un BoxCollider trigger encima y un <see cref="GlowTile"/>, que la ilumina cuando
    /// el jugador la pisa. Corre después de MapWhaTiles; no toca su malla ni su material.
    /// </summary>
    public static class MapGlowTiles
    {
        /// <summary>Alto del trigger sobre la baldosa (lo atraviesa el CharacterController al caminar).</summary>
        private const float TriggerHeight = 1.2f;

        public static int Attach(Transform map)
        {
            var path = map.GetComponentInChildren<WhaTilePath>(true);
            if (path == null)
            {
                Debug.LogWarning("[WHA] no hay WhaTilePath en el mapa: baldosas sin brillo.");
                return 0;
            }
            int count = 0;
            foreach (Renderer tile in path.Tiles)
            {
                if (tile == null || !tile.TryGetComponent(out MeshFilter mf) || mf.sharedMesh == null) continue;
                Bounds b = mf.sharedMesh.bounds;
                var trigger = tile.gameObject.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.center = new Vector3(b.center.x, b.max.y + TriggerHeight * 0.5f, b.center.z);
                trigger.size = new Vector3(b.size.x, TriggerHeight, b.size.z);
                tile.gameObject.AddComponent<GlowTile>().Configure(tile);
                count++;
            }
            Debug.Log($"[Mapa] baldosas que se iluminan al pisarlas: {count}");
            return count;
        }
    }
}

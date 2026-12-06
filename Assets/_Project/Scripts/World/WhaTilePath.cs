using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Tramo de baldosas WHA cerca del Nexo (ARTE A2; lo coloca MapWhaTiles). Es el punto de enganche para el comportamiento de
    /// PORTALES ("las baldosas se encienden al pisarlas"): <see cref="Tiles"/> trae los renderers en orden por el camino (Nexo ->
    /// laboratorio) y <see cref="TileAt"/> dice que baldosa hay bajo un punto. Las baldosas no son estaticas, asi que se pueden
    /// encender una por una con un MaterialPropertyBlock o cambiando su malla. Este componente no hace nada por si solo.
    /// </summary>
    public class WhaTilePath : MonoBehaviour
    {
        [SerializeField] private Renderer[] tiles = new Renderer[0];

        /// <summary>Radio horizontal de cada baldosa (m) para <see cref="TileAt"/>.</summary>
        public const float TileRadius = 0.3f;

        public IReadOnlyList<Renderer> Tiles => tiles;

        public void Configure(Renderer[] ordered) => tiles = ordered ?? new Renderer[0];

        /// <summary>Indice de la baldosa mas cercana bajo <paramref name="world"/> (en XZ, a menos de <paramref name="radius"/>), o -1.</summary>
        public int TileAt(Vector3 world, float radius = TileRadius)
        {
            int best = -1;
            float bestSq = radius * radius;
            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] == null) continue;
                Vector3 d = tiles[i].transform.position - world;
                float sq = d.x * d.x + d.z * d.z;
                if (sq < bestSq) { bestSq = sq; best = i; }
            }
            return best;
        }
    }
}

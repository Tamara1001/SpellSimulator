using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Altura del terreno tal como se dibuja (suavizado13). El terreno es una grilla de celdas de <see cref="Cell"/> m con la
    /// diagonal alternada (<c>MapBuilder.BuildTerrain</c>): entre los nodos la superficie es plana por triángulo, no la curva de
    /// <c>ValleyShape.Height</c>. El pasto se apoyaba en la curva: en lo convexo (lomas, la barranca del lago) quedaba flotando
    /// sobre el piso que se ve, y en lo cóncavo se enterraba. Con esto se apoya en el triángulo real.
    /// </summary>
    public static class TerrainSurface
    {
        public const float Cell = 2.5f;

        /// <summary>Altura en (x, z) sobre los triángulos de la grilla que arranca en -<paramref name="half"/>.</summary>
        public static float Height(float x, float z, float half, System.Func<float, float, float> nodeHeight)
        {
            int i = Mathf.FloorToInt((x + half) / Cell), j = Mathf.FloorToInt((z + half) / Cell);
            float x0 = -half + i * Cell, z0 = -half + j * Cell, x1 = x0 + Cell, z1 = z0 + Cell;
            float u = Mathf.Clamp01((x - x0) / Cell), v = Mathf.Clamp01((z - z0) / Cell);
            float ha = nodeHeight(x0, z0), hb = nodeHeight(x0, z1), hc = nodeHeight(x1, z1), hd = nodeHeight(x1, z0);
            if (((i + j) & 1) == 0)   // diagonal a-c: triángulos (a, b, c) y (a, c, d)
                return v >= u ? ha + (hc - hb) * u + (hb - ha) * v : ha + (hd - ha) * u + (hc - hd) * v;
            // diagonal b-d: triángulos (a, b, d) y (b, c, d)
            return u + v <= 1f ? ha + (hd - ha) * u + (hb - ha) * v : hc + (hb - hc) * (1f - u) + (hd - hc) * (1f - v);
        }
    }
}

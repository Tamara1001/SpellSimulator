using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Separa las cabezas de las flores 3D de los GrassChunks (MapDetails.Flower: petalos y centro de colores fijos) del resto
    /// de la malla, para reemplazarlas por sprites (FoliageCards.BuildFlowerPatch) y dejar el tallo 3D. Logica pura: recibe los
    /// arrays de la malla y devuelve los triangulos que quedan y una cabeza por flor (posicion y tipo).
    /// </summary>
    public static class GrassFlowerHeads
    {
        /// <summary>Tipo de flor 3D, igual que MapDetails.Flower.</summary>
        public const int Daisy = 0, Bluebell = 1, Poppy = 2;
        private const float ColorTolerance = 0.02f;
        private const float ClusterRadius = 0.13f;

        public struct Head
        {
            public Vector3 Position;
            public int Kind;
        }

        /// <summary>Tipo de flor del color (o -1 si no es de una cabeza).</summary>
        public static int KindOf(Color c)
        {
            if (Same(c, MapDetails.DaisyPetal) || Same(c, MapDetails.DaisyCenter)) return Daisy;
            if (Same(c, MapDetails.Bluebell)) return Bluebell;
            if (Same(c, MapDetails.Poppy) || Same(c, MapDetails.PoppyCenter)) return Poppy;
            return -1;
        }

        /// <summary>
        /// Saca de <paramref name="triangles"/> los triangulos de cabezas (los tres vertices de color de cabeza) y los agrupa
        /// en flores (centroides a menos de 13 cm y mismo tipo). <paramref name="kept"/> = indices que quedan (tallos, pasto).
        /// </summary>
        public static List<Head> Split(Vector3[] vertices, Color[] colors, int[] triangles, out int[] kept)
        {
            var keep = new List<int>(triangles.Length);
            var heads = new List<Head>();
            var sums = new List<Vector3>();
            var counts = new List<int>();
            var tops = new List<float>();
            for (int t = 0; t < triangles.Length; t += 3)
            {
                int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
                int kind = KindOf(colors[a]);
                if (kind < 0 || KindOf(colors[b]) != kind || KindOf(colors[c]) != kind)
                {
                    keep.Add(a); keep.Add(b); keep.Add(c);
                    continue;
                }
                Vector3 centroid = (vertices[a] + vertices[b] + vertices[c]) / 3f;
                float top = Mathf.Max(vertices[a].y, Mathf.Max(vertices[b].y, vertices[c].y));
                int found = -1;
                for (int h = heads.Count - 1; h >= 0 && found < 0; h--)
                {
                    if (heads[h].Kind != kind) continue;
                    Vector3 mean = sums[h] / counts[h];
                    if (new Vector2(mean.x - centroid.x, mean.z - centroid.z).magnitude < ClusterRadius) found = h;
                }
                if (found < 0)
                {
                    heads.Add(new Head { Kind = kind });
                    sums.Add(Vector3.zero);
                    counts.Add(0);
                    tops.Add(float.MinValue);
                    found = heads.Count - 1;
                }
                sums[found] += centroid;
                counts[found]++;
                tops[found] = Mathf.Max(tops[found], top);
            }
            for (int h = 0; h < heads.Count; h++)
            {
                Vector3 mean = sums[h] / counts[h];
                heads[h] = new Head { Kind = heads[h].Kind, Position = new Vector3(mean.x, tops[h], mean.z) };
            }
            kept = keep.ToArray();
            return heads;
        }

        private static bool Same(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < ColorTolerance && Mathf.Abs(a.g - b.g) < ColorTolerance && Mathf.Abs(a.b - b.b) < ColorTolerance;
    }
}

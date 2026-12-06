using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Matematica pura para fractura y desprendimiento de piezas de malla: deteccion de islas conexas,
    /// limites por isla, subdivision por tamaño, liberacion progresiva al quemar, masa por volumen y reciclaje.
    /// </summary>
    public static class FractureMath
    {
        /// <summary>Tolerancia de soldadura por posicion al detectar islas (m).</summary>
        public const float WeldEpsilon = 0.0005f;

        /// <summary>Tamaño minimo del lado mayor para subdividir una pieza (m).</summary>
        public const float SplitMinSize = 0.6f;

        private const float MinPieceMass = 0.05f;

        /// <summary>
        /// Agrupa triangulos en islas (componentes conexos). Dos triangulos pertenecen a la misma isla
        /// si comparten un vertice por indice o por posicion cuantizada a <see cref="WeldEpsilon"/>.
        /// Escribe en <paramref name="triangleIsland"/> un identificador compacto 0..n-1 en orden de primera aparicion
        /// y devuelve la cantidad de islas.
        /// </summary>
        public static int Islands(Vector3[] vertices, int[] triangles, int[] triangleIsland)
        {
            if (vertices == null || triangles == null || triangleIsland == null) return 0;

            int vCount = vertices.Length;
            int triCount = Mathf.Min(triangles.Length / 3, triangleIsland.Length);
            if (vCount == 0 || triCount == 0) return 0;

            int[] parent = new int[vCount];
            for (int i = 0; i < vCount; i++) parent[i] = i;

            // Suelda vertices coincidentes por posicion cuantizada antes de unir triangulos.
            float invEps = 1f / WeldEpsilon;
            var welded = new Dictionary<Vector3Int, int>(vCount);
            for (int i = 0; i < vCount; i++)
            {
                Vector3 p = vertices[i];
                var key = new Vector3Int(
                    Mathf.RoundToInt(p.x * invEps),
                    Mathf.RoundToInt(p.y * invEps),
                    Mathf.RoundToInt(p.z * invEps));
                if (welded.TryGetValue(key, out int rep))
                {
                    Union(parent, rep, i);
                }
                else
                {
                    welded.Add(key, i);
                }
            }

            for (int t = 0; t < triCount; t++)
            {
                int b = t * 3;
                int i0 = triangles[b];
                int i1 = triangles[b + 1];
                int i2 = triangles[b + 2];
                Union(parent, i0, i1);
                Union(parent, i0, i2);
            }

            // Compacta las raices a ids 0..n-1 respetando el orden de primera aparicion.
            int[] rootToIsland = new int[vCount];
            for (int i = 0; i < vCount; i++) rootToIsland[i] = -1;

            int islandCount = 0;
            for (int t = 0; t < triCount; t++)
            {
                int root = Find(parent, triangles[t * 3]);
                int id = rootToIsland[root];
                if (id < 0)
                {
                    id = islandCount++;
                    rootToIsland[root] = id;
                }
                triangleIsland[t] = id;
            }

            return islandCount;
        }

        /// <summary>Calcula el AABB de todos los vertices de los triangulos que pertenecen a <paramref name="island"/>.</summary>
        public static Bounds IslandBounds(Vector3[] vertices, int[] triangles, int[] triangleIsland, int island)
        {
            if (vertices == null || triangles == null || triangleIsland == null)
                return new Bounds(Vector3.zero, Vector3.zero);

            int triCount = Mathf.Min(triangles.Length / 3, triangleIsland.Length);
            bool any = false;
            Vector3 min = Vector3.zero;
            Vector3 max = Vector3.zero;

            for (int t = 0; t < triCount; t++)
            {
                if (triangleIsland[t] != island) continue;
                int b = t * 3;
                for (int k = 0; k < 3; k++)
                {
                    Vector3 v = vertices[triangles[b + k]];
                    if (!any)
                    {
                        min = v;
                        max = v;
                        any = true;
                    }
                    else
                    {
                        if (v.x < min.x) min.x = v.x;
                        if (v.y < min.y) min.y = v.y;
                        if (v.z < min.z) min.z = v.z;
                        if (v.x > max.x) max.x = v.x;
                        if (v.y > max.y) max.y = v.y;
                        if (v.z > max.z) max.z = v.z;
                    }
                }
            }

            if (!any) return new Bounds(Vector3.zero, Vector3.zero);
            return new Bounds((min + max) * 0.5f, max - min);
        }

        /// <summary>Cantidad de piezas en que conviene partir un volumen segun su lado mayor (1, 2 o 3).</summary>
        public static int SplitCount(Vector3 size)
        {
            float longest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            if (longest < SplitMinSize) return 1;
            return Mathf.Clamp(Mathf.CeilToInt(longest / SplitMinSize), 2, 3);
        }

        /// <summary>Eje mas largo de <paramref name="size"/>: 0 (X), 1 (Y) o 2 (Z). En empate gana el menor indice.</summary>
        public static int LongestAxis(Vector3 size)
        {
            if (size.x >= size.y && size.x >= size.z) return 0;
            if (size.y >= size.z) return 1;
            return 2;
        }

        /// <summary>Umbral de progreso de quemado (0..1) al que se suelta la pieza <paramref name="index"/> de <paramref name="count"/>.</summary>
        public static float ReleaseThreshold(int index, int count)
        {
            if (count <= 0) return 1f;
            return (index + 1f) / (count + 1f);
        }

        /// <summary>Cantidad de piezas cuyo umbral de liberacion ya fue alcanzado por <paramref name="burnProgress"/>.</summary>
        public static int ReleasedCount(float burnProgress, int count)
        {
            if (count <= 0) return 0;
            if (burnProgress >= 1f) return count;

            int released = 0;
            for (int i = 0; i < count; i++)
            {
                if (ReleaseThreshold(i, count) <= burnProgress) released++;
            }
            return released;
        }

        /// <summary>Masa proporcional al volumen de la pieza, con piso de 0.05 kg.</summary>
        public static float PieceMass(float totalMass, float pieceVolume, float totalVolume)
        {
            if (totalVolume <= 0f) return Mathf.Max(totalMass, MinPieceMass);
            return Mathf.Max(totalMass * (pieceVolume / totalVolume), MinPieceMass);
        }

        /// <summary>Indice del elemento dinamico con menor tiempo de aparicion; -1 si no hay ninguno dinamico.</summary>
        public static int OldestDynamic(float[] spawnTimes, bool[] dynamic, int count)
        {
            if (spawnTimes == null || dynamic == null || count <= 0) return -1;

            int limit = Mathf.Min(count, Mathf.Min(spawnTimes.Length, dynamic.Length));
            int oldest = -1;
            float oldestTime = float.PositiveInfinity;

            for (int i = 0; i < limit; i++)
            {
                if (!dynamic[i]) continue;
                if (spawnTimes[i] < oldestTime)
                {
                    oldestTime = spawnTimes[i];
                    oldest = i;
                }
            }
            return oldest;
        }

        /// <summary>Intensidad de viento minima para empezar a soltar uniones.</summary>
        public const float WindLoosenMinIntensity = 0.6f;
        /// <summary>Impacto por segundo con viento pleno sobre un prop de hasta <see cref="WindLoosenReferenceMass"/> (madera: ~1,4 s).</summary>
        public const float WindLoosenGain = 0.7f;
        public const float WindLoosenReferenceMass = 20f;

        /// <summary>
        /// Viento fuerte sobre un prop pre-fracturado: impacto por segundo que se suma a su exposicion (pasa por <c>ReactionModel</c>,
        /// asi la rotura viaja por red como cualquier otra). Cero debajo del umbral; lo pesado aguanta proporcionalmente mas.
        /// </summary>
        public static float WindLoosenImpact(float intensity, float mass)
        {
            if (intensity < WindLoosenMinIntensity) return 0f;
            float t = Mathf.Clamp01((intensity - WindLoosenMinIntensity) / (1f - WindLoosenMinIntensity));
            return t * WindLoosenGain / Mathf.Max(mass / WindLoosenReferenceMass, 1f);
        }

        private static int Find(int[] parent, int x)
        {
            int root = x;
            while (parent[root] != root) root = parent[root];
            while (parent[x] != root)
            {
                int next = parent[x];
                parent[x] = root;
                x = next;
            }
            return root;
        }

        private static void Union(int[] parent, int a, int b)
        {
            int ra = Find(parent, a);
            int rb = Find(parent, b);
            if (ra != rb) parent[rb] = ra;
        }
    }
}

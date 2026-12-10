using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Reparto del suelo del valle en trozos de <see cref="SoftGroundMath.ChunkSize"/> (optim27a, C1). Lo usan las dos puntas: el juego
    /// (<see cref="SoftGround"/>, que dibuja la copia y recalcula un trozo por cráter) y el Build del mapa (<c>SoftGroundBake</c>, que deja
    /// los colliders de cada trozo hechos en la escena para no cocinarlos al cargar). Las dos tienen que dar exactamente los mismos
    /// trozos: por eso viven acá, sin MonoBehaviour y con test.
    /// </summary>
    public static class SoftGroundSplit
    {
        /// <summary>
        /// Ordena los triángulos de <paramref name="triangles"/> por trozo (según su centro). <paramref name="ordered"/> trae los mismos
        /// índices agrupados; el trozo k ocupa [<paramref name="chunkStart"/>[k], +<paramref name="chunkCount"/>[k]) (en índices, 3 por triángulo).
        /// </summary>
        public static void Split(Vector3[] vertices, int[] triangles, out int[] ordered, out int[] chunkStart, out int[] chunkCount)
        {
            int chunks = SoftGroundMath.ChunksPerSide;
            int nChunks = chunks * chunks;
            chunkStart = new int[nChunks];
            chunkCount = new int[nChunks];
            var chunkOf = new int[triangles.Length / 3];
            for (int t = 0; t + 2 < triangles.Length; t += 3)
            {
                int k = ChunkOfTriangle(vertices, triangles, t);
                chunkOf[t / 3] = k;
                chunkCount[k] += 3;
            }
            for (int k = 1; k < nChunks; k++) chunkStart[k] = chunkStart[k - 1] + chunkCount[k - 1];
            ordered = new int[chunkOf.Length * 3];
            var fill = new int[nChunks];
            for (int t = 0; t + 2 < triangles.Length; t += 3)
            {
                int k = chunkOf[t / 3];
                int at = chunkStart[k] + fill[k];
                ordered[at] = triangles[t]; ordered[at + 1] = triangles[t + 1]; ordered[at + 2] = triangles[t + 2];
                fill[k] += 3;
            }
        }

        /// <summary>Trozo (índice k = z * lado + x) del triángulo que empieza en <paramref name="t"/>.</summary>
        public static int ChunkOfTriangle(Vector3[] vertices, int[] triangles, int t)
        {
            Vector3 c = (vertices[triangles[t]] + vertices[triangles[t + 1]] + vertices[triangles[t + 2]]) / 3f;
            Vector2Int ch = SoftGroundMath.ChunkOf(c.x, c.z);
            return ch.y * SoftGroundMath.ChunksPerSide + ch.x;
        }

        /// <summary>
        /// Malla de colisión del trozo k: sus triángulos con los vértices compartidos (los iguales se juntan). Deja el resultado en
        /// <paramref name="outVertices"/> y <paramref name="outIndices"/> (se vacían primero). Mismos triángulos y mismas posiciones
        /// que la malla del suelo, así que choca igual.
        /// </summary>
        public static void ChunkMesh(Vector3[] vertices, int[] ordered, int start, int count, List<Vector3> outVertices, List<int> outIndices,
            Dictionary<int, int> remap)
        {
            outVertices.Clear();
            outIndices.Clear();
            remap.Clear();
            for (int i = 0; i < count; i++)
            {
                int src = ordered[start + i];
                if (!remap.TryGetValue(src, out int at))
                {
                    at = outVertices.Count;
                    outVertices.Add(vertices[src]);
                    remap.Add(src, at);
                }
                outIndices.Add(at);
            }
        }

        /// <summary>Nombre del objeto del collider del trozo k (el mismo que usaba el armado en juego).</summary>
        public static string ColliderName(int k) => "TerrainCol_" + (k % SoftGroundMath.ChunksPerSide) + "_" + (k / SoftGroundMath.ChunksPerSide);
    }
}

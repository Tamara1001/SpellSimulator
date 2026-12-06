using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Coordenadas de detalle por cara en el espacio propio de la malla (canal UV2): x = metros a lo ancho de la veta,
    /// y = metros a lo largo de la veta, z = 1 (marca de "tiene UV de detalle"). El shader StylizedLit las usa en vez del
    /// triplanar de mundo, asi la veta sigue al mueble (no al norte del mundo) y sobrevive al static batching.
    /// La veta va por el eje de la pieza (lado largo de una caja, eje de un prisma); sin pieza: horizontal en caras
    /// verticales y por el lado largo de la malla en caras horizontales.
    /// </summary>
    public static class DetailGrain
    {
        /// <summary>Por debajo de esta componente en el plano, la veta "entra" en la cara (veta de punta) y se usa otro eje.</summary>
        private const float EndGrainThreshold = 0.3f;

        /// <summary>Una cara se considera horizontal (tapa) si |n.y| supera este valor.</summary>
        private const float HorizontalFace = 0.7f;

        /// <summary>Calcula el UV2 de detalle para vertices sueltos por triangulo (3 por cara, como LowPolyMesh).</summary>
        public static List<Vector4> ComputeUVs(IReadOnlyList<Vector3> vertices, IReadOnlyList<Vector3> grains, Vector3 fallbackHorizontal)
        {
            var uvs = new List<Vector4>(vertices.Count);
            for (int i = 0; i + 2 < vertices.Count; i += 3)
            {
                Vector3 a = vertices[i], b = vertices[i + 1], c = vertices[i + 2];
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-12f) n = Vector3.up;
                n.Normalize();
                Vector3 g = i < grains.Count ? grains[i] : Vector3.zero;
                Vector3 along = GrainOnFace(n, g, fallbackHorizontal);
                Vector3 across = Vector3.Cross(n, along);
                for (int k = 0; k < 3; k++)
                {
                    Vector3 p = vertices[i + k];
                    uvs.Add(new Vector4(Vector3.Dot(p, across), Vector3.Dot(p, along), 1f, 0f));
                }
            }
            while (uvs.Count < vertices.Count) uvs.Add(Vector4.zero);
            return uvs;
        }

        /// <summary>Direccion de la veta proyectada sobre la cara de normal n (unitaria, en el plano de la cara).</summary>
        public static Vector3 GrainOnFace(Vector3 n, Vector3 grain, Vector3 fallbackHorizontal)
        {
            bool horizontal = Mathf.Abs(n.y) > HorizontalFace;
            if (grain.sqrMagnitude < 1e-8f) grain = horizontal ? fallbackHorizontal : Vector3.Cross(Vector3.up, n);
            Vector3 g = grain - n * Vector3.Dot(grain, n);
            if (g.magnitude < EndGrainThreshold)
            {
                // Veta de punta (la cara corta la pieza): horizontal en caras verticales, el eje del fallback en tapas.
                Vector3 alt = horizontal ? fallbackHorizontal : Vector3.Cross(Vector3.up, n);
                g = alt - n * Vector3.Dot(alt, n);
                if (g.sqrMagnitude < 1e-8f) g = Vector3.Cross(n, Vector3.right);
            }
            return g.normalized;
        }
    }
}

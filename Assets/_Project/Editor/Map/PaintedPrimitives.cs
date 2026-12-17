using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.EditorTools.Map
{
    /// <summary>
    /// Auditoría de diseño M3 (2026-12-17, aprobada por Tamara): las piezas de primitivas con un material URP Lit liso (puestos del
    /// bazar: estantes, frascos, rollos, lapiceros, carteles) pasan a una malla low-poly con el color del material en los vértices y
    /// van con Stylized.mat, como el resto del mapa: un shader barato que entra al SRP Batcher con todo lo demás, con el contorno de
    /// tinta, el detalle triplanar por color (DetailClassifier) y las sombras violetas del estilo. Una malla por (primitiva,
    /// material), guardada en Art/Generated y compartida. La forma es la de la primitiva de Unity (cubo de 1 m; cilindro de radio
    /// 0,5 y alto 2), así que posición, escala y collider no cambian.
    /// </summary>
    public static class PaintedPrimitives
    {
        /// <summary>Lados del cilindro (el de Unity tiene 20; low-poly como el resto del mapa).</summary>
        public const int CylinderSides = 12;

        private static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();

        /// <summary>Olvida las mallas de un Build anterior (se vuelven a guardar con SaveMesh, que reescribe el asset).</summary>
        public static void Reset() => cache.Clear();

        /// <summary>¿<paramref name="material"/> es un URP Lit de un solo color que puede pasar a color de vértice?</summary>
        public static bool IsPlainColor(Material material)
        {
            if (material == null || material.shader == null) return false;
            bool hasTexture = material.HasProperty("_BaseMap") && material.GetTexture("_BaseMap") != null;
            return SimpleLitRules.IsPlainColor(material.shader.name,
                material.HasProperty("_Surface") ? material.GetFloat("_Surface") : 0f,
                material.IsKeywordEnabled("_ALPHATEST_ON"), hasTexture, material.IsKeywordEnabled("_EMISSION"),
                material.HasProperty("_Metallic") ? material.GetFloat("_Metallic") : 0f);
        }

        /// <summary>Malla de la primitiva <paramref name="type"/> pintada con el color de <paramref name="material"/>; null si no hay forma.</summary>
        public static Mesh For(PrimitiveType type, Material material)
        {
            string name = $"Painted_{type}_{material.name}";
            if (cache.TryGetValue(name, out Mesh mesh) && mesh != null) return mesh;
            Color color = material.GetColor("_BaseColor");
            color.a = 1f;
            var b = new LowPolyMesh();
            Matrix4x4 id = Matrix4x4.identity;
            switch (type)
            {
                case PrimitiveType.Cube: b.Box(id, Vector3.one, color); break;
                case PrimitiveType.Cylinder: b.Frustum(id, 0.5f, 0.5f, -1f, 1f, CylinderSides, color, capTop: true, capBottom: true); break;
                default: return null;   // esferas, cápsulas y planos: quedan con su material
            }
            mesh = MapBuilder.SaveMesh(b.Build(name));
            cache[name] = mesh;
            return mesh;
        }
    }
}

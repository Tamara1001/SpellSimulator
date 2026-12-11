using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Dibujar sobre el espejo (espejo30): la caja de colision del espejo es mas honda que la luna y la luna esta inclinada,
    /// asi que una calcomania pegada a la cara de la caja quedaria detras del vidrio (invisible). Esta matematica la pega
    /// al plano de la luna, apenas por delante, y la achica para que no se salga del vidrio. Logica pura (tests: MirrorInkMathTests).
    /// </summary>
    public static class MirrorInkMath
    {
        /// <summary>Separacion (m) entre la tinta y el vidrio, para que no parpadee contra la luna (la calcomania comun usa 0,006).</summary>
        public const float Lift = 0.006f;

        /// <summary>Margen (fraccion) que la calcomania deja libre del lado mas angosto de la luna.</summary>
        public const float EdgeMargin = 0.9f;

        /// <summary>Centro de la calcomania: el punto apuntado llevado al plano de la luna y levantado <see cref="Lift"/> hacia adelante.</summary>
        public static Vector3 DecalCenter(Vector3 hitPoint, Vector3 paneCenter, Vector3 paneNormal)
        {
            float depth = Vector3.Dot(hitPoint - paneCenter, paneNormal);
            return hitPoint - paneNormal * depth + paneNormal * Lift;
        }

        /// <summary>Lado (m) de la calcomania: el pedido, sin pasar del lado mas angosto de la luna (con margen).</summary>
        public static float DecalSize(float requested, float paneHalfWidth, float paneHalfHeight)
        {
            float limit = Mathf.Min(paneHalfWidth, paneHalfHeight) * 2f * EdgeMargin;
            return Mathf.Max(0.05f, Mathf.Min(requested, limit));
        }

        /// <summary>
        /// Lleva el centro de la calcomania adentro de la luna (en los ejes de la luna) para que, aun apuntando al marco, el cuadrado
        /// entero quede sobre el vidrio. <paramref name="right"/> y <paramref name="up"/> son unitarios.
        /// </summary>
        public static Vector3 KeepInside(Vector3 center, Vector3 paneCenter, Vector3 right, Vector3 up, float paneHalfWidth, float paneHalfHeight, float size)
        {
            float half = size * 0.5f;
            Vector3 d = center - paneCenter;
            float x = Mathf.Clamp(Vector3.Dot(d, right), -Mathf.Max(0f, paneHalfWidth - half), Mathf.Max(0f, paneHalfWidth - half));
            float y = Mathf.Clamp(Vector3.Dot(d, up), -Mathf.Max(0f, paneHalfHeight - half), Mathf.Max(0f, paneHalfHeight - half));
            Vector3 n = Vector3.Cross(right, up);
            return paneCenter + right * x + up * y + n * Vector3.Dot(d, n);
        }
    }
}

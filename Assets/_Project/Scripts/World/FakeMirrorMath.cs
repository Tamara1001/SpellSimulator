using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>Vertice de un triangulo recortado por <see cref="FakeMirrorMath.ClipFront"/>: <c>lerp(v[A], v[B], T)</c>.</summary>
    public readonly struct ClipVertex
    {
        public readonly int A, B;
        public readonly float T;

        public ClipVertex(int a, int b, float t) { A = a; B = b; T = t; }
    }

    /// <summary>
    /// Cuentas del espejo falso (espejo18, <see cref="PlanarMirror"/>): sin camara ni textura, detras de la luna va una copia
    /// reflejada del cuarto cercano (horneada en el Build por <c>WhaMirror.BakeReflection</c>) y de los avatares cercanos (clones
    /// que comparten malla y huesos). El plano se guarda como Vector4 (xyz = normal unitaria, w = -dot(normal, punto)), igual que
    /// el global <c>_MirrorPlane</c> de los shaders. Logica pura (tests: FakeMirrorMathTests).
    /// </summary>
    public static class FakeMirrorMath
    {
        /// <summary>Hasta cuantos metros delante de la luna se copia el cuarto y se reflejan los avatares (espejo21: 4 → 4,5).</summary>
        public const float ReflectRange = 4.5f;

        /// <summary>
        /// Tramo (m detras de la luna) en el que la copia se funde a la niebla del espejo (espejo21: 2,5–4 → 3,5–4,5: parado a 2 m, el
        /// cuarto detras del jugador se ve hasta el centro de la torre antes de fundirse).
        /// </summary>
        public const float FadeStart = 3.5f, FadeEnd = 4.5f;

        /// <summary>
        /// Distancia (m) del ojo a la luna hasta la que se prende el reflejo, en PC y en VR (espejo21: antes 4 y 3,5: en VR, al dar
        /// un paso atrás para verse entero, se apagaba). Con <see cref="ReflectRange"/> y <see cref="ReflectHalfWidth"/> no pasa
        /// del radio «cerca» del LOD de remotos (RemoteLodMathTests.MirrorReach_IsInsideNear).
        /// </summary>
        public const float ShowDistance = 5f, ShowDistanceVr = 4.5f;

        /// <summary>Medio ancho (m, a lo largo de la luna) de lo que se refleja.</summary>
        public const float ReflectHalfWidth = 3.5f;

        /// <summary>Colas de dibujo: marca de la luna, borrado, copias reflejadas y sello (ver MirrorPane.shader).</summary>
        public const int MarkQueue = 2050, ClearQueue = 2051, CopyQueue = 2060, SealQueue = 2070;

        /// <summary>Bit del stencil que marca la luna.</summary>
        public const int StencilBit = 64;

        /// <summary>
        /// Altura sobre el piso del punto de la luna donde se ve un punto a <paramref name="height"/> m de quien se mira con los ojos
        /// a <paramref name="eye"/> m (espejo vertical): el promedio, sin importar la distancia. Por eso a un espejo plano le alcanza
        /// medio cuerpo de alto; lo que da el tamaño es cuánto aire queda alrededor.
        /// </summary>
        public static float ImageHeight(float eye, float height) => (eye + height) * 0.5f;

        /// <summary>
        /// Medio ancho (m) de una luna ovalada de <paramref name="width"/> × <paramref name="tall"/> con el borde de abajo a
        /// <paramref name="bottom"/> m, a <paramref name="height"/> m del piso (0 fuera del óvalo).
        /// </summary>
        public static float OvalHalfWidth(float height, float bottom, float width, float tall)
        {
            float dy = (height - bottom - tall * 0.5f) / (tall * 0.5f);
            return dy * dy >= 1f ? 0f : width * 0.5f * Mathf.Sqrt(1f - dy * dy);
        }

        /// <summary>Plano por <paramref name="point"/> con normal <paramref name="normal"/> (se normaliza).</summary>
        public static Vector4 Plane(Vector3 point, Vector3 normal)
        {
            Vector3 n = normal.normalized;
            return new Vector4(n.x, n.y, n.z, -Vector3.Dot(n, point));
        }

        /// <summary>Distancia con signo de <paramref name="p"/> al plano (positiva del lado de la normal: delante de la luna).</summary>
        public static float SignedDistance(Vector4 plane, Vector3 p) => plane.x * p.x + plane.y * p.y + plane.z * p.z + plane.w;

        /// <summary>Punto reflejado en el plano.</summary>
        public static Vector3 Reflect(Vector4 plane, Vector3 p)
        {
            float d = SignedDistance(plane, p);
            return new Vector3(p.x - 2f * d * plane.x, p.y - 2f * d * plane.y, p.z - 2f * d * plane.z);
        }

        /// <summary>Direccion (o normal) reflejada en el plano.</summary>
        public static Vector3 ReflectDirection(Vector4 plane, Vector3 v)
        {
            float d = plane.x * v.x + plane.y * v.y + plane.z * v.z;
            return new Vector3(v.x - 2f * d * plane.x, v.y - 2f * d * plane.y, v.z - 2f * d * plane.z);
        }

        /// <summary>Caja alineada a los ejes que contiene a <paramref name="b"/> reflejada (para el culling de los clones).</summary>
        public static Bounds ReflectBounds(Vector4 plane, Bounds b)
        {
            Vector3 c = b.center, e = b.extents;
            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue), max = -min;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = new Vector3((i & 1) == 0 ? c.x - e.x : c.x + e.x, (i & 2) == 0 ? c.y - e.y : c.y + e.y, (i & 4) == 0 ? c.z - e.z : c.z + e.z);
                Vector3 r = Reflect(plane, corner);
                min = Vector3.Min(min, r);
                max = Vector3.Max(max, r);
            }
            var result = new Bounds();
            result.SetMinMax(min, max);
            return result;
        }

        /// <summary>
        /// Recorta un triangulo (distancias con signo <paramref name="d0"/>, <paramref name="d1"/>, <paramref name="d2"/> de sus
        /// vertices al plano) y se queda con la parte de adelante (d >= 0). Escribe el poligono resultante, en el mismo orden de
        /// vueltas, en <paramref name="output"/> (al menos 4 lugares) y devuelve cuantos vertices tiene: 0 (todo atras), 3 o 4.
        /// </summary>
        public static int ClipFront(float d0, float d1, float d2, ClipVertex[] output)
        {
            int count = 0;
            for (int i = 0; i < 3; i++)
            {
                int j = (i + 1) % 3;
                float di = i == 0 ? d0 : i == 1 ? d1 : d2;
                float dj = j == 0 ? d0 : j == 1 ? d1 : d2;
                bool inI = di >= 0f, inJ = dj >= 0f;
                if (inI) output[count++] = new ClipVertex(i, i, 0f);
                if (inI != inJ) output[count++] = new ClipVertex(i, j, di / (di - dj));
            }
            return count;
        }

        /// <summary>
        /// ¿Va en el reflejo algo en <paramref name="p"/>? Tiene que estar delante de la luna (centro <paramref name="center"/>,
        /// normal <paramref name="normal"/>, eje a lo largo <paramref name="right"/>), a menos de <paramref name="range"/> m de su
        /// plano y a menos de <paramref name="halfWidth"/> m de costado.
        /// </summary>
        public static bool InReflectRange(Vector3 p, Vector3 center, Vector3 normal, Vector3 right, float range, float halfWidth)
        {
            Vector3 rel = p - center;
            float front = Vector3.Dot(rel, normal);
            return front > 0f && front <= range && Mathf.Abs(Vector3.Dot(rel, right)) <= halfWidth;
        }

        /// <summary>¿Se tocan las cajas [aMin, aMax] y [bMin, bMax]?</summary>
        public static bool Overlaps(Vector3 aMin, Vector3 aMax, Vector3 bMin, Vector3 bMax) =>
            aMin.x <= bMax.x && aMax.x >= bMin.x && aMin.y <= bMax.y && aMax.y >= bMin.y && aMin.z <= bMax.z && aMax.z >= bMin.z;
    }
}

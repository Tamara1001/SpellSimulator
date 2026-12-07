using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Cuentas del espejo plano (<see cref="PlanarMirror"/>): la matriz que refleja el mundo en el plano, el plano de recorte
    /// oblicuo en espacio de cámara, cuándo vale la pena dibujar el reflejo y de qué tamaño. Lógica pura (tests: MirrorMathTests).
    /// </summary>
    public static class MirrorMath
    {
        /// <summary>Más allá de esto el reflejo se apaga y la luna queda con su color pintado (decidido con Tamara: ~4 m).</summary>
        public const float DefaultMaxDistance = 4f;

        /// <summary>Hay que estar al menos así de adelante del plano (m) para que se dibuje.</summary>
        public const float MinFrontDistance = 0.02f;

        /// <summary>Resolución del reflejo respecto de la pantalla (o del ojo en VR).</summary>
        public const float PcScale = 0.5f, VrScale = 0.35f;

        /// <summary>Lado mínimo y máximo de la textura del reflejo, en píxeles.</summary>
        public const int MinSide = 64, MaxSide = 1024;

        /// <summary>Matriz 4x4 que refleja puntos del mundo en el plano que pasa por <paramref name="point"/> con normal <paramref name="normal"/>.</summary>
        public static Matrix4x4 Reflection(Vector3 point, Vector3 normal)
        {
            Vector3 n = normal.normalized;
            float d = -Vector3.Dot(n, point);
            var m = new Matrix4x4();
            m.m00 = 1f - 2f * n.x * n.x; m.m01 = -2f * n.x * n.y;      m.m02 = -2f * n.x * n.z;      m.m03 = -2f * d * n.x;
            m.m10 = -2f * n.y * n.x;      m.m11 = 1f - 2f * n.y * n.y; m.m12 = -2f * n.y * n.z;      m.m13 = -2f * d * n.y;
            m.m20 = -2f * n.z * n.x;      m.m21 = -2f * n.z * n.y;      m.m22 = 1f - 2f * n.z * n.z; m.m23 = -2f * d * n.z;
            m.m33 = 1f;
            return m;
        }

        /// <summary>
        /// Plano del espejo en el espacio de la cámara <paramref name="worldToCamera"/> (x, y, z = normal; w = distancia), corrido
        /// <paramref name="offset"/> m hacia adelante. Es el que pide <c>Camera.CalculateObliqueMatrix</c> para recortar lo que queda detrás.
        /// </summary>
        public static Vector4 CameraSpacePlane(Matrix4x4 worldToCamera, Vector3 point, Vector3 normal, float offset)
        {
            Vector3 n = normal.normalized;
            Vector3 p = worldToCamera.MultiplyPoint(point + n * offset);
            Vector3 cn = worldToCamera.MultiplyVector(n).normalized;
            return new Vector4(cn.x, cn.y, cn.z, -Vector3.Dot(p, cn));
        }

        /// <summary>
        /// ¿Se dibuja el reflejo? El que mira tiene que estar adelante del espejo y a menos de <paramref name="maxDistance"/> m
        /// de su centro; <paramref name="inView"/> = la luna entra en la vista de la cámara.
        /// </summary>
        public static bool ShouldRender(Vector3 viewer, Vector3 center, Vector3 normal, float maxDistance, bool inView)
        {
            if (!inView) return false;
            Vector3 to = viewer - center;
            if (Vector3.Dot(to, normal.normalized) < MinFrontDistance) return false;
            return to.sqrMagnitude <= maxDistance * maxDistance;
        }

        /// <summary>Tamaño de la textura del reflejo para una vista de <paramref name="width"/> × <paramref name="height"/> px (conserva la proporción).</summary>
        public static Vector2Int TextureSize(int width, int height, bool vr)
        {
            float k = vr ? VrScale : PcScale;
            int w = Mathf.Max(1, Mathf.RoundToInt(width * k)), h = Mathf.Max(1, Mathf.RoundToInt(height * k));
            int big = Mathf.Max(w, h);
            if (big > MaxSide) { float s = (float)MaxSide / big; w = Mathf.RoundToInt(w * s); h = Mathf.RoundToInt(h * s); }
            int small = Mathf.Min(w, h);
            if (small < MinSide) { float s = (float)MinSide / small; w = Mathf.RoundToInt(w * s); h = Mathf.RoundToInt(h * s); }
            return new Vector2Int(Mathf.Min(w, MaxSide), Mathf.Min(h, MaxSide));
        }

        /// <summary>Paso hacia 1 (<paramref name="on"/>) o 0 del encendido del reflejo, para que no aparezca de golpe.</summary>
        public static float Fade(float current, bool on, float dt, float seconds = 0.25f)
        {
            float step = seconds <= 0f ? 1f : dt / seconds;
            return Mathf.MoveTowards(current, on ? 1f : 0f, step);
        }
    }
}

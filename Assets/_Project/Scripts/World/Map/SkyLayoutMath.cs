using UnityEngine;

namespace SpellSimulator.World.Map
{
    /// <summary>
    /// Cuentas puras del cielo (ambiente 4, pedido de Tamara 2026-12-07): a que altura del cielo llegan las crestas que rodean
    /// el valle, vistas desde el centro, y donde poner las franjas de nubes de AnimeSky para que queden por encima. La altura
    /// se mide como en el shader: el seno del angulo sobre el horizonte (d.y de la direccion normalizada).
    /// </summary>
    public static class SkyLayoutMath
    {
        /// <summary>Cuantos sectores de rumbo se usan para medir las crestas (2 grados cada uno).</summary>
        public const int AzimuthBins = 180;
        /// <summary>Percentil de las crestas por rumbo que tienen que quedar debajo de las nubes (los picos sueltos pueden taparlas).</summary>
        public const float RidgePercentile = 0.85f;
        /// <summary>Margen sobre la cresta (seno) y alto de cada franja: la cercana como antes (0,5) y la lejana (0,3).</summary>
        public const float NearMargin = 0.06f, NearHeight = 0.5f, FarMargin = 0.02f, FarHeight = 0.3f;
        /// <summary>Lo mas alto que puede terminar una franja (cerca del cenit la textura se estira).</summary>
        public const float MaxTop = 0.95f;

        /// <summary>Sector de rumbo (0..bins-1) de un punto visto desde el ojo, en XZ.</summary>
        public static int AzimuthBin(Vector3 eye, Vector3 point, int bins)
        {
            float a = Mathf.Atan2(point.z - eye.z, point.x - eye.x);   // -pi..pi
            int b = Mathf.FloorToInt((a / (2f * Mathf.PI) + 0.5f) * bins);
            return Mathf.Clamp(b, 0, bins - 1);
        }

        /// <summary>Seno del angulo de elevacion de un punto visto desde el ojo (negativo si esta mas bajo).</summary>
        public static float ElevationSine(Vector3 eye, Vector3 point)
        {
            Vector3 d = point - eye;
            float len = d.magnitude;
            return len < 1e-4f ? 0f : d.y / len;
        }

        /// <summary>Guarda en <paramref name="binMax"/> la elevacion mas alta por sector (inicializar con <see cref="float.MinValue"/>).</summary>
        public static void AddSample(float[] binMax, Vector3 eye, Vector3 point)
        {
            int b = AzimuthBin(eye, point, binMax.Length);
            float s = ElevationSine(eye, point);
            if (s > binMax[b]) binMax[b] = s;
        }

        /// <summary>
        /// Altura de cresta que representa al valle: el percentil <paramref name="percentile"/> de los maximos por sector (los sectores
        /// sin muestras no cuentan). Devuelve 0 si no hay ninguna. Ordena una copia (es de Editor, no corre por frame).
        /// </summary>
        public static float RidgeSine(float[] binMax, float percentile)
        {
            int n = 0;
            for (int i = 0; i < binMax.Length; i++) if (binMax[i] > float.MinValue) n++;
            if (n == 0) return 0f;
            var v = new float[n];
            n = 0;
            for (int i = 0; i < binMax.Length; i++) if (binMax[i] > float.MinValue) v[n++] = binMax[i];
            System.Array.Sort(v);
            int k = Mathf.Clamp(Mathf.CeilToInt(Mathf.Clamp01(percentile) * n) - 1, 0, n - 1);
            return Mathf.Max(0f, v[k]);
        }

        /// <summary>
        /// _CloudBand de AnimeSky (x/y = base/tope de la franja cercana, z/w = de la lejana) para que las dos empiecen por encima
        /// de la cresta. Si no entran enteras debajo de <see cref="MaxTop"/>, se achican desde arriba (la base nunca baja de la cresta).
        /// </summary>
        public static Vector4 CloudBand(float ridgeSine)
        {
            float r = Mathf.Clamp(ridgeSine, 0f, 0.8f);
            float nb = r + NearMargin, fb = r + FarMargin;
            return new Vector4(nb, Mathf.Min(nb + NearHeight, MaxTop), fb, Mathf.Min(fb + FarHeight, MaxTop));
        }
    }
}

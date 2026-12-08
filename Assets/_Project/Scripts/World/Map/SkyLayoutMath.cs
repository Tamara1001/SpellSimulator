using UnityEngine;

namespace SpellSimulator.World.Map
{
    /// <summary>
    /// Cuentas puras del cielo (ambiente 4, pedido de Tamara 2026-12-07): a que altura del cielo llegan las crestas que rodean
    /// el valle, vistas desde el centro, y donde poner las franjas de nubes de AnimeSky. La altura se mide como en el shader: el
    /// seno del angulo sobre el horizonte (d.y de la direccion normalizada).
    /// Arte-mapa6c (prueba de Tamara en el Quest, 2026-12-08: «las nubes quedaron demasiado altas»): ya no arrancan por encima de
    /// la cresta (desde la pradera eso era 42°-72°, fuera de la vista en VR), sino un poco por debajo: el cielo se dibuja detras de
    /// las montañas, asi que la base queda tapada y las copas asoman sobre las crestas; en los huecos (el rio, crestas bajas) y desde
    /// la torre, que ve las crestas mas bajas, se ven enteras.
    /// </summary>
    public static class SkyLayoutMath
    {
        /// <summary>Cuantos sectores de rumbo se usan para medir las crestas (2 grados cada uno).</summary>
        public const int AzimuthBins = 180;
        /// <summary>Percentil de las crestas por rumbo que tienen que quedar debajo de las nubes (los picos sueltos pueden taparlas).</summary>
        public const float RidgePercentile = 0.85f;
        /// <summary>
        /// Cuanto queda la base de cada franja por debajo de la cresta (seno), el tope de esa base y el alto de la franja. Con la
        /// cresta de hoy (0,66 desde el punto de aparicion): cercana 0,38-0,74 (22°-48°), lejana 0,30-0,56 (17°-34°).
        /// </summary>
        public const float NearSink = 0.28f, NearBaseCap = 0.40f, NearHeight = 0.36f;
        public const float FarSink = 0.36f, FarBaseCap = 0.30f, FarHeight = 0.26f;
        /// <summary>Lo mas bajo que puede quedar la base de cada franja (valle sin montañas altas).</summary>
        public const float NearBaseMin = 0.12f, FarBaseMin = 0.06f;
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
        /// _CloudBand de AnimeSky (x/y = base/tope de la franja cercana, z/w = de la lejana): la base, un poco por debajo de la cresta
        /// (tapada por las montañas) y con tope, para que las nubes no suban de mas; el tope de la franja, por encima de la cresta (las
        /// copas asoman). Nunca pasa de <see cref="MaxTop"/>.
        /// </summary>
        public static Vector4 CloudBand(float ridgeSine)
        {
            float r = Mathf.Clamp(ridgeSine, 0f, 0.8f);
            float nb = Mathf.Clamp(r - NearSink, NearBaseMin, NearBaseCap);
            float fb = Mathf.Clamp(r - FarSink, FarBaseMin, FarBaseCap);
            return new Vector4(nb, Mathf.Min(nb + NearHeight, MaxTop), fb, Mathf.Min(fb + FarHeight, MaxTop));
        }
    }
}

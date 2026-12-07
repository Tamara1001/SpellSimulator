using UnityEngine;
using SpellSimulator.Rendering;

namespace SpellSimulator.World.Ambient
{
    /// <summary>
    /// Cuentas puras del ambiente vivo (viento natural, rafagas, tope de particulas y zonas). Sin estado ni Unity runtime:
    /// testeadas en EditMode (AmbientWindMathTests).
    /// </summary>
    public static class AmbientWindMath
    {
        /// <summary>Tope de particulas de ambiente (todas las capas juntas) por calidad; en VR/Quest, el mas bajo.</summary>
        public const int CapHigh = 300, CapMedium = 150, CapLow = 100, CapVr = 90;

        /// <summary>Tope de particulas de ambiente para la calidad y plataforma dadas.</summary>
        public static int ParticleCap(GraphicsQualityLevel level, bool isVr)
        {
            if (isVr) return CapVr;
            switch (level)
            {
                case GraphicsQualityLevel.Low: return CapLow;
                case GraphicsQualityLevel.Medium: return CapMedium;
                default: return CapHigh;
            }
        }

        /// <summary>
        /// Reparte un tope entre capas segun su peso (p. ej. polen 0.6, petalos 0.3, plumas 0.1). Cada capa recibe al menos
        /// 1 y la suma nunca pasa el tope (salvo que haya mas capas que tope). Escribe en <paramref name="result"/>.
        /// </summary>
        public static void Split(int cap, float[] weights, int[] result)
        {
            float total = 0f;
            for (int i = 0; i < weights.Length; i++) total += Mathf.Max(0f, weights[i]);
            int used = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                int n = total > 0f ? Mathf.FloorToInt(cap * Mathf.Max(0f, weights[i]) / total) : 0;
                result[i] = Mathf.Max(1, n);
                used += result[i];
            }
            // Si el minimo de 1 hizo pasar el tope, recorta de la capa mas grande.
            while (used > cap)
            {
                int big = 0;
                for (int i = 1; i < result.Length; i++) if (result[i] > result[big]) big = i;
                if (result[big] <= 1) break;
                result[big]--;
                used--;
            }
        }

        /// <summary>
        /// Direccion del viento natural (XZ normalizada): parte de <paramref name="baseDirection"/> y deambula
        /// +-<paramref name="wanderDegrees"/> con dos senos lentos de periodo ~<paramref name="period"/> s.
        /// </summary>
        public static Vector3 Direction(float time, Vector3 baseDirection, float wanderDegrees, float period)
        {
            baseDirection.y = 0f;
            if (baseDirection.sqrMagnitude < 1e-6f) baseDirection = Vector3.right;
            float w = 2f * Mathf.PI / Mathf.Max(1f, period);
            float angle = wanderDegrees * (0.7f * Mathf.Sin(time * w) + 0.3f * Mathf.Sin(time * w * 2.3f + 1.1f));
            return (Quaternion.Euler(0f, angle, 0f) * baseDirection).normalized;
        }

        /// <summary>
        /// Forma de una rafaga (0..1) segun el avance <paramref name="t01"/>: sube rapido (primer 25 %), se sostiene con un
        /// pequeño temblor y baja despacio. Fuera de [0,1] vale 0.
        /// </summary>
        public static float GustEnvelope(float t01)
        {
            if (t01 <= 0f || t01 >= 1f) return 0f;
            float rise = Mathf.SmoothStep(0f, 1f, t01 / 0.25f);
            float fall = 1f - Mathf.SmoothStep(0f, 1f, (t01 - 0.45f) / 0.55f);
            float tremble = 1f + 0.08f * Mathf.Sin(t01 * 40f);
            return Mathf.Clamp01(Mathf.Min(rise, fall) * tremble);
        }

        /// <summary>Espera hasta la proxima rafaga a partir de un azar 0..1, entre <paramref name="min"/> y <paramref name="max"/> s.</summary>
        public static float NextGustDelay(float random01, float min, float max) => Mathf.Lerp(min, max, Mathf.Clamp01(random01));

        /// <summary>
        /// Peso de una zona (0..1) segun la distancia del jugador a su centro: 1 hasta <paramref name="inner"/>, 0 desde
        /// <paramref name="outer"/>, suave en el medio. Con esto se apagan las capas lejos del jugador.
        /// </summary>
        public static float ZoneWeight(float distance, float inner, float outer)
        {
            if (outer <= inner) return distance <= inner ? 1f : 0f;
            return 1f - Mathf.SmoothStep(0f, 1f, (distance - inner) / (outer - inner));
        }

        /// <summary>
        /// Punto de la orilla de un lago eliptico (centro, semiejes) en la direccion de <paramref name=from/>, corrido
        /// <paramref name=margin/> veces hacia afuera (1 = justo en el borde). Si <paramref name=from/> es el centro, +X.
        /// </summary>
        public static Vector2 LakeShorePoint(Vector2 center, Vector2 radii, Vector2 from, float margin)
        {
            Vector2 d = from - center;
            if (d.sqrMagnitude < 1e-6f) d = Vector2.right;
            // Direccion en el espacio del circulo unidad (dividir por los semiejes) y vuelta a la elipse.
            Vector2 u = new Vector2(d.x / radii.x, d.y / radii.y).normalized;
            return center + new Vector2(u.x * radii.x, u.y * radii.y) * margin;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace SpellSimulator.Learning
{
    /// <summary>
    /// Matematica pura del trazo animado del grimorio: suaviza la plantilla (quita la escalera de la cuantizacion) y la
    /// remuestrea por longitud de arco; la animacion avanza a <see cref="PointsPerSecond"/>, asi todos se dibujan a la misma velocidad.
    /// </summary>
    public static class GrimoireStrokeMath
    {
        /// <summary>Separacion entre puntos remuestreados (m): bastante menor que el ancho de la linea.</summary>
        public const float StepMeters = 0.0012f;
        /// <summary>Radio de la ventana de suavizado (en puntos de la plantilla).</summary>
        public const int SmoothRadius = 3;
        /// <summary>
        /// Un trazo con menos puntos que esto no se suaviza (KI-209): son lineas y puntas dibujadas a proposito (cristal, aeroforma,
        /// tirar, foco…) y el promedio les comia las esquinas. La escalera de la cuantizacion solo aparece en los trazos densos.
        /// </summary>
        public const int MinPointsToSmooth = 24;
        /// <summary>
        /// Velocidad de la pluma (m de pagina por segundo), igual para todo glifo y sello (KI-209). Antes cada glifo duraba lo
        /// mismo (2,5 s) y uno largo se dibujaba hasta 6 veces mas rapido que uno corto. A 0,3 m/s un glifo mediano tarda ~1,7 s y
        /// un sello de hechizo ~3 s.
        /// </summary>
        public const float DrawMetersPerSecond = 0.3f;

        /// <summary>Puntos remuestreados por segundo: como estan equiespaciados (StepMeters), la velocidad es constante.</summary>
        public static float PointsPerSecond => DrawMetersPerSecond / StepMeters;

        /// <summary>Radio de suavizado para un trazo de count puntos: 0 si es ralo (sus esquinas son a proposito).</summary>
        public static int SmoothRadiusFor(int count) => count < MinPointsToSmooth ? 0 : SmoothRadius;

        /// <summary>Promedio movil simetrico; los extremos quedan fijos. Escribe en dst (se limpia antes).</summary>
        public static void Smooth(List<Vector2> src, int radius, List<Vector2> dst)
        {
            dst.Clear();
            int n = src.Count;
            for (int i = 0; i < n; i++)
            {
                int r = Mathf.Min(radius, Mathf.Min(i, n - 1 - i));
                Vector2 sum = Vector2.zero;
                for (int k = i - r; k <= i + r; k++) sum += src[k];
                dst.Add(sum / (2 * r + 1));
            }
        }

        /// <summary>Agrega a dst puntos equiespaciados (~step) sobre la polilinea src, conservando ambos extremos.</summary>
        public static void Resample(List<Vector2> src, float step, List<Vector2> dst)
        {
            int n = src.Count;
            if (n == 0) return;
            float total = 0f;
            for (int i = 1; i < n; i++) total += Vector2.Distance(src[i - 1], src[i]);
            if (n == 1 || total < 1e-6f) { dst.Add(src[0]); return; }

            int count = Mathf.Max(2, Mathf.CeilToInt(total / Mathf.Max(1e-5f, step)) + 1);
            int seg = 1;
            float segStart = 0f;
            float segLen = Vector2.Distance(src[0], src[1]);
            for (int k = 0; k < count; k++)
            {
                float d = total * k / (count - 1);
                while (seg < n - 1 && d > segStart + segLen)
                {
                    segStart += segLen;
                    seg++;
                    segLen = Vector2.Distance(src[seg - 1], src[seg]);
                }
                float t = segLen > 1e-9f ? Mathf.Clamp01((d - segStart) / segLen) : 0f;
                dst.Add(Vector2.Lerp(src[seg - 1], src[seg], t));
            }
        }
    }
}

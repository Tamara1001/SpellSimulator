using System.Diagnostics;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Acumulador puro de muestras en milisegundos: lleva cantidad, maximo y promedio sin depender de Unity.
    /// </summary>
    public struct PeakTracker
    {
        public int Count;
        public float MaxMs;
        public float TotalMs;

        /// <summary>
        /// Registra una muestra en milisegundos. Devuelve <c>true</c> si es la primera o supera el maximo previo.
        /// </summary>
        public bool Record(float ms)
        {
            bool isFirst = Count == 0;
            Count++;
            TotalMs += ms;
            if (isFirst || ms > MaxMs)
            {
                MaxMs = ms;
                return true;
            }
            return false;
        }

        /// <summary>Promedio en milisegundos de las muestras registradas (0 si no hay muestras).</summary>
        public float AverageMs => Count > 0 ? TotalMs / Count : 0f;
    }

    /// <summary>
    /// Sonda liviana para medir en Quest (<c>adb logcat -s Unity | findstr Fisica</c>) el costo de <c>Breakable.Cut</c>
    /// y de romper props (FISICAS_PLAN F0/F2). Solo aloca cuando loguea (eventos puntuales, no por frame).
    /// </summary>
    public static class PhysicsProbe
    {
        /// <summary>
        /// Que se mide. <c>ColliderAssign</c> es lo que queda en el hilo principal cuando <c>Breakable.DeferColliderBake</c> cocina el
        /// collider en un job (asignar la malla ya cocinada).
        /// </summary>
        public enum Kind { BreakableCut, FracturedBreak, Shatter, BlockDig, ColliderAssign }

        /// <summary>Umbral en milisegundos a partir del cual siempre se registra un evento en el log.</summary>
        public const float LogThresholdMs = 2f;

        private static readonly PeakTracker[] trackers = new PeakTracker[5];

        /// <summary>Marca el inicio de una medicion con el reloj de alta resolucion.</summary>
        public static long Begin() => Stopwatch.GetTimestamp();

        /// <summary>
        /// Cierra la medicion iniciada con <see cref="Begin"/>, actualiza las estadisticas de <paramref name="kind"/>
        /// y loguea si marca un nuevo pico o supera <see cref="LogThresholdMs"/>. Devuelve el tiempo en milisegundos.
        /// </summary>
        public static float End(Kind kind, long start, int activePieces)
        {
            float ms = (float)((Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency);
            int index = (int)kind;
            bool peak = trackers[index].Record(ms);
            if (peak || ms >= LogThresholdMs)
            {
                PeakTracker t = trackers[index];
                DebugTools.DevLog.Info($"[Fisica] {kind}: {ms:F2} ms (pico {t.MaxMs:F2}, prom {t.AverageMs:F2}, n {t.Count}, piezas activas {activePieces})");
            }
            return ms;
        }

        /// <summary>Devuelve una copia del acumulador actual para <paramref name="kind"/>.</summary>
        public static PeakTracker Get(Kind kind) => trackers[(int)kind];

        /// <summary>
        /// Una linea por cada medicion con muestras: <c>[Fisica] resumen BreakableCut: pico X ms, prom Y ms, n Z</c>. La llama el reinicio del
        /// mundo para que en el visor alcance con apretar «Reiniciar» al terminar de probar. Devuelve cuantas lineas escribio.
        /// </summary>
        public static int LogSummary()
        {
            int lines = 0;
            for (int i = 0; i < trackers.Length; i++)
            {
                PeakTracker t = trackers[i];
                if (t.Count == 0) continue;
                UnityEngine.Debug.Log($"[Fisica] resumen {(Kind)i}: pico {t.MaxMs:F2} ms, prom {t.AverageMs:F2} ms, n {t.Count}");
                lines++;
            }
            return lines;
        }

        /// <summary>Limpia los acumuladores.</summary>
        public static void ResetAll()
        {
            for (int i = 0; i < trackers.Length; i++) trackers[i] = default;
        }
    }
}

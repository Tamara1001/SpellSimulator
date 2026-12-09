using System;

namespace SpellSimulator.Net
{
    /// <summary>
    /// Búfer de interpolación de la pose de un jugador remoto (opt-faseB-red2, hallazgo H7 de la auditoría de red). Las muestras llegan con la
    /// marca de tiempo del dueño (<see cref="NetHeadPose.Stamp"/>). El remoto las reproduce <see cref="Delay"/> segundos atrás de la más nueva e
    /// interpola entre las dos que rodean ese momento, así los paquetes que llegan amontonados (jitter del wifi, TCP que reenvía) no se ven
    /// como saltos. Es el mismo retraso que la interpolación de la raíz (<c>NetworkTransform</c>, 0,1 s): cabeza, manos y cuerpo quedan
    /// alineados con el desplazamiento. Lógica pura con test; los datos de cada muestra los guarda <c>NetPlayer</c>.
    /// </summary>
    public static class PoseBufferMath
    {
        /// <summary>Retraso de reproducción (s) detrás de la muestra más nueva.</summary>
        public const float Delay = 0.1f;
        /// <summary>Cada cuánto manda el dueño (s), igual que las manos (<see cref="NetHandMath.SendInterval"/>).</summary>
        public const float SendInterval = NetHandMath.SendInterval;
        /// <summary>Si entre dos muestras pasó más que esto (s), el dueño estuvo quieto (no manda lo que no cambia): ver <see cref="NeedsHold"/>.</summary>
        public const float MaxGap = 0.25f;
        /// <summary>Si el reloj de reproducción se alejó más que esto (s) de donde debería estar, salta (pausa, tirón largo).</summary>
        public const float SnapError = 0.3f;
        /// <summary>Qué tan rápido corrige el reloj una deriva chica (por segundo).</summary>
        public const float Correction = 2f;
        /// <summary>Capacidad del búfer (muestras).</summary>
        public const int Capacity = 8;

        /// <summary>Tiempo del dueño (s) de una marca nueva, a partir de la anterior: la marca da la vuelta cada 65,536 s.</summary>
        public static double Unwrap(double lastSeconds, ushort lastStamp, ushort stamp) => lastSeconds + (ushort)(stamp - lastStamp) / 1000.0;

        /// <summary>
        /// True si hay que repetir la última muestra justo antes de la nueva: el dueño no mandó nada un rato porque estaba quieto, y sin la
        /// repetición el remoto haría el primer movimiento en cámara lenta, interpolando desde la pose vieja durante todo el silencio.
        /// </summary>
        public static bool NeedsHold(double newest, double incoming) => incoming - newest > MaxGap;

        /// <summary>
        /// Avanza el reloj de reproducción <paramref name="dt"/> y lo acerca de a poco a <c>newest − Delay</c>. Si quedó muy atrás (un tirón
        /// largo), salta. Si se quedó sin muestras (el dueño está quieto), no pasa de la última: se queda en ella, sin volver atrás.
        /// multiplayer22: una corrección hacia atrás (llegó tarde un paquete y el reloj quedó adelantado) solo frena el reloj: nunca lo hace
        /// retroceder, que se vería como repetir una pose vieja.
        /// </summary>
        public static double Advance(double play, double newest, float dt, out bool snapped)
        {
            snapped = false;
            double before = play;
            play += Math.Max(0f, dt);
            double target = newest - Delay;
            double error = target - play;
            if (error > SnapError) { snapped = true; return target; }
            if (play >= newest) return newest;
            return Math.Max(before, play + error * Math.Min(1.0, Correction * Math.Max(0f, dt)));
        }

        /// <summary>
        /// Índice <c>i</c> de la muestra justo antes de <paramref name="t"/> y la fracción hacia la <c>i + 1</c> (tiempos en orden creciente).
        /// Antes de la primera: la primera (fracción 0). Después de la última: la última (fracción 0, se queda quieto, sin extrapolar).
        /// </summary>
        public static int Bracket(double[] times, int count, double t, out float fraction)
        {
            fraction = 0f;
            if (times == null || count <= 0) return -1;
            if (count == 1 || t <= times[0]) return 0;
            if (t >= times[count - 1]) return count - 1;
            for (int i = 0; i < count - 1; i++)
            {
                double a = times[i], b = times[i + 1];
                if (t < b)
                {
                    double span = b - a;
                    fraction = span > 1e-6 ? (float)((t - a) / span) : 1f;
                    return i;
                }
            }
            return count - 1;
        }
    }
}

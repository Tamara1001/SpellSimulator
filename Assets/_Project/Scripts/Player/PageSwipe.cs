using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Gesto de pasar la hoja barriendo (libros23): la mano (abierta, el indice o el mando) pasa por encima de la doble pagina sin
    /// agarrar nada, de derecha a izquierda = la siguiente, de izquierda a derecha = la anterior. Logica pura: recibe la posicion de
    /// la mano en el espacio del libro (X a la derecha con el lomo en 0, Y arriba con 0 en el centro, -Z hacia los ojos) y el tiempo.
    /// Para que no se dispare sin querer pide las cuatro cosas a la vez dentro de una ventana corta: cerca de la hoja, recorrido largo,
    /// rapido y horizontal; despues de disparar espera <see cref="Cooldown"/> y que el recorrido empiece de nuevo.
    /// Sin allocations: guarda las ultimas muestras en un arreglo fijo.
    /// </summary>
    public sealed class PageSwipe
    {
        /// <summary>Distancia maxima (m) de la mano por delante de la hoja (hacia los ojos) para contar.</summary>
        public const float MaxHover = 0.08f;
        /// <summary>Cuanto (m) puede hundirse la mano detras de la hoja (las manos la atraviesan).</summary>
        public const float MaxBehind = 0.03f;
        /// <summary>Margen (m) alrededor de la doble pagina que todavia cuenta como encima.</summary>
        public const float Margin = 0.04f;
        /// <summary>Recorrido horizontal minimo (m).</summary>
        public const float MinDistance = 0.10f;
        /// <summary>Velocidad media minima (m/s) del recorrido.</summary>
        public const float MinSpeed = 0.35f;
        /// <summary>Ventana (s): el recorrido tiene que caber en este tiempo.</summary>
        public const float MaxTime = 0.6f;
        /// <summary>El recorrido horizontal tiene que ser al menos este multiplo del vertical.</summary>
        public const float MinHorizontalRatio = 2f;
        /// <summary>Espera (s) despues de un disparo (o de otra forma de pasar la hoja).</summary>
        public const float Cooldown = 0.5f;

        private const int Capacity = 32;
        private readonly float[] xs = new float[Capacity], ys = new float[Capacity], ts = new float[Capacity];
        private int count, head;
        private float blockedUntil = float.NegativeInfinity;

        /// <summary>True si el punto (espacio del libro) esta encima de la doble pagina, lo bastante cerca.</summary>
        public static bool OverSpread(Vector3 local, float pageWidth, float pageHeight)
        {
            if (local.z < -MaxHover || local.z > MaxBehind) return false;
            return Mathf.Abs(local.x) <= pageWidth + Margin && Mathf.Abs(local.y) <= pageHeight / 2f + Margin;
        }

        /// <summary>
        /// Una muestra por cuadro. <paramref name="grabbing"/>: la mano agarra (gatillo o pellizco): no barre. Devuelve +1 (siguiente),
        /// -1 (anterior) o 0.
        /// </summary>
        public int Sample(Vector3 local, float time, bool grabbing, float pageWidth, float pageHeight)
        {
            if (grabbing || !OverSpread(local, pageWidth, pageHeight)) { count = 0; return 0; }
            if (time < blockedUntil) { count = 0; return 0; }

            head = (head + 1) % Capacity;
            xs[head] = local.x;
            ys[head] = local.y;
            ts[head] = time;
            if (count < Capacity) count++;

            // La muestra mas vieja dentro de la ventana.
            int oldest = head;
            for (int i = 1; i < count; i++)
            {
                int k = (head - i + Capacity) % Capacity;
                if (time - ts[k] > MaxTime) break;
                oldest = k;
            }
            float dt = time - ts[oldest];
            if (dt <= 0f) return 0;
            float dx = local.x - xs[oldest], dy = local.y - ys[oldest];
            if (!Fires(dx, dy, dt)) return 0;
            Block(time);
            return dx < 0f ? 1 : -1;
        }

        /// <summary>Regla del disparo para un recorrido (dx, dy) en dt segundos.</summary>
        public static bool Fires(float dx, float dy, float dt)
        {
            float ax = Mathf.Abs(dx);
            if (dt <= 0f || dt > MaxTime + 1e-4f) return false;
            if (ax < MinDistance) return false;
            if (ax / dt < MinSpeed) return false;
            return ax >= MinHorizontalRatio * Mathf.Abs(dy);
        }

        /// <summary>Otra forma paso la hoja (stick, esquina, arrastre): no barrer encima hasta que pase la espera.</summary>
        public void Block(float time)
        {
            blockedUntil = time + Cooldown;
            count = 0;
        }

        public void Reset() => count = 0;
    }
}

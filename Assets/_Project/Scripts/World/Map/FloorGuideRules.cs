using UnityEngine;

namespace SpellSimulator.World.Map
{
    /// <summary>
    /// pisos22 (Tamara, 2026-12-09): guia de un piso de estaciones en orden. La estacion que sigue (la primera sin hacer) tiene su farol prendido
    /// y las demas quedan en sombra; la cuerda que va despues de cada estacion cae al terminarla; si alguien se saltea pasos (llega a una estacion
    /// con otra anterior sin hacer) se le avisa «Te salteaste el paso N» y la que falta late. Funciones puras, sin allocations.
    /// </summary>
    public static class FloorGuideRules
    {
        /// <summary>Distancia horizontal (m) a la que se considera que el jugador esta en una estacion.</summary>
        public const float NearRadius = 1.3f;
        /// <summary>Latido de la estacion que falta: vueltas por segundo y brillo minimo (0..1).</summary>
        public const float PulseHz = 1.2f, PulseMin = 0.25f;

        /// <summary>Indice de la estacion que sigue (la primera sin hacer); <c>done.Length</c> si estan todas.</summary>
        public static int Next(bool[] done)
        {
            if (done == null) return 0;
            for (int i = 0; i < done.Length; i++) if (!done[i]) return i;
            return done.Length;
        }

        /// <summary>Si el jugador esta en la estacion <paramref name="at"/> y falta una anterior, su indice; si no, -1.</summary>
        public static int Skipped(int at, bool[] done)
        {
            if (at <= 0 || done == null || at >= done.Length) return -1;
            int next = Next(done);
            return next < at ? next : -1;
        }

        /// <summary>La cuerda que va despues de la estacion <paramref name="rope"/> esta abierta (caida) si esa estacion esta hecha.</summary>
        public static bool RopeOpen(int rope, bool[] done) => done != null && rope >= 0 && rope < done.Length && done[rope];

        /// <summary>
        /// ¿Prendido el farol de la estacion i? El de la que sigue y los de las ya hechas. pisos24 (Tamara probo una build): el farol de la
        /// mesa se prendia al llegar y se apagaba al cargar la pluma; los de las estaciones hechas quedan prendidos, los que faltan en sombra.
        /// </summary>
        public static bool GuideLit(int station, bool[] done)
        {
            if (done == null || station < 0 || station >= done.Length) return false;
            return done[station] || station == Next(done);
        }

        /// <summary>Brillo (PulseMin..1) del latido en el instante <paramref name="time"/> (s).</summary>
        public static float Pulse(float time) =>
            PulseMin + (1f - PulseMin) * (0.5f + 0.5f * Mathf.Sin(time * PulseHz * 2f * Mathf.PI));

        /// <summary>Estacion mas cercana a <paramref name="player"/> dentro de <see cref="NearRadius"/> (puntos en el plano XZ); -1 si ninguna.</summary>
        public static int Nearest(Vector2 player, Vector2[] stands)
        {
            if (stands == null) return -1;
            int best = -1;
            float bestSq = NearRadius * NearRadius;
            for (int i = 0; i < stands.Length; i++)
            {
                float d = (stands[i] - player).sqrMagnitude;
                if (d <= bestSq) { bestSq = d; best = i; }
            }
            return best;
        }
    }
}

namespace SpellSimulator.Player
{
    /// <summary>Estado de <see cref="HintDwellMath"/>: un valor por jugador, sin allocations.</summary>
    public struct HintDwellState
    {
        /// <summary>Lo que se mira (id del collider; 0 = nada con pistas).</summary>
        public int Target;
        /// <summary>Segundos seguidos mirando <see cref="Target"/> con la mira casi quieta.</summary>
        public float Calm;
        /// <summary>Segundos sin nada mirado, para no reiniciar por un parpadeo del rayo.</summary>
        public float Lost;
        /// <summary>Las pistas ya salieron para <see cref="Target"/>.</summary>
        public bool Shown;
    }

    /// <summary>
    /// Cuándo mostrar las pistas de lo apuntado (junto a la mira en PC, junto al objeto en VR). Antes salían apenas el rayo tocaba algo y
    /// molestaban al recorrer el mundo (prueba de Tamara del 2026-12-08). Ahora salen solo cuando parece que el jugador se frenó: mira lo
    /// mismo durante <see cref="DwellSeconds"/> con la mira casi quieta. Mientras tanto la mira ya avisa que se puede usar (se pone
    /// «selected»). Una vez que salieron, siguen mientras se mire lo mismo aunque la mira se mueva; si cambia lo mirado se ocultan y se
    /// vuelve a esperar. Lógica pura (test EditMode).
    /// </summary>
    public static class HintDwellMath
    {
        /// <summary>Segundos mirando lo mismo, con la mira casi quieta, antes de mostrar las pistas.</summary>
        public const float DwellSeconds = 0.9f;
        /// <summary>Giro de la mira (grados por segundo) por encima del cual se está barriendo con la vista y el tiempo vuelve a cero.
        /// Holgado para el temblor de la mano en VR.</summary>
        public const float CalmDegreesPerSecond = 35f;
        /// <summary>Hueco sin nada mirado que no reinicia la espera (el rayo pasa por un borde o un hueco del objeto).</summary>
        public const float LostGrace = 0.15f;

        /// <summary>
        /// Avanza un frame. <paramref name="target"/>: id de lo mirado que tiene pistas (0 = nada). <paramref name="aimDegreesPerSecond"/>:
        /// cuánto giró la mira (cámara o rayo del mando) en grados por segundo. <paramref name="engaged"/>: el jugador ya está usando lo
        /// mirado (girando una perilla, por ejemplo): las pistas salen enseguida. Devuelve si hay que mostrar las pistas.
        /// </summary>
        public static bool Step(ref HintDwellState s, int target, float aimDegreesPerSecond, float dt, bool engaged = false)
        {
            if (target == 0)
            {
                if (s.Target != 0)
                {
                    s.Lost += dt;
                    if (s.Lost <= LostGrace) return false;
                }
                s = default;
                return false;
            }
            if (target != s.Target)
            {
                s.Target = target;
                s.Calm = 0f;
                s.Shown = false;
            }
            s.Lost = 0f;
            if (s.Shown) return true;
            if (engaged) { s.Shown = true; return true; }
            if (aimDegreesPerSecond <= CalmDegreesPerSecond) s.Calm += dt;
            else s.Calm = 0f;
            s.Shown = s.Calm >= DwellSeconds;
            return s.Shown;
        }
    }
}

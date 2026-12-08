namespace SpellSimulator.World
{
    /// <summary>
    /// Curva de brillo de una baldosa que se ilumina al pisarla (<see cref="GlowTile"/>, homenaje a Witch Hat Atelier):
    /// sube rápido, se sostiene un rato y se apaga suave. Lógica pura, sin Unity (tests: GlowTileMathTests).
    /// </summary>
    public static class GlowTileMath
    {
        /// <summary>Segundos en llegar al brillo máximo.</summary>
        public const float RiseSeconds = 0.35f;   // KI-195: entra suave, sin «flash»

        /// <summary>Segundos a brillo máximo después de pisarla.</summary>
        public const float HoldSeconds = 2.5f;

        /// <summary>Segundos que tarda en apagarse.</summary>
        public const float FadeSeconds = 2.5f;

        public const float TotalSeconds = RiseSeconds + HoldSeconds + FadeSeconds;

        /// <summary>Brillo 0-1 a <paramref name="sinceStep"/> segundos de pisarla (negativo o pasado el total: 0).</summary>
        public static float Glow(float sinceStep)
        {
            if (sinceStep < 0f || sinceStep >= TotalSeconds) return 0f;
            if (sinceStep < RiseSeconds) return sinceStep / RiseSeconds;
            float fadeStart = RiseSeconds + HoldSeconds;
            if (sinceStep <= fadeStart) return 1f;
            float t = 1f - (sinceStep - fadeStart) / FadeSeconds;
            return t * t;   // se apaga suave (ease-in)
        }

        /// <summary>True cuando ya terminó de apagarse.</summary>
        public static bool Done(float sinceStep) => sinceStep >= TotalSeconds;
    }
}

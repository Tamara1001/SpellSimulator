namespace SpellSimulator.World
{
    /// <summary>
    /// Tubito de tinta de las plumas (tanda plumas19): cuánto de su alto se ve lleno según la tinta que queda. Lo aplica
    /// <see cref="PhysicalTool"/> escalando en Y la columna de tinta (InkIndicator, con el pivote abajo), sin material propio:
    /// el color sigue yendo por MaterialPropertyBlock. Con muy poca tinta queda un fondito visible; vacío, casi nada.
    /// </summary>
    public static class InkGaugeMath
    {
        /// <summary>Alto mínimo (fracción del tubito) mientras queda algo de tinta: que se vea aunque quede un trazo.</summary>
        public const float MinVisible = 0.06f;
        /// <summary>Escala del tubito vacío: casi cero (no cero: una escala nula da matrices degeneradas).</summary>
        public const float Empty = 0.001f;

        /// <summary>Escala en Y de la columna de tinta para <paramref name="fraction"/> (0 a 1) de tinta.</summary>
        public static float Level(float fraction)
        {
            if (!(fraction > 0f)) return Empty;   // también NaN
            if (fraction >= 1f) return 1f;
            return MinVisible + (1f - MinVisible) * fraction;
        }
    }
}

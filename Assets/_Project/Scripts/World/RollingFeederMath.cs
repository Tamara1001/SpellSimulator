namespace SpellSimulator.World
{
    /// <summary>
    /// Reglas puras de la rampa de troncos del taller de piedra (<see cref="RollingFeeder"/>, KI-203): cuando sale el proximo tronco y
    /// cuando uno vuelve al deposito.
    /// </summary>
    public static class RollingFeederMath
    {
        /// <summary>Sale un tronco si paso el intervalo y el jugador esta cerca (lejos, la rampa no gasta fisica).</summary>
        public static bool ShouldRelease(float now, float lastRelease, float interval, float playerDistanceSqr, float wakeDistance)
            => now - lastRelease >= interval && playerDistanceSqr <= wakeDistance * wakeDistance;

        /// <summary>Un tronco vuelve al deposito al cumplir su vida, al caerse del mapa o si quedo quieto un rato.</summary>
        public static bool ShouldRecycle(float age, float life, float y, float killY, float stillSeconds, float maxStill)
            => age >= life || y < killY || stillSeconds >= maxStill;
    }
}

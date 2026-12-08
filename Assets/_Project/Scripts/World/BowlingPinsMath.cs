using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Cuentas puras de los bolos del taller de piedra (KI-203, Tamara 2026-12-07: «crear una piedra redonda y tirarla por la rampa para
    /// voltear los bolos»; después, «una pared de tierra para desviarla»). Cuándo un bolo está caído, cuándo el ejercicio está hecho y
    /// cuándo se vuelven a parar solos.
    /// </summary>
    public static class BowlingPinsMath
    {
        /// <summary>Inclinación (grados) a partir de la cual un bolo cuenta como caído.</summary>
        public const float DownTilt = 40f;
        /// <summary>Corrimiento (m) a partir del cual un bolo cuenta como caído aunque siga parado (lo empujaron lejos).</summary>
        public const float DownShift = 0.35f;
        /// <summary>Segundos desde el primer bolo caído hasta que se vuelven a parar solos.</summary>
        public const float ResetDelay = 6f;

        public static bool IsDown(float tiltDeg, float shift) => tiltDeg >= DownTilt || shift >= DownShift;

        /// <summary>Hecho: la mitad o más de los bolos en el piso (con 6, tres).</summary>
        public static bool IsDone(int down, int total) => total > 0 && down * 2 >= total;

        /// <summary>¿Ya toca pararlos? (<paramref name="firstDown"/> negativo = ninguno caído todavía).</summary>
        public static bool ShouldReset(float now, float firstDown, float delay = ResetDelay) => firstDown >= 0f && now - firstDown >= delay;
    }
}

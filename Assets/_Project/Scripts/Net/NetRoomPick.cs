using System;

namespace SpellSimulator.Net
{
    /// <summary>
    /// Regla pura de «Unirse» sin codigo (<see cref="NetSession.JoinNewestAsync"/>): de las salas que lista el servicio se elige la mas
    /// nueva que tenga lugar, no este cerrada y no pida clave. En el Quest no hay teclado para escribir el codigo.
    /// </summary>
    public static class NetRoomPick
    {
        /// <summary>True si se puede entrar a la sala sin codigo ni clave.</summary>
        public static bool Joinable(bool locked, bool hasPassword, int availableSlots) => !locked && !hasPassword && availableSlots > 0;

        /// <summary>True si la candidata reemplaza a la mejor hasta ahora (la mas nueva gana; sin mejor, gana la candidata).</summary>
        public static bool Better(DateTime candidateCreated, bool hasBest, DateTime bestCreated) => !hasBest || candidateCreated > bestCreated;
    }
}

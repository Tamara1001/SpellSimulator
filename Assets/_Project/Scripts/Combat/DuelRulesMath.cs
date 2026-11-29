namespace SpellSimulator.Combat
{
    /// <summary>Reglas puras del Duelo que no son de la maquina de rondas (<see cref="DuelMatch"/>): caida al vacio y abandono.</summary>
    public static class DuelRulesMath
    {
        /// <summary>PVP-05: true si el duelista quedo mas de <paramref name="depth"/> metros por debajo de la plataforma.</summary>
        public static bool FellOff(float y, float arenaY, float depth) => y < arenaY - depth;

        /// <summary>
        /// PVP-11: texto para el cliente cuando el anfitrion se va. Si el duelo seguia (y el cliente lo jugaba) gana por abandono;
        /// si no, queda el motivo de red original.
        /// </summary>
        public static string HostLeftMessage(string reason, bool duelRunning, bool spectator)
        {
            if (!duelRunning) return reason;
            return spectator ? "El anfitrión dejó la sala: el duelo terminó." : "El anfitrión dejó la sala: ¡ganaste el duelo por abandono!";
        }
    }
}

namespace SpellSimulator.Player
{
    /// <summary>
    /// sprint18 (Tamara): correr queda prendido hasta que el jugador se queda QUIETO, no hasta que se centra el stick o se suelta
    /// Shift. Lo prende el botón de correr (Shift o el clic del stick izquierdo en VR); se apaga cuando el cuerpo anda más lento que
    /// <see cref="StillSpeed"/> y sin input durante <see cref="StillSeconds"/> (un frenazo para girar no lo apaga), o con
    /// <see cref="Stop"/> (otro clic del stick en VR). Lógica pura, sin allocations; la usa <see cref="PlayerMovement"/>.
    /// </summary>
    public sealed class SprintLatch
    {
        /// <summary>Por debajo de esta rapidez horizontal (m/s) el cuerpo cuenta como quieto.</summary>
        public const float StillSpeed = 0.3f;
        /// <summary>Segundos quieto y sin input que hacen falta para dejar de correr.</summary>
        public const float StillSeconds = 0.25f;

        private bool heldBefore;
        private float stillFor;

        /// <summary>Corriendo.</summary>
        public bool On { get; private set; }

        /// <summary>
        /// Un paso. <paramref name="held"/>: el botón de correr pedido en este cuadro (Shift apretado o el pestillo del stick en VR).
        /// Mientras se mantiene no se apaga; al apretarlo se prende. Devuelve si está corriendo.
        /// </summary>
        public bool Step(bool held, float planarSpeed, bool hasInput, float dt)
        {
            if (held && !heldBefore) On = true;
            heldBefore = held;
            if (!On) return false;
            if (!held && planarSpeed < StillSpeed && !hasInput)
            {
                stillFor += dt;
                if (stillFor >= StillSeconds) Stop();
            }
            else stillFor = 0f;
            return On;
        }

        /// <summary>Deja de correr ya (otro clic del stick en VR, reaparecer).</summary>
        public void Stop()
        {
            On = false;
            stillFor = 0f;
        }
    }
}

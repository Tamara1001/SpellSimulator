namespace SpellSimulator.Audio
{
    /// <summary>
    /// Orden de la musica de fondo (logica pura, testeada en EditMode): el primer clip del cue de musica suena una sola
    /// vez al arrancar (OST 1) y despues los demas se alternan en bucle (2, 3, 2, 3...). Con un solo clip, ese se repite.
    /// </summary>
    public static class MusicPlaylist
    {
        /// <summary>Indice del clip que sigue a <paramref name="current"/> (-1 = todavia no sono ninguno).</summary>
        public static int Next(int current, int count)
        {
            if (count <= 1) return 0;
            if (current < 0) return 0;
            int next = current + 1;
            return next < count ? next : 1;
        }
    }
}

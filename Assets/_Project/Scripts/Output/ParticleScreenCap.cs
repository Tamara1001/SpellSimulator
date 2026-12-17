namespace SpellSimulator.Output
{
    /// <summary>
    /// Tope del tamaño en pantalla de las partículas de hechizo (auditoría de diseño #17, 2026-12-17): fracción del alto de la
    /// vista que puede ocupar un quad (<c>ParticleSystemRenderer.maxParticleSize</c>). En el visor el papel queda a 0,5 m de la
    /// cara y una partícula pegada al ojo puede tapar toda la vista: cada una pinta todos esos píxeles (sobredibujo). En PC
    /// queda el 0,5 de Unity. No afecta a las partículas de malla (Unity no lo aplica en ese modo).
    /// </summary>
    public static class ParticleScreenCap
    {
        public const float Vr = 0.25f;
        public const float Pc = 0.5f;

        /// <summary>Medición A/B en el mismo build (PC1): con este argumento el visor usa el tope de PC, como antes de #17.</summary>
        public const string OffArg = "-sintopeparticulas";

        public static float For(bool isVr) => isVr ? Vr : Pc;

        private static int disabled = -1;

        /// <summary>¿Se lanzó con <see cref="OffArg"/>? Se lee una vez.</summary>
        public static bool Disabled
        {
            get
            {
                if (disabled < 0) disabled = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), OffArg) >= 0 ? 1 : 0;
                return disabled == 1;
            }
        }
    }
}

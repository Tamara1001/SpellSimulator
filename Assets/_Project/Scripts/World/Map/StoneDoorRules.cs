namespace SpellSimulator.World.Map
{
    /// <summary>
    /// pisos24 (Tamara, 2026-12-09): reglas puras de la puerta de la bajada del piso de dibujo (World.StoneDoor). La puerta gira en una bisagra
    /// (HingeJoint) y tiene una traba del lado de atras, donde el jugador no llega. Trabada, la hoja tiene unos grados de juego (se siente que
    /// es fisica, pero no se abre); solo la suelta un golpe fuerte de la piedra del atril 7. Suelta, la bisagra queda libre y la abre la piedra
    /// o el jugador. Sin allocations.
    /// </summary>
    public static class StoneDoorRules
    {
        /// <summary>
        /// Impulso minimo (N·s) del golpe que suelta la traba. La piedra mas chica del atril 7 (radio 0,15 m: unos 25 kg, RockMath.Mass) tirada
        /// o empujada a 2-3 m/s contra la hoja da 30-50 N·s.
        /// </summary>
        public const float BreakImpulse = 30f;
        /// <summary>Rapidez relativa minima del golpe (m/s): una piedra grande apoyada contra la hoja o arrimada despacio no la suelta.</summary>
        public const float BreakSpeed = 2f;
        /// <summary>
        /// Masa minima (kg) de lo que golpea: la piedra (25 kg o mas) si; las cajas chicas (unos 5 kg), los libros y las herramientas no.
        /// La mano del jugador es cinematica o no tiene cuerpo: tampoco.
        /// </summary>
        public const float StoneMinMass = 15f;
        /// <summary>Juego de la hoja trabada (°, a cada lado): si el jugador la agarra o la empuja se mueve un poquito y vuelve a topar.</summary>
        public const float LatchedPlay = 3f;
        /// <summary>Giro maximo de la hoja suelta (°, a cada lado de cerrada).</summary>
        public const float OpenLimit = 100f;
        /// <summary>Giro (°) con que queda abierta fuera del tutorial (salteado o terminado).</summary>
        public const float RestOpen = 85f;
        /// <summary>Giro (rad/s) que sigue al golpe que suelta la traba: el tope de la traba se comio el empujon y la hoja apenas se habia movido.</summary>
        public const float KickSpeed = 2.5f;

        /// <summary>¿Este golpe suelta la traba? Solo algo pesado (la piedra), con cuerpo propio no cinematico, rapido y fuerte.</summary>
        public static bool Breaks(float impulse, float relativeSpeed, float otherMass, bool otherKinematic) =>
            !otherKinematic && otherMass >= StoneMinMass && relativeSpeed >= BreakSpeed && impulse >= BreakImpulse;

        /// <summary>Tope de la bisagra (°, simetrico): trabada, el juego; suelta, el giro completo.</summary>
        public static float Limit(bool latched) => latched ? LatchedPlay : OpenLimit;

        /// <summary>
        /// Sentido del giro (alrededor de +Y) que sigue al golpe: la hoja se aleja del lado de donde vino la piedra. <paramref name="side"/> es
        /// el producto escalar entre (golpe - bisagra) y el frente (+Z) de la hoja; con la hoja a lo largo de su -X local, girar en +Y lleva la
        /// punta hacia +Z.
        /// </summary>
        public static float KickSign(float side) => side >= 0f ? -1f : 1f;
    }
}

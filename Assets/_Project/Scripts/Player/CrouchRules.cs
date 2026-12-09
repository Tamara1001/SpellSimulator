namespace SpellSimulator.Player
{
    /// <summary>
    /// terraza18 (Tamara, 2026-12-08: «agacharse en PC se siente rarísimo»): reglas puras de agacharse, sin tumbarse. C (o el clic del
    /// stick derecho del mando) alterna; Ctrl y el toggle de VR piden «abajo» mientras duran. Pararse solo si hay lugar arriba: si no,
    /// sigue agachado (no se traba en el techo), avisa una vez y se para solo cuando sale de abajo. La usa <see cref="PlayerMovement"/>.
    /// </summary>
    public static class CrouchRules
    {
        /// <summary>Nuevo estado del toggle: cada toque lo invierte.</summary>
        public static bool Toggle(bool latched, bool pressed) => latched != pressed;

        /// <summary>¿Queda agachado? Si algo lo pide, si; si nada lo pide, solo mientras no haya lugar para pararse.</summary>
        public static bool StaysLow(bool low, bool wantLow, bool headroom) => wantLow || (low && !headroom);

        /// <summary>Quiere pararse y no puede (hay techo): es cuando sale el aviso.</summary>
        public static bool StandBlocked(bool low, bool wantLow, bool headroom) => low && !wantLow && !headroom;
    }
}

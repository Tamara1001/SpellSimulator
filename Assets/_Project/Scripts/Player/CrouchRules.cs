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

        /// <summary>
        /// ctrlz25: cuánto (s) hay que mantener Ctrl SOLO para que agache. Al apretar Ctrl+Z la Z llega unas décimas después que el Ctrl:
        /// antes el jugador bajaba en ese rato, se paraba con la Z y volvía a bajar al soltarla (la cámara y los brazos saltaban).
        /// </summary>
        public const float CtrlGrace = 0.2f;

        /// <summary>Estado de Ctrl como tecla de agacharse (mantener) mientras dura un apretón.</summary>
        public struct CtrlCrouchState
        {
            /// <summary>Cuánto lleva Ctrl apretado sin otra tecla de atajo.</summary>
            public float HeldFor;
            /// <summary>Ya agachó con este apretón: un atajo después (Ctrl+Z agachado) no lo para.</summary>
            public bool Active;
            /// <summary>Este Ctrl es el modificador de un atajo (Ctrl+Z, Ctrl+Y…): no agacha hasta soltarlo.</summary>
            public bool Chord;
        }

        /// <summary>
        /// ctrlz25 (Tamara: «al hacer Ctrl+Z los controles creen que me agacho y se buguean mis brazos»): ¿agacha Ctrl este cuadro?
        /// Agacha solo si se mantuvo <see cref="CtrlGrace"/> sin otra tecla de atajo. Si antes de eso hay otra tecla (Z, Y, Tab…) es un
        /// atajo y no agacha hasta soltar Ctrl. Una vez agachado, un atajo no lo para: sigue mientras dure el Ctrl.
        /// </summary>
        public static bool CtrlCrouchStep(ref CtrlCrouchState s, bool ctrlHeld, bool shortcutKeyHeld, float dt)
        {
            if (!ctrlHeld) { s = default; return false; }
            if (s.Active) return true;
            if (shortcutKeyHeld) s.Chord = true;
            if (s.Chord) return false;
            s.HeldFor += dt;
            s.Active = s.HeldFor >= CtrlGrace;
            return s.Active;
        }

        /// <summary>
        /// ¿Esta tecla (nombre del control del Input System: "w", "leftShift", "space"…) se usa junto con Ctrl SIN ser un atajo? Moverse,
        /// correr, saltar y la otra tecla de agacharse: se puede caminar agachado. Cualquier otra con Ctrl es un atajo.
        /// </summary>
        public static bool CrouchCompatibleKey(string controlName)
        {
            switch (controlName)
            {
                case "w": case "a": case "s": case "d":
                case "upArrow": case "downArrow": case "leftArrow": case "rightArrow":
                case "leftShift": case "rightShift": case "space":
                case "leftCtrl": case "rightCtrl": case "c":
                    return true;
                default:
                    return false;
            }
        }
    }
}

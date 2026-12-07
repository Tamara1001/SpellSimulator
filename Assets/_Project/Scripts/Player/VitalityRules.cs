namespace SpellSimulator.Player
{
    /// <summary>
    /// Reglas de la vida del jugador en el modo Libre (Docs/MAPA_FLUJO_PLAN.md, paso V; D28 y D33). Lógica pura, sin escena:
    /// la aplica <see cref="PlayerVitality"/> y la cubre VitalityRulesTests. En Duelo manda NetDuel: estas reglas no corren.
    /// </summary>
    public static class VitalityRules
    {
        /// <summary>Vida del jugador en Libre (igual que la de un duelista).</summary>
        public const float MaxHealth = 100f;

        /// <summary>Segundos sin recibir daño antes de empezar a recuperarse.</summary>
        public const float RegenDelay = 6f;

        /// <summary>Vida por segundo que se recupera pasado <see cref="RegenDelay"/> (de 0 a lleno en ~12 s).</summary>
        public const float RegenPerSecond = 8f;

        /// <summary>Por debajo de esta fracción de vida se avisa en el HUD.</summary>
        public const float LowFraction = 0.35f;

        /// <summary>Segundos mínimos entre dos avisos de vida baja.</summary>
        public const float LowWarningCooldown = 8f;

        /// <summary>Segundos que la barra de vida sigue a la vista después de llenarse (después se desvanece).</summary>
        public const float BarLinger = 1.2f;

        /// <summary>Segundos que la franja clara del último golpe queda quieta antes de bajar hasta la vida real.</summary>
        public const float ChipDelay = 0.6f;

        /// <summary>Fracción de la barra por segundo que baja la franja del último golpe.</summary>
        public const float ChipSpeed = 0.5f;

        /// <summary>
        /// ¿Se muestra la barra de vida? Solo cuando falta vida (al recibir daño) y un rato después de llenarse; con la vida
        /// llena (también al reaparecer) desaparece hasta el próximo golpe.
        /// </summary>
        public static bool BarVisible(float fraction, float secondsSinceFull) =>
            fraction < 0.999f || secondsSinceFull < BarLinger;

        /// <summary>
        /// Franja clara detrás de la vida (cuánto sacó el último golpe): sube junto con la vida, espera <see cref="ChipDelay"/>
        /// tras el daño y después baja hasta la vida a <see cref="ChipSpeed"/>.
        /// </summary>
        public static float Chip(float chip, float fraction, float secondsSinceDamage, float dt)
        {
            if (chip <= fraction) return fraction;
            if (secondsSinceDamage < ChipDelay) return chip;
            float next = chip - ChipSpeed * dt;
            return next < fraction ? fraction : next;
        }

        /// <summary>Cuánta vida recuperar en este paso: nada hasta <see cref="RegenDelay"/> sin daño, después un ritmo fijo.</summary>
        public static float RegenAmount(float secondsSinceDamage, float dt) =>
            secondsSinceDamage >= RegenDelay && dt > 0f ? RegenPerSecond * dt : 0f;

        /// <summary>¿El jugador queda a salvo del daño? Solo con el interruptor encendido y fuera de un duelo.</summary>
        public static bool Protected(bool noDamageOn, bool inDuel) => noDamageOn && !inDuel;

        /// <summary>¿Hay que avisar que la vida está baja? (cruzó el umbral y pasó el enfriamiento del aviso).</summary>
        public static bool ShouldWarnLow(float fraction, float secondsSinceWarning) =>
            fraction > 0f && fraction < LowFraction && secondsSinceWarning >= LowWarningCooldown;
    }
}

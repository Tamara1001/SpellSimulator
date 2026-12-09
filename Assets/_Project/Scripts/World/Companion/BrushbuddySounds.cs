namespace SpellSimulator.World.Companion
{
    /// <summary>
    /// audio21: cuándo suena el Brushbuddy (voces del equipo, solo sonido: nada de partículas). Lógica pura, sin Unity: la usa
    /// <see cref="Brushbuddy"/> y la fija un test. El pitch al azar lo pone cada cue de la biblioteca de audio (±12 %).
    /// </summary>
    public static class BrushbuddySounds
    {
        /// <summary>Al levantarlo con la mano: chance (0 a 1) de que no diga nada (si no, un chillido o un gorjeo al azar).</summary>
        public const float SilentPickupChance = 0.25f;

        /// <summary>Un pasito cada tantos metros gateando, nunca más seguido que <see cref="MinStepInterval"/> s (al correr no ametralla).</summary>
        public const float StepLength = 0.4f, MinStepInterval = 0.16f;

        /// <summary>Por debajo de esta rapidez (m/s) no suenan pasos (la marcha curiosa más lenta sí suena).</summary>
        public const float MinStepSpeed = 0.1f;

        /// <summary>Mientras te sigue chilla cada tanto: entre estos segundos.</summary>
        public const float SqueakMin = 6f, SqueakMax = 12f;

        /// <summary>Al arrancar a seguirte, chance de chillar enseguida (si no chilló hace poco).</summary>
        public const float SqueakOnFollowChance = 0.5f;

        /// <summary>Dos sustos más juntos que esto (s) suenan una sola vez (sobresalto y huida del fuego llegan casi juntos).</summary>
        public const float ScaredCooldown = 1.2f;

        /// <summary>¿Suena algo al levantarlo? <paramref name="roll"/> es un número al azar de 0 a 1.</summary>
        public static bool PickupSpeaks(float roll) => roll >= SilentPickupChance;

        /// <summary>Suma lo gateado; devuelve true (y vuelve a cero) si toca un pasito.</summary>
        public static bool Step(ref float travelled, float speed, float dt, float now, ref float lastStep)
        {
            if (speed < MinStepSpeed) return false;
            travelled += speed * dt;
            if (travelled < StepLength || now - lastStep < MinStepInterval) return false;
            travelled = 0f;
            lastStep = now;
            return true;
        }
    }
}

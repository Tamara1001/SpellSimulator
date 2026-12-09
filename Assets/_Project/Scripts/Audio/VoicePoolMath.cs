namespace SpellSimulator.Audio
{
    /// <summary>Prioridad de un sonido para el pool de voces (audio20): lo importante no lo corta un paso o un golpe.</summary>
    public enum VoicePriority { Low = 0, Normal = 1, High = 2 }

    /// <summary>
    /// Eleccion de voz del pool fijo de AudioDirector (audio20; logica pura, tests VoicePoolMathTests): primero una voz libre; si estan todas
    /// ocupadas, se roba la de menor prioridad y, entre iguales, la que empezo antes, pero nunca una de prioridad mayor que el sonido nuevo
    /// (ahi el sonido nuevo no suena). Antes era una ronda ciega: 24 pasos y golpes seguidos cortaban un hechizo.
    /// </summary>
    public static class VoicePoolMath
    {
        /// <summary>Prioridad de AudioSource de Unity (0 = la mas importante, 256 = la menos) para cada nivel.</summary>
        public static int UnityPriority(VoicePriority p) => p == VoicePriority.High ? 32 : p == VoicePriority.Normal ? 128 : 200;

        /// <summary>
        /// Indice de la voz a usar o -1 si no hay que sonar. <paramref name="busy"/>: la voz suena; <paramref name="priority"/> y
        /// <paramref name="started"/>: del sonido que tiene cada voz. <paramref name="start"/>: desde donde buscar libres (ronda).
        /// </summary>
        public static int Pick(bool[] busy, VoicePriority[] priority, float[] started, VoicePriority wanted, int start)
        {
            int n = busy.Length;
            if (n == 0) return -1;
            for (int k = 0; k < n; k++)
            {
                int i = (start + k) % n;
                if (!busy[i]) return i;
            }
            int victim = -1;
            for (int i = 0; i < n; i++)
            {
                if (priority[i] > wanted) continue;
                if (victim < 0 || priority[i] < priority[victim] || (priority[i] == priority[victim] && started[i] < started[victim])) victim = i;
            }
            return victim;
        }
    }
}

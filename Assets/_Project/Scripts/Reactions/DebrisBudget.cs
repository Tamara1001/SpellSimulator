using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Reglas puras del presupuesto de escombros (FISICAS_PLAN D6): cuantas piezas fisicas puede haber a la vez, cuando una pieza
    /// quieta se congela, cuando se desvanece y que pieza se recicla si no hay lugar. Sin MonoBehaviour: la usa <see cref="DebrisPool"/>.
    /// </summary>
    public static class DebrisBudget
    {
        /// <summary>Tope de piezas en Quest (fisica y draw calls mas caros).</summary>
        public const int CapacityVR = 64;
        /// <summary>Tope de piezas en PC.</summary>
        public const int CapacityPC = 128;
        /// <summary>Segundos quieta antes de congelarse (deja de costar fisica).</summary>
        public const float RestSeconds = 1.5f;
        /// <summary>Vida maxima de una pieza, quieta o no (s).</summary>
        public const float Lifetime = 12f;
        /// <summary>Duracion del encogimiento final (s).</summary>
        public const float FadeSeconds = 0.8f;

        public enum Phase { Free, Flying, Frozen, Fading }

        public static int Capacity(bool isVR) => isVR ? CapacityVR : CapacityPC;

        /// <summary>Fase de una pieza viva segun su edad y cuanto lleva quieta.</summary>
        public static Phase PhaseOf(float age, float restingFor)
        {
            if (age >= Lifetime + FadeSeconds) return Phase.Free;
            if (age >= Lifetime) return Phase.Fading;
            return restingFor >= RestSeconds ? Phase.Frozen : Phase.Flying;
        }

        /// <summary>Escala relativa (1 → 0) durante el desvanecimiento.</summary>
        public static float FadeScale(float age)
        {
            if (age <= Lifetime) return 1f;
            float t = Mathf.Clamp01((age - Lifetime) / FadeSeconds);
            return 1f - t * t;
        }

        /// <summary>
        /// Indice del espacio a usar: el primero libre; si no hay, el mas viejo (se recicla). -1 si la capacidad es 0.
        /// <paramref name="ages"/> &lt; 0 marca un espacio libre.
        /// </summary>
        public static int PickSlot(float[] ages, int count)
        {
            int oldest = -1;
            float oldestAge = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
            {
                if (ages[i] < 0f) return i;
                if (ages[i] > oldestAge) { oldestAge = ages[i]; oldest = i; }
            }
            return oldest;
        }
    }
}

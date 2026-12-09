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

        /// <summary>
        /// Tope global (optimización fase B) de escombros con física, sumando el pool, las piezas sueltas de los props rotos y las rocas: el
        /// pool solo llega a 128 y los props a 64 si el otro no está lleno. Con el tope alcanzado se recicla lo más viejo del que pide.
        /// </summary>
        public const int GlobalCapacityVR = 80;
        public const int GlobalCapacityPC = 160;
        /// <summary>Una pieza suelta de un prop roto que lleva este tiempo congelada se encoge y se apaga (vuelve con el reinicio).</summary>
        public const float FrozenPieceSeconds = 20f;

        public enum Phase { Free, Flying, Frozen, Fading }

        public static int Capacity(bool isVR) => isVR ? CapacityVR : CapacityPC;

        public static int GlobalCapacity(bool isVR) => isVR ? GlobalCapacityVR : GlobalCapacityPC;

        /// <summary>
        /// ¿Hay que reciclar en vez de sumar una pieza? Sí cuando el total de escombros vivos (todas las fuentes) ya llegó al tope global y
        /// el que pide tiene algo propio para reciclar (si no tiene nada, suma igual: nadie queda sin poder romperse).
        /// </summary>
        public static bool MustRecycle(int ownActive, int totalActive, int globalCapacity) => ownActive > 0 && totalActive >= globalCapacity;

        /// <summary>Espacio a usar con el tope global: el más viejo vivo si hay que reciclar, si no el de siempre (<see cref="PickSlot(float[], int)"/>).</summary>
        public static int PickSlot(float[] ages, int count, bool recycle)
        {
            if (!recycle) return PickSlot(ages, count);
            int oldest = -1;
            float oldestAge = float.NegativeInfinity;
            for (int i = 0; i < count; i++)
                if (ages[i] >= 0f && ages[i] > oldestAge) { oldestAge = ages[i]; oldest = i; }
            return oldest >= 0 ? oldest : PickSlot(ages, count);
        }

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
        /// Escala relativa de una pieza suelta de prop que lleva <paramref name="frozenFor"/> segundos congelada: 1 hasta
        /// <see cref="FrozenPieceSeconds"/>, despues se encoge en <see cref="FadeSeconds"/> hasta 0.
        /// </summary>
        public static float FrozenPieceScale(float frozenFor) => FadeScale(Lifetime + (frozenFor - FrozenPieceSeconds));

        /// <summary>¿La pieza congelada ya termino de encogerse (se apaga)?</summary>
        public static bool FrozenPieceGone(float frozenFor) => frozenFor >= FrozenPieceSeconds + FadeSeconds;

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

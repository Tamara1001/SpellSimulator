using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Punto del mundo al que va un brazo del jugador local por algo de afuera de sus controles (fisica31): otro jugador se lo agarró y lo
    /// mueve, o estira el brazo para empujar o agarrar a otro. Lo leen <see cref="VrArmsRig"/> (lo que uno ve) y <c>Net.NetPlayer</c> (lo que ven los demás).
    /// El peso sale del reloj (entra y sale suave), sin estado por cuadro: se puede leer varias veces en el mismo cuadro.
    /// </summary>
    public static class ArmReach
    {
        public const float EaseIn = 0.1f, EaseOut = 0.18f;

        private struct Slot { public Vector3 Point; public float Since, Until; }
        private static readonly Slot[] slots = new Slot[2];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            slots[0] = new Slot { Since = -10f, Until = -10f };
            slots[1] = slots[0];
        }

        /// <summary>Lleva ese brazo a <paramref name="world"/> durante <paramref name="seconds"/> (renovar mientras dure).</summary>
        public static void Set(bool right, Vector3 world, float seconds) => Set(right, world, seconds, Time.time);

        internal static void Set(bool right, Vector3 world, float seconds, float now)
        {
            ref Slot s = ref slots[right ? 1 : 0];
            if (WeightAt(now, s.Since, s.Until) <= 0f) s.Since = now;
            s.Point = world;
            s.Until = now + seconds;
        }

        /// <summary>Peso (0..1) y punto de ese brazo. False si va por su cuenta.</summary>
        public static bool TryGet(bool right, out Vector3 world, out float weight) => TryGet(right, Time.time, out world, out weight);

        internal static bool TryGet(bool right, float now, out Vector3 world, out float weight)
        {
            Slot s = slots[right ? 1 : 0];
            world = s.Point;
            weight = WeightAt(now, s.Since, s.Until);
            return weight > 0f;
        }

        /// <summary>Entra en <see cref="EaseIn"/> s desde <paramref name="since"/> y sale en <see cref="EaseOut"/> s desde <paramref name="until"/>.</summary>
        public static float WeightAt(float now, float since, float until)
        {
            if (until <= since || now >= until + EaseOut) return 0f;
            float w = Mathf.Clamp01((now - since) / EaseIn);
            if (now > until) w *= 1f - (now - until) / EaseOut;
            // El primer cuadro (now == since) ya cuenta como activo: si no, renovarlo lo reiniciaría siempre.
            return Mathf.Max(w, 0.01f);
        }
    }
}

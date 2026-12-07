using UnityEngine;

namespace SpellSimulator.Output
{
    /// <summary>
    /// Cuentas puras de la masa de agua que flota sobre el sello (FISICAS_PLAN, Plan W c): tamaño según el agarre y la tinta,
    /// temblor (aplastar y estirar sin cambiar el volumen), goteo, caída y litros que deja al reventar. Testeado en EditMode.
    /// </summary>
    public static class WaterOrbMath
    {
        public const float MinRadius = 0.15f;
        public const float MaxRadius = 0.7f;
        /// <summary>Fracción del radio del agarre que ocupa la masa.</summary>
        public const float HoldFraction = 0.4f;
        /// <summary>Amplitud del temblor (fracción del radio).</summary>
        public const float WobbleAmplitude = 0.09f;
        /// <summary>Gotas por segundo mientras flota (a tinta 1).</summary>
        public const float DripsPerSecond = 3f;
        /// <summary>Litros de agua por metro cúbico de masa (para el charco al reventar).</summary>
        public const float LitersPerCubicMeter = 1000f;
        /// <summary>Tope del charco que deja (litros).</summary>
        public const float MaxPuddleLiters = 40f;

        /// <summary>Radio de la masa: una parte del agarre, más grande con tinta poderosa (raíz cúbica: la tinta suma volumen).</summary>
        public static float Radius(float holdRadius, float inkPower)
        {
            float ink = Mathf.Max(0.25f, inkPower);
            return Mathf.Clamp(holdRadius * HoldFraction * Mathf.Pow(ink, 1f / 3f), MinRadius, MaxRadius);
        }

        /// <summary>
        /// Escala del temblor en el tiempo <paramref name="t"/>: aplasta un eje y estira los otros dos para que el volumen no cambie
        /// (x·y·z = 1). <paramref name="calm"/> 0 = quieta, 1 = tiembla del todo.
        /// </summary>
        public static Vector3 Wobble(float t, float calm)
        {
            float a = WobbleAmplitude * Mathf.Clamp01(calm);
            float y = 1f + a * Mathf.Sin(t * 7.3f) + a * 0.5f * Mathf.Sin(t * 12.1f + 1.3f);
            float xz = 1f / Mathf.Sqrt(y);
            float twist = 1f + a * 0.4f * Mathf.Sin(t * 9.7f + 0.6f);
            return new Vector3(xz * twist, y, xz / twist);
        }

        /// <summary>Litros del charco que deja al reventar (volumen de la esfera, con tope).</summary>
        public static float PuddleLiters(float radius)
        {
            float volume = 4f / 3f * Mathf.PI * radius * radius * radius;
            return Mathf.Min(volume * LitersPerCubicMeter * 0.05f, MaxPuddleLiters);
        }

        /// <summary>Un paso de caída libre (sin rozamiento): devuelve la nueva posición y actualiza la velocidad.</summary>
        public static Vector3 Fall(Vector3 position, ref Vector3 velocity, Vector3 gravity, float dt)
        {
            velocity += gravity * dt;
            return position + velocity * dt;
        }
    }
}

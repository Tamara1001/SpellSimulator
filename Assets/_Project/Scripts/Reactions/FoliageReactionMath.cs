using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Cuentas del follaje que reacciona (follaje-reacciona, 2026-12-08): cuanto se ralea una copa con el viento y con el fuego,
    /// cuando vuelve a crecer, cuanta erosion le toca al shader StylizedFoliage, cuantas hojitas salen volando y cuantas gotas
    /// caen de una copa mojada. Logica pura (la usa <see cref="FoliageBurn"/>; test en FoliageReactionMathTests).
    /// <para>«Raleo» va de 0 (copa entera) a 1 (sin hojas). La copa se ralea subiendo la erosion del shader desde la del artista
    /// hasta <see cref="FullErode"/>, y al llegar a <see cref="HiddenAt"/> se apagan sus renderers.</para>
    /// </summary>
    public static class FoliageReactionMath
    {
        /// <summary>Erosion del shader con la copa pelada (el maximo del rango de _Erode).</summary>
        public const float FullErode = 1.5f;
        /// <summary>Raleo desde el que la copa ya no se dibuja (los renderers se apagan: tambien ahorra draw calls).</summary>
        public const float HiddenAt = 0.97f;
        /// <summary>Raleo por segundo con el viento a intensidad 1 (unos 4 s para dejar la copa rala).</summary>
        public const float WindStripPerSecond = 0.22f;
        /// <summary>El viento ralea pero no pela del todo: siempre quedan algunas hojas.</summary>
        public const float WindMaxThin = 0.85f;
        /// <summary>Raleo por unidad de quemado: la copa queda sin hojas un poco antes de que el arbol termine de arder.</summary>
        public const float BurnThinGain = 1.15f;
        /// <summary>
        /// Segundos sin viento ni fuego, y con el tronco ya limpio de carbon (<see cref="LeavesWait"/>), antes de que la copa empiece a
        /// crecer de nuevo. follaje18: era 8 s (Tamara: «las hojas rebrotan demasiado rapido»).
        /// </summary>
        public const float RegrowDelay = 30f;
        /// <summary>Segundos que tarda en volver a crecer una copa pelada entera. follaje18: era 120 s.</summary>
        public const float RegrowSeconds = 180f;
        /// <summary>follaje18: segundos despues de apagarse el fuego antes de que el carbon del arbol empiece a irse.</summary>
        public const float CharFadeDelay = 10f;
        /// <summary>follaje18: segundos que tarda un arbol carbonizado entero en volver a su color (tronco y ramas, de a poco).</summary>
        public const float CharFadeSeconds = 75f;
        /// <summary>follaje18: quemado por debajo del cual el tronco cuenta como limpio y las hojas ya pueden volver.</summary>
        public const float CharClearAt = 0.02f;

        /// <summary>
        /// follaje18: quemado (lo que se ve carbonizado) despues de un tick de recuperacion. No baja mientras arde ni antes de
        /// <see cref="CharFadeDelay"/> desde que se apago; despues, un arbol negro entero vuelve a su color en <see cref="CharFadeSeconds"/>.
        /// Con las hojas que rebrotan recien con el tronco limpio: carbon 1 → limpio a los 85 s, hojas desde los ~115 s, copa entera a los ~5 min.
        /// </summary>
        public static float CharFade(float burnProgress, float sinceFire, bool burning, float dt)
        {
            if (burnProgress <= 0f || burning || sinceFire < CharFadeDelay) return burnProgress;
            return Mathf.Max(0f, burnProgress - Mathf.Max(0f, dt) / CharFadeSeconds);
        }

        /// <summary>follaje18: true si las hojas todavia esperan (el arbol sigue con carbon a la vista).</summary>
        public static bool LeavesWait(float burnProgress) => burnProgress > CharClearAt;
        /// <summary>Hojitas que salen volando al pelar una copa entera (antes del presupuesto de particulas).</summary>
        public const float LeavesPerThin = 40f;
        /// <summary>Humedad desde la que una copa gotea.</summary>
        public const float DripWetness = 0.15f;
        /// <summary>Gotas por segundo de una copa entera empapada.</summary>
        public const float DripsPerSecond = 9f;

        /// <summary>Raleo despues de un tick de viento de <paramref name="intensity"/> (0..1).</summary>
        public static float WindThin(float thin, float intensity, float dt)
        {
            if (thin >= WindMaxThin) return thin;
            return Mathf.Min(WindMaxThin, thin + Mathf.Clamp01(intensity) * WindStripPerSecond * Mathf.Max(0f, dt));
        }

        /// <summary>Raleo despues de que el quemado paso de <paramref name="lastProgress"/> a <paramref name="progress"/> (solo suma lo nuevo).</summary>
        public static float BurnThin(float thin, float lastProgress, float progress)
            => Mathf.Clamp01(thin + Mathf.Max(0f, progress - lastProgress) * BurnThinGain);

        /// <summary>Rebrote: no crece mientras arde ni antes de <see cref="RegrowDelay"/>; despues, una copa entera en <see cref="RegrowSeconds"/>.</summary>
        public static float Regrow(float thin, float sinceDamage, bool burning, float dt)
        {
            if (thin <= 0f || burning || sinceDamage < RegrowDelay) return thin;
            return Mathf.Max(0f, thin - Mathf.Max(0f, dt) / RegrowSeconds);
        }

        /// <summary>Erosion del shader para un raleo, desde la del material (la que eligio el artista).</summary>
        public static float Erode(float baseErode, float thin) => Mathf.Lerp(baseErode, FullErode, Mathf.Clamp01(thin));

        /// <summary>True si la copa ya no se dibuja.</summary>
        public static bool Hidden(float thin) => thin >= HiddenAt;

        /// <summary>Hojitas a emitir por un raleo de <paramref name="lost"/>; el resto fraccionario queda en <paramref name="carry"/>.</summary>
        public static int LeavesFor(float lost, ref float carry)
        {
            if (lost <= 0f) return 0;
            carry += lost * LeavesPerThin;
            int n = Mathf.FloorToInt(carry);
            carry -= n;
            return n;
        }

        /// <summary>Gotas de un tick: mas cuanto mas mojada y mas hojas tiene; nada seca o pelada.</summary>
        public static int DripsFor(float wetness, float thin, float dt, ref float carry)
        {
            if (wetness < DripWetness || Hidden(thin) || dt <= 0f) { carry = 0f; return 0; }
            carry += DripsPerSecond * Mathf.Clamp01(wetness) * (1f - Mathf.Clamp01(thin)) * dt;
            int n = Mathf.FloorToInt(carry);
            carry -= n;
            return n;
        }

        /// <summary>Color de las hojas mojadas: un poco mas oscuras (la mitad del oscurecimiento del perfil).</summary>
        public static Color Wet(Color color, float wetDarkening, float wetness)
        {
            float k = 1f - Mathf.Clamp01(wetDarkening) * 0.5f * Mathf.Clamp01(wetness);
            return new Color(color.r * k, color.g * k, color.b * k, color.a);
        }
    }
}

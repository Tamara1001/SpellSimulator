namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Tope de llamas visibles en incendios grandes (auditoría de diseño #13, 2026-12-17). Solo los K objetos que arden más cerca
    /// del jugador local muestran las llamas (BurnEffect: lenguas, cuerpo, chispas, brillo y humo); el resto sigue ardiendo igual
    /// (la simulación no cambia) y se ve con el carbón y las brasas del shader. Lógica pura: ElementReactive la usa cada 0,25 s.
    /// </summary>
    public static class FlameCapMath
    {
        /// <summary>Llamas a la vez en el visor (Quest).</summary>
        public const int VrCap = 8;
        /// <summary>Llamas a la vez en PC.</summary>
        public const int PcCap = 16;
        /// <summary>
        /// Histéresis: la que ya se ve compite con su distancia al cuadrado por este factor (0,8 en metros). Así dos objetos casi a
        /// la misma distancia no se pasan la llama de uno al otro en cada reparto.
        /// </summary>
        public const float KeepBias = 0.64f;
        /// <summary>Segundos entre repartos.</summary>
        public const float RebalanceInterval = 0.25f;

        /// <summary>Medición A/B en el mismo build (PC1): con este argumento no hay tope (todas las que arden muestran llamas, como antes).</summary>
        public const string OffArg = "-sintopellamas";

        public static int Cap(bool isVr) => isVr ? VrCap : PcCap;

        private static int disabled = -1;

        /// <summary>¿Se lanzó con <see cref="OffArg"/>? Se lee una vez.</summary>
        public static bool Disabled
        {
            get
            {
                if (disabled < 0) disabled = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), OffArg) >= 0 ? 1 : 0;
                return disabled == 1;
            }
        }

        /// <summary>Puntaje de un objeto que arde (menor = más prioridad). Inactivo = nunca muestra llamas.</summary>
        public static float Score(float sqrDistance, bool shown, bool active) =>
            !active ? float.PositiveInfinity : shown ? sqrDistance * KeepBias : sqrDistance;

        /// <summary>
        /// Marca en <paramref name="chosen"/> los <paramref name="k"/> puntajes más chicos de los primeros <paramref name="count"/>
        /// (los infinitos nunca). Sin alocar: O(count · k), con count del orden de las decenas. Devuelve cuántos eligió.
        /// </summary>
        public static int SelectNearest(float[] scores, int count, int k, bool[] chosen)
        {
            for (int i = 0; i < count; i++) chosen[i] = false;
            int picked = 0;
            while (picked < k)
            {
                int best = -1;
                for (int i = 0; i < count; i++)
                {
                    if (chosen[i] || float.IsPositiveInfinity(scores[i])) continue;
                    if (best < 0 || scores[i] < scores[best]) best = i;
                }
                if (best < 0) break;
                chosen[best] = true;
                picked++;
            }
            return picked;
        }
    }
}

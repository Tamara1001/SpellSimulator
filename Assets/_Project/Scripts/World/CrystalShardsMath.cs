using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// cristales18b: aspecto de las esquirlas de cristal (celestes y con brillo) sobre el sistema global de opt-romper. Logica pura
    /// (tests: CrystalShardsMathTests): los dos celestes entre los que varia cada esquirla, el brillo helado de StylizedLit y cuantos
    /// destellos acompanian cada rafaga (con el presupuesto de particulas).
    /// </summary>
    public static class CrystalShardsMath
    {
        /// <summary>Cada esquirla toma un celeste entre estos dos (claro casi blanco y celeste hielo).</summary>
        public static readonly Color PaleIce = new Color(0.78f, 0.96f, 1f, 1f);
        public static readonly Color DeepIce = new Color(0.45f, 0.82f, 1f, 1f);
        /// <summary>Brillo helado de StylizedLit para las esquirlas (rgb color, a fuerza): mas fuerte que lo cristalizado, son chiquitas.</summary>
        public static readonly Color FrostGlow = new Color(0.55f, 0.9f, 1f, 1.3f);
        /// <summary>Destellos aditivos por rafaga (a escala 1) y su vida (s).</summary>
        public const int GlintsPerBurst = 4;
        public const float GlintSeconds = 0.35f;
        /// <summary>Topes de destellos vivos (PC / VR) en el sistema global de destellos.</summary>
        public const int MaxGlintsPC = 64, MaxGlintsVR = 24;

        /// <summary>Celeste de una esquirla para <paramref name="t"/> en 0..1 (al azar).</summary>
        public static Color ShardColor(float t) => Color.Lerp(PaleIce, DeepIce, Mathf.Clamp01(t));

        /// <summary>Destellos de una rafaga con el multiplicador del presupuesto (0 si el presupuesto es 0; minimo 1 si hay presupuesto).</summary>
        public static int Glints(float budgetScale)
        {
            if (budgetScale <= 0f) return 0;
            return Mathf.Max(1, Mathf.RoundToInt(GlintsPerBurst * budgetScale));
        }
    }
}

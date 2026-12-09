using UnityEngine;

namespace SpellSimulator.Output
{
    /// <summary>
    /// Luz del hechizo de cristal (cristales18): una sola en todo el mundo (<see cref="CrystalLight"/>), celeste, sin sombras y con tope de
    /// rango e intensidad (mas bajo en VR). Destella al lanzar, queda suave mientras dura el cristal y se apaga al final. Logica pura
    /// (tests: CrystalGlowMathTests).
    /// </summary>
    public static class CrystalGlowMath
    {
        public static readonly Color LightColor = new Color(0.55f, 0.85f, 1f);
        /// <summary>Intensidad del destello y la que queda mientras dura.</summary>
        public const float FlashIntensity = 1.8f, HoldIntensity = 0.7f;
        /// <summary>VR (Quest): la misma curva escalada.</summary>
        public const float VrIntensityScale = 0.7f;
        /// <summary>Segundos del destello (sube rapido y baja a la intensidad que queda) y del apagado final.</summary>
        public const float FlashSeconds = 0.5f, FadeSeconds = 1f;
        /// <summary>Rango (m): crece con la esfera, con tope (PC / VR).</summary>
        public const float RangePerRadius = 1.5f, MaxRange = 6f, MaxRangeVr = 4f, MinRange = 1.5f;

        public static float Range(float radius, bool vr) => Mathf.Clamp(radius * RangePerRadius, MinRange, vr ? MaxRangeVr : MaxRange);

        /// <summary>Intensidad a los <paramref name="t"/> s de una luz que dura <paramref name="life"/> s.</summary>
        public static float Intensity(float t, float life, bool vr)
        {
            if (t < 0f || t >= life) return 0f;
            float k;
            if (t < FlashSeconds)
            {
                float x = t / FlashSeconds;   // sube en el primer 20 % y baja hasta lo que queda
                k = x < 0.2f ? Mathf.Lerp(0f, FlashIntensity, x / 0.2f) : Mathf.Lerp(FlashIntensity, HoldIntensity, (x - 0.2f) / 0.8f);
            }
            else k = HoldIntensity;
            float left = life - t;
            if (left < FadeSeconds) k *= left / FadeSeconds;
            return vr ? k * VrIntensityScale : k;
        }
    }
}

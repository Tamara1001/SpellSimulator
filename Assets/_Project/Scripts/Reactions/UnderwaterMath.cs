using UnityEngine;

namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Cuentas puras del efecto bajo el agua (Docs/AGUA_BAJO_AGUA_PROPUESTA.md, aprobada por Tamara el 2026-12-07): fundido al entrar y
    /// salir, niebla lineal por profundidad (el modo de la escena, para no depender de variantes de niebla que la build descarta),
    /// color, filtro de sonido y burbujas. Sin Unity salvo Mathf/Color.
    /// </summary>
    public static class UnderwaterMath
    {
        /// <summary>Segundos del fundido al entrar o salir del agua.</summary>
        public const float FadeSeconds = 0.3f;
        /// <summary>Profundidad (m) a la que el color y la niebla llegan a su valor de fondo.</summary>
        public const float DeepAt = 4f;
        /// <summary>Margen bajo la superficie para contar como sumergido (m): la cámara justo en la línea no parpadea.</summary>
        public const float SurfaceMargin = 0.02f;
        /// <summary>Fin de la niebla (m) cerca de la superficie y en lo hondo: PC (con el tinte encima) y VR.</summary>
        public const float FogEndShallowPc = 22f, FogEndDeepPc = 10f, FogEndShallowVr = 14f, FogEndDeepVr = 7f;
        /// <summary>Corte del filtro pasa-bajos (Hz): seco y sumergido.</summary>
        public const float CutoffDry = 22000f, CutoffWet = 900f;
        /// <summary>Burbujas por segundo alrededor de la cabeza y tope de particulas vivas.</summary>
        public const float BubbleRatePc = 9f, BubbleRateVr = 5f;
        public const int MaxBubblesPc = 24, MaxBubblesVr = 12;

        public static readonly Color ShallowColor = new Color(0.27f, 0.63f, 0.78f);
        public static readonly Color DeepColor = new Color(0.07f, 0.26f, 0.42f);

        /// <summary>Acerca <paramref name="current"/> (0..1) a <paramref name="target"/> en <see cref="FadeSeconds"/>.</summary>
        public static float Step(float current, float target, float dt)
        {
            return Mathf.MoveTowards(current, Mathf.Clamp01(target), dt / FadeSeconds);
        }

        /// <summary>Profundidad de la cámara bajo la superficie (m); 0 o negativo = afuera.</summary>
        public static float Depth(float cameraY, float surfaceY) => surfaceY - SurfaceMargin - cameraY;

        /// <summary>0 en la superficie, 1 desde <see cref="DeepAt"/>.</summary>
        public static float DepthFactor(float depth) => Mathf.Clamp01(depth / DeepAt);

        public static Color FogColor(float depth) => Color.Lerp(ShallowColor, DeepColor, DepthFactor(depth));

        public static float FogEnd(float depth, bool vr)
        {
            float f = DepthFactor(depth);
            return vr ? Mathf.Lerp(FogEndShallowVr, FogEndDeepVr, f) : Mathf.Lerp(FogEndShallowPc, FogEndDeepPc, f);
        }

        /// <summary>Corte del pasa-bajos segun el fundido (interpolacion logaritmica: suena pareja).</summary>
        public static float Cutoff(float blend)
        {
            float b = Mathf.Clamp01(blend);
            return Mathf.Exp(Mathf.Lerp(Mathf.Log(CutoffDry), Mathf.Log(CutoffWet), b));
        }

        public static float BubbleRate(bool vr) => vr ? BubbleRateVr : BubbleRatePc;

        public static int MaxBubbles(bool vr) => vr ? MaxBubblesVr : MaxBubblesPc;

        /// <summary>Mezcla un valor de la escena con el de bajo el agua segun el fundido.</summary>
        public static float Mix(float dry, float wet, float blend) => Mathf.Lerp(dry, wet, Mathf.Clamp01(blend));
    }
}

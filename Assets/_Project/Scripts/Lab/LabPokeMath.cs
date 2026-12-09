using UnityEngine;

namespace SpellSimulator.Lab
{
    /// <summary>Estado de un botón por toque frente a una yema (una por mano). Lo guarda quien llama; sin allocations.</summary>
    public struct LabPokeState
    {
        /// <summary>La yema está hundida en el botón (ya disparó; espera que salga para volver a armarse).</summary>
        public bool Down;
        /// <summary>La yema pasó por delante de la cara del botón: el próximo hundimiento cuenta como toque.</summary>
        public bool Armed;
        /// <summary>Momento (s) del último toque, para el anti-doble-toque.</summary>
        public float LastPress;
        /// <summary>Cuánto (m, 0..<see cref="LabPokeMath.PressDepth"/>) está hundida la tapa, para animarla.</summary>
        public float Push;
    }

    /// <summary>
    /// Matemática pura de los botones por toque del laboratorio v7 (ver LABORATORIO_V7_PLAN §6). La yema se pasa en el espacio
    /// local del botón: +Y es la normal de la cara (lo que sale del botón) y la huella ocupa ±half.x en X y ±half.y en Z. Un toque
    /// cuenta solo si la yema entra por la cara (pasó antes por la franja de delante), así una mano que barre el escritorio de
    /// costado o por debajo no aprieta nada. Histéresis entre hundir y soltar y un tiempo mínimo entre toques.
    /// </summary>
    public static class LabPokeMath
    {
        /// <summary>Hundimiento (m) que dispara el toque.</summary>
        public const float PressDepth = 0.012f;
        /// <summary>Por debajo de este hundimiento (m) el botón se suelta.</summary>
        public const float ReleaseDepth = 0.004f;
        /// <summary>Altura (m) de la franja de delante de la cara donde la yema arma el botón.</summary>
        public const float HoverHeight = 0.06f;
        /// <summary>Más hundido que esto (m) no es un toque sino la mano atravesando el mueble.</summary>
        public const float MaxDepth = 0.06f;
        /// <summary>Margen lateral (m) alrededor de la huella (el dedo tiene grosor y el rastreo tiembla).</summary>
        public const float Margin = 0.01f;
        /// <summary>Tiempo mínimo (s) entre dos toques del mismo botón.</summary>
        public const float Cooldown = 0.25f;

        /// <summary>True si la yema (local) cae sobre la huella del botón, con margen.</summary>
        public static bool InFootprint(Vector3 local, Vector2 half) =>
            Mathf.Abs(local.x) <= half.x + Margin && Mathf.Abs(local.z) <= half.y + Margin;

        /// <summary>Hundimiento (m) de la yema: positivo = adentro del botón.</summary>
        public static float Depth(Vector3 local) => -local.y;

        /// <summary>
        /// Avanza el estado con la yema en local y devuelve true en el instante del toque. <paramref name="time"/> es el reloj del
        /// que llama (s, sin escala).
        /// </summary>
        public static bool Step(ref LabPokeState s, Vector3 local, Vector2 half, float time)
        {
            bool over = InFootprint(local, half);
            float depth = Depth(local);
            s.Push = over ? Mathf.Clamp(depth, 0f, PressDepth) : 0f;
            if (s.Down)
            {
                if (!over || depth < ReleaseDepth || depth > MaxDepth) s.Down = false;
                return false;
            }
            if (!over || depth < -HoverHeight || depth > MaxDepth) { s.Armed = false; return false; }
            if (depth <= 0f) { s.Armed = true; return false; }
            if (!s.Armed || depth < PressDepth || time - s.LastPress < Cooldown) return false;
            s.Down = true;
            s.Armed = false;
            s.LastPress = time;
            return true;
        }

        /// <summary>
        /// Valor tras apretar ◀ (dir −1) o ▶ (dir +1): suma un paso y recorta a [min, max]; con <paramref name="wrap"/> da la
        /// vuelta (listas: después del último viene el primero). Un paso ≤ 0 se toma como 1.
        /// </summary>
        public static float StepValue(float value, int dir, float min, float max, float step, bool wrap)
        {
            if (step <= 0f) step = 1f;
            if (max < min) max = min;
            float next = value + Mathf.Sign(dir) * step;
            if (dir == 0) next = value;
            const float eps = 1e-4f;
            if (wrap)
            {
                if (next > max + eps) return min;
                if (next < min - eps) return max;
                return next;
            }
            return Mathf.Clamp(next, min, max);
        }

        /// <summary>
        /// Laboratorio 20 (L20b): cuánto se llena la barra de una variable, 0..1 entre <paramref name="min"/> y <paramref name="max"/>
        /// (recortado). Con un rango vacío la barra queda llena si hay valor.
        /// </summary>
        public static float Fill01(float value, float min, float max)
        {
            if (max - min <= 1e-6f) return value >= min ? 1f : 0f;
            return Mathf.Clamp01((value - min) / (max - min));
        }
    }
}

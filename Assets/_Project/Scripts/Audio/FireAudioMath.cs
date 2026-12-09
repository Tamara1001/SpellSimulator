using UnityEngine;

namespace SpellSimulator.Audio
{
    /// <summary>
    /// audio21: el fuego suena mientras haya llamas (pedido de Lucio): el hechizo de fuego mientras echa llamas, el pasto que arde y los
    /// objetos prendidos (estos ya los cubre ElementReactive). Lógica pura, sin Unity más allá de Mathf; la fija un test.
    /// </summary>
    public static class FireAudioMath
    {
        /// <summary>El pasto que arde se oye a menos de esto (m) del oyente; más lejos el loop se corta.</summary>
        public const float GrassHearRadius = 30f;
        /// <summary>Celdas que se miran por vez (buffers preasignados) y con cuántas cerca el incendio suena al máximo.</summary>
        public const int GrassSamples = 24, GrassFullCells = 12;
        /// <summary>Volumen (escala del cue) de una sola celda ardiendo y del incendio a pleno.</summary>
        public const float GrassMinVolume = 0.35f, GrassMaxVolume = 1f;
        /// <summary>Cada cuánto (s) se vuelve a mirar el incendio: el loop se mueve y cambia de volumen de a saltos chicos.</summary>
        public const float GrassTick = 0.25f;
        /// <summary>Parte de la liberación (cuando la llama se achica) en la que el hechizo todavía suena.</summary>
        public const float ReleaseTail = 0.5f;

        /// <summary>Volumen del incendio según cuántas celdas arden cerca: más pasto ardiendo, más fuerte.</summary>
        public static float GrassVolume(int burningNear)
        {
            if (burningNear <= 0) return 0f;
            return Mathf.Lerp(GrassMinVolume, GrassMaxVolume, Mathf.Clamp01((burningNear - 1f) / (GrassFullCells - 1f)));
        }

        /// <summary>
        /// ¿El hechizo está echando llamas? Desde el golpe (<paramref name="sinceStrike"/> &gt;= 0) hasta el final del cuerpo y un poco de
        /// la liberación. La carga (antes del golpe) todavía no suena a fuego.
        /// </summary>
        public static bool SpellFlaming(float sinceStrike, float strikeSeconds, float bodySeconds, float releaseSeconds) =>
            sinceStrike >= 0f && sinceStrike < strikeSeconds + bodySeconds + releaseSeconds * ReleaseTail;

        /// <summary>Índice de la muestra más cercana a <paramref name="listener"/> (o -1 si no hay).</summary>
        public static int Nearest(Vector3[] samples, int count, Vector3 listener)
        {
            int best = -1;
            float bestSq = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                float d = (samples[i] - listener).sqrMagnitude;
                if (d < bestSq) { bestSq = d; best = i; }
            }
            return best;
        }
    }
}

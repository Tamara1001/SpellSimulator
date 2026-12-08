using UnityEngine;

namespace SpellSimulator.UI
{
    /// <summary>
    /// Reglas puras de los efectos del menu principal (plan estetico, puntos 5 a 8): pulso y parallax del logo y la mancha
    /// de tinta que tapa la pantalla al pasar a jugar. Sin estado ni GC; los tests de EditMode las cubren.
    /// </summary>
    public static class MenuFxMath
    {
        /// <summary>Cuanto crece el logo en el pulso (1,8 %) y cada cuanto late (segundos).</summary>
        public const float LogoPulseAmount = 0.018f;
        public const float LogoPulsePeriod = 3.2f;

        /// <summary>Desplazamiento maximo por parallax (px del panel): el logo se mueve mas que las motas (esta mas cerca).</summary>
        public const float ParallaxLogoPx = 16f;
        public const float ParallaxMotesPx = 7f;

        /// <summary>Que tan rapido el parallax alcanza al mouse (mas alto = mas rapido).</summary>
        public const float ParallaxFollow = 6f;

        /// <summary>La tinta tapa la pantalla en <see cref="InkCoverSeconds"/>; recien ahi se entra al juego y se retira.</summary>
        public const float InkCoverSeconds = 0.42f;
        public const float InkRecedeSeconds = 0.55f;

        /// <summary>Lados del poligono de cada mancha (borde ondulado).</summary>
        public const int InkSides = 48;

        /// <summary>El borde ondulado nunca baja de este factor del radio (para la garantia de cobertura).</summary>
        public const float InkWobbleMin = 0.86f;

        /// <summary>
        /// Manchas de tinta: x, y (0..1 del panel, y hacia abajo), radio maximo (fraccion de la diagonal) y retardo (0..1 del
        /// avance). Arrancan del lado de la columna de botones; la del centro, ultima, tapa todo sola (0,75 x 0,86 &gt; 0,5).
        /// </summary>
        public static readonly Vector4[] InkBlobs =
        {
            new Vector4(0.18f, 0.45f, 0.32f, 0.00f),
            new Vector4(0.10f, 0.80f, 0.28f, 0.05f),
            new Vector4(0.25f, 0.15f, 0.26f, 0.08f),
            new Vector4(0.45f, 0.70f, 0.30f, 0.12f),
            new Vector4(0.70f, 0.25f, 0.30f, 0.18f),
            new Vector4(0.60f, 0.90f, 0.25f, 0.20f),
            new Vector4(0.85f, 0.70f, 0.30f, 0.22f),
            new Vector4(0.50f, 0.50f, 0.75f, 0.30f),
        };

        /// <summary>Escala del logo en el instante t (segundos): late suave entre 1 - a y 1 + a.</summary>
        public static float LogoPulse(float t) => 1f + LogoPulseAmount * Mathf.Sin(t * (2f * Mathf.PI / LogoPulsePeriod));

        /// <summary>
        /// Parallax normalizado (-1..1) para el mouse en <paramref name="mouse01"/> (0..1, y hacia abajo como el panel): el logo
        /// va en contra del mouse. Apagado (VR, sin mouse) devuelve cero.
        /// </summary>
        public static Vector2 Parallax(Vector2 mouse01, bool enabled)
        {
            if (!enabled) return Vector2.zero;
            float x = Mathf.Clamp01(mouse01.x) - 0.5f;
            float y = Mathf.Clamp01(mouse01.y) - 0.5f;
            return new Vector2(-2f * x, -2f * y);
        }

        /// <summary>Acerca <paramref name="current"/> a <paramref name="target"/> sin depender de los cuadros por segundo.</summary>
        public static Vector2 Follow(Vector2 current, Vector2 target, float dt)
            => Vector2.Lerp(current, target, 1f - Mathf.Exp(-ParallaxFollow * Mathf.Max(0f, dt)));

        /// <summary>
        /// Avance de la tinta (0 nada, 1 pantalla tapada). Mientras tapa (<paramref name="recedeStart"/> &lt; 0) sube en
        /// <see cref="InkCoverSeconds"/>; al retirarse baja en <see cref="InkRecedeSeconds"/>.
        /// </summary>
        public static float InkProgress(float now, float coverStart, float recedeStart)
        {
            if (recedeStart >= 0f) return 1f - Mathf.Clamp01((now - recedeStart) / InkRecedeSeconds);
            return Mathf.Clamp01((now - coverStart) / InkCoverSeconds);
        }

        /// <summary>Radio de una mancha (fraccion de la diagonal) para ese avance: nace en su retardo y frena al llegar.</summary>
        public static float InkRadius(float progress, Vector4 blob)
        {
            float span = Mathf.Max(0.0001f, 1f - blob.w);
            float t = Mathf.Clamp01((progress - blob.w) / span);
            float u = 1f - t;
            return blob.z * (1f - u * u * u);
        }

        /// <summary>Fase del borde ondulado de la mancha i (cada una distinta).</summary>
        public static float InkPhase(int index) => index * 1.7f;

        /// <summary>Factor del radio en ese angulo (borde ondulado, entre 0,87 y 1,13; <see cref="InkWobbleMin"/> deja margen).</summary>
        public static float InkWobble(float angle, float phase)
            => 1f + 0.08f * Mathf.Sin(5f * angle + phase) + 0.05f * Mathf.Sin(9f * angle + 2f * phase);

        /// <summary>
        /// ¿La tinta tapa ese punto (0..1 del panel) con ese avance? Panel de <paramref name="aspect"/> x 1. Para los tests:
        /// el dibujo (InkWipe) usa las mismas manchas.
        /// </summary>
        public static bool InkCovers(Vector2 point01, float aspect, float progress)
        {
            float diag = Mathf.Sqrt(aspect * aspect + 1f);
            var p = new Vector2(point01.x * aspect, point01.y);
            for (int i = 0; i < InkBlobs.Length; i++)
            {
                Vector4 b = InkBlobs[i];
                float r = InkRadius(progress, b) * diag;
                if (r <= 0f) continue;
                Vector2 d = p - new Vector2(b.x * aspect, b.y);
                float dist = d.magnitude;
                if (dist <= 1e-5f) return true;
                if (dist <= r * InkWobble(Mathf.Atan2(d.y, d.x), InkPhase(i))) return true;
            }
            return false;
        }
    }
}

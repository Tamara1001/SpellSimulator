using UnityEngine;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Reglas del contorno de «lo que estas apuntando se puede agarrar o usar» (<see cref="AimOutline"/>). Mismo lenguaje que el
    /// resplandor de la torre-tutorial (estilo A de INFORMACION: un casco de tinta), pero en CREMA con un latido sutil: el dorado es
    /// «esto es lo que sigue en el tutorial» (InteractHint) y el crema es «esto estoy apuntando» (acordado con INFORMACION).
    /// Logica pura, con test EditMode.
    /// </summary>
    public static class AimOutlineMath
    {
        /// <summary>Periodo del latido (s), sutil (el del tutorial, dorado, es de 1,6 s).</summary>
        public const float PulsePeriod = 1.2f;
        /// <summary>Ancho en metros por metro de tamaño del objeto, con tope abajo y arriba (un frasco y un caballete se ven parecido).</summary>
        public const float WidthPerMeter = 0.045f, MinWidth = 0.005f, MaxWidth = 0.02f;
        /// <summary>El latido mueve el ancho entre estos factores.</summary>
        public const float PulseMin = 0.95f, PulseMax = 1.1f;
        /// <summary>Crema / blanco calido (apenas mas claro al latir). No dorado: el dorado es del tutorial.</summary>
        public static readonly Color CreamLow = new Color(1f, 0.97f, 0.88f, 1f), CreamHigh = new Color(1f, 0.99f, 0.94f, 1f);

        /// <summary>Latido entre 0 y 1.</summary>
        public static float Pulse(float time) => 0.5f + 0.5f * Mathf.Sin(time * (2f * Mathf.PI / PulsePeriod));

        /// <summary>Ancho base segun el lado mayor del objeto (m).</summary>
        public static float BaseWidth(float size) => Mathf.Clamp(size * WidthPerMeter, MinWidth, MaxWidth);

        /// <summary>Tope del ancho (m) en objetos finos como una hoja (contorno23): ahi el ancho por lado mayor quedaba como un marco grueso.</summary>
        public const float ThinMaxWidth = 0.005f;
        /// <summary>Un objeto es «fino» si su lado menor es menos que esta fraccion del mayor (hojas, lienzos, carteles).</summary>
        public const float ThinRatio = 0.06f;

        /// <summary>Recorta el ancho de contorno en objetos finos (lado menor / mayor &lt; <see cref="ThinRatio"/>). Lo usan el dorado y el crema.</summary>
        public static float ThinCap(float width, Vector3 size)
        {
            float max = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            float min = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
            return max > 1e-5f && min < max * ThinRatio ? Mathf.Min(width, ThinMaxWidth) : width;
        }

        /// <summary>
        /// Malla plana de una sola cara (lado menor de su caja local = 0, como el Quad de los lienzos): su casco no tiene caras de atras
        /// y necesita dibujarse de los dos lados (contorno23). Una caja fina (con espesor) no cuenta: su casco ya es cerrado.
        /// </summary>
        public static bool IsFlat(Vector3 extents) => Mathf.Min(extents.x, Mathf.Min(extents.y, extents.z)) < 1e-5f
                                                     && Mathf.Max(extents.x, Mathf.Max(extents.y, extents.z)) > 1e-4f;

        /// <summary>
        /// contorno26: ¿el pixel del casco de una malla plana se descarta? Si, cuando cae ADENTRO de la malla original (<paramref name="local"/>:
        /// su posicion local relativa al centro de la caja; <paramref name="extents"/>: la media caja). El casco de una hoja queda en el mismo
        /// plano que la hoja y el Offset del shader solo lo corre un pelo: en PC, dibujando sobre un papel del tutorial, el dorado a veces
        /// ganaba el empate de profundidad y tapaba la tinta. Adentro manda la hoja; del casco solo queda el borde que sobresale. El eje sin
        /// espesor no cuenta; sin caja no se recorta. Es la regla del fragment de OutlineHighlight.shader (_ClipFace), solo en mallas planas.
        /// </summary>
        public static bool ClipsFace(Vector3 local, Vector3 extents)
        {
            if (Mathf.Max(extents.x, Mathf.Max(extents.y, extents.z)) <= 1e-5f) return false;
            return Inside(local.x, extents.x) && Inside(local.y, extents.y) && Inside(local.z, extents.z);
        }

        private static bool Inside(float v, float extent) => extent <= 1e-5f || Mathf.Abs(v) < extent;

        /// <summary>
        /// espejo25: ¿una pieza con un material en esta cola queda SIN casco? Los pases del espejo falso (marca, borrado, cuarto y cuerpos
        /// reflejados, sello: <see cref="World.FakeMirrorMath.MarkQueue"/> a <see cref="World.FakeMirrorMath.SealQueue"/>) dependen del
        /// stencil de la luna. El casco no lo mira: el del cuarto reflejado (una malla del cuarto entero, detras del vidrio) se dibujaba
        /// como una mole crema encima de todo y tapaba al jugador. Esas piezas no llevan contorno (el marco y el pie del espejo, si).
        /// </summary>
        public static bool SkipsHull(int renderQueue) =>
            renderQueue >= World.FakeMirrorMath.MarkQueue && renderQueue <= World.FakeMirrorMath.SealQueue;

        /// <summary>Ancho con el latido aplicado.</summary>
        public static float Width(float baseWidth, float pulse) => baseWidth * Mathf.Lerp(PulseMin, PulseMax, Mathf.Clamp01(pulse));

        /// <summary>Color con el latido aplicado.</summary>
        public static Color Tint(float pulse) => Color.Lerp(CreamLow, CreamHigh, Mathf.Clamp01(pulse));

        /// <summary>[VR] Agarre de cerca (controles21): blanco frio, para distinguirlo del crema de lo apuntado con el rayo.</summary>
        public static readonly Color NearLow = new Color(0.72f, 0.9f, 1f, 1f), NearHigh = new Color(0.86f, 0.96f, 1f, 1f);

        public static Color NearTint(float pulse) => Color.Lerp(NearLow, NearHigh, Mathf.Clamp01(pulse));

        /// <summary>
        /// Se marca lo apuntado solo si hay algo, no se esta en vista completa ni leyendo, y no es lo que ya se lleva (en la mano o
        /// arrastrado).
        /// </summary>
        public static bool Shows(bool hasTarget, bool viewOrReading, bool alreadyHeld) => hasTarget && !viewOrReading && !alreadyHeld;
    }
}

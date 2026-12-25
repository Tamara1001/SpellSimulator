using UnityEngine;

namespace SpellSimulator.World
{
    /// <summary>
    /// Cuentas para que un texto del mundo entre en su cartel, botón o tarjeta (Tamara: «algunos carteles o botones tienen texto salido del
    /// container»). Puro, con test EditMode; lo aplica <see cref="WorldTextFit"/>. Las mismas cuentas, sin Unity, en
    /// <c>Tools/medir_textos.mjs</c>: si cambian las constantes, cambiar también ahí.
    /// </summary>
    public static class TextFitMath
    {
        /// <summary>Parte del ancho que queda libre entre los dos costados. El alto no lleva margen: el renglón de TMP ya trae aire arriba y abajo.</summary>
        public const float Margin = 0.08f;
        /// <summary>Letra más chica a la que se achica solo (TMP 3D: 1,2 cm de cuerpo, la menor que ya se usa en el laboratorio).</summary>
        public const float MinReadable = 0.12f;
        /// <summary>Cuánto se achica por intento un texto de varios renglones (al achicar cambian los cortes: no alcanza una regla de tres).</summary>
        public const float WrapStep = 0.95f;
        /// <summary>Aire entre el ícono (o su flecha) y el texto de un cartel, como en el constructor del mapa (SignIcons).</summary>
        public const float IconGap = 0.04f;

        /// <summary>Holgura del alto: con el renglón justo, TMP con Truncate borra el texto entero.</summary>
        private const float HeightSlack = 0.99f;

        /// <summary>Letra mínima para un texto diseñado a <paramref name="design"/> (si ya era más chico que lo legible, no se achica más).</summary>
        public static float MinSize(float design) => Mathf.Min(design, MinReadable);

        /// <summary>¿Entra un texto que mide <paramref name="text"/> en <paramref name="box"/>? Si parte renglones, el ancho lo resuelve TMP y manda el alto.</summary>
        public static bool Fits(Vector2 text, Vector2 box, bool wraps) =>
            text.y <= box.y * HeightSlack && (wraps || text.x <= box.x * (1f - Margin));

        /// <summary>
        /// Letra para un texto de renglones fijos (sin cortes de TMP) que a <paramref name="design"/> mide <paramref name="text"/>: la de diseño si
        /// entra, si no la que entra con margen, sin bajar de <see cref="MinSize"/>.
        /// </summary>
        public static float FitSize(float design, Vector2 text, Vector2 box)
        {
            if (text.x <= 0f || text.y <= 0f || box.x <= 0f || box.y <= 0f) return design;
            float scale = Mathf.Min(box.x * (1f - Margin) / text.x, box.y * HeightSlack / text.y);
            return scale >= 1f ? design : Mathf.Max(MinSize(design), design * scale);
        }

        /// <summary>
        /// X del centro del texto de un cartel con ícono a la izquierda: si el texto empieza encima del ícono (que termina en
        /// <paramref name="iconRight"/>), lo corre a su derecha; si no, lo deja donde está.
        /// </summary>
        public static float LabelX(float labelX, float labelWidth, float iconRight)
        {
            float left = labelX - labelWidth * 0.5f;
            return left >= iconRight ? labelX : iconRight + IconGap + labelWidth * 0.5f;
        }
    }
}

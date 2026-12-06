using UnityEngine;

namespace SpellSimulator.Rendering
{
    /// <summary>
    /// Clasifica colores de vertice (sRGB) en un id de textura de detalle triplanar y lo empaca/desempaca
    /// en el canal alfa del color de vertice para el shader StylizedLit.
    /// </summary>
    public static class DetailClassifier
    {
        /// <summary>Sin textura de detalle (follaje, verdes).</summary>
        public const int None = 0;

        /// <summary>Madera (tonos calidos medios/oscuros).</summary>
        public const int Wood = 1;

        /// <summary>Revoque / yeso (neutros claros o tonos calidos muy claros).</summary>
        public const int Plaster = 2;

        /// <summary>Piedra (grises medios).</summary>
        public const int Stone = 3;

        /// <summary>Tela y colores saturados (tapas de libros, banderines, cortinas).</summary>
        public const int Cloth = 4;

        /// <summary>Metal (tonos oscuros).</summary>
        public const int Metal = 5;

        /// <summary>Papel (neutros casi blancos).</summary>
        public const int Paper = 6;

        /// <summary>Tablones de madera (pisos interiores).</summary>
        public const int Planks = 7;

        /// <summary>Piedra irregular / adoquin (rampas y caminos).</summary>
        public const int Cobble = 8;

        /// <summary>Cantidad total de ranuras codificadas en el canal alfa (la ranura 15 queda para mallas sin clasificar).</summary>
        public const int Slots = 16;

        /// <summary>Codifica un id de detalle (0..15) en el centro de su ranura en [0, 1].</summary>
        public static float Encode(int id) => (id + 0.5f) / Slots;

        /// <summary>Decodifica el canal alfa del color de vertice al id de detalle (0..15).</summary>
        public static int Decode(float a) => Mathf.Clamp(Mathf.FloorToInt(a * Slots), 0, Slots - 1);

        /// <summary>
        /// Clasifica un color sRGB en su id de detalle a partir de sus componentes HSV.
        /// </summary>
        public static int Classify(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);

            if (s < 0.12f)
            {
                if (v > 0.88f) return Paper;
                if (v > 0.6f) return Plaster;
                if (v > 0.22f) return Stone;
                return Metal;
            }

            float hue = h * 360f;
            // Se usa s >= 0.12 (en vez de 0.25) para que cremas calidos claros como #F2E6C4 clasifiquen como Plaster.
            if (hue >= 15f && hue <= 50f && s >= 0.12f)
                return s >= 0.4f && v < 0.82f ? Wood : Plaster;   // crema/revoque calido (p. ej. muros interiores de la torre) no es madera

            if (hue >= 70f && hue <= 170f)
                return None;

            if (v < 0.25f)
                return Metal;

            return Cloth;
        }

        /// <summary>Devuelve el mismo color RGB con su canal alfa seteado al id de detalle codificado.</summary>
        public static Color Tag(Color c)
        {
            c.a = Encode(Classify(c));
            return c;
        }

        /// <summary>Devuelve el mismo color RGB con su canal alfa seteado al id de detalle indicado.</summary>
        public static Color TagWith(Color c, int id)
        {
            c.a = Encode(id);
            return c;
        }
    }
}

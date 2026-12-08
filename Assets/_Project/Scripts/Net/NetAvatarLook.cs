namespace SpellSimulator.Net
{
    /// <summary>
    /// Aspecto del vestidor (pelo, cara, color de pelo, túnica, capa y piel) empaquetado para la red: un byte por opción en un
    /// <c>ulong</c>, con el bit 63 como «hay aspecto». 0 = todavía no llegó (los demás ven la cápsula de siempre).
    /// El orden de las opciones es el de <c>AvatarOption</c>.
    /// </summary>
    public static class NetAvatarLook
    {
        public const int Options = 6;
        private const ulong ValidBit = 1UL << 63;

        /// <summary>Empaqueta las opciones (cada una se recorta a 0..255).</summary>
        public static ulong Pack(int[] values)
        {
            ulong packed = ValidBit;
            if (values == null) return packed;
            for (int i = 0; i < Options && i < values.Length; i++)
            {
                int v = values[i] < 0 ? 0 : (values[i] > 255 ? 255 : values[i]);
                packed |= (ulong)v << (8 * i);
            }
            return packed;
        }

        /// <summary>True si el número trae un aspecto (no es el valor por defecto de la variable de red).</summary>
        public static bool IsValid(ulong packed) => (packed & ValidBit) != 0;

        /// <summary>Desempaqueta en <paramref name="values"/> (largo &gt;= <see cref="Options"/>). False si no hay aspecto.</summary>
        public static bool Unpack(ulong packed, int[] values)
        {
            if (!IsValid(packed) || values == null || values.Length < Options) return false;
            for (int i = 0; i < Options; i++) values[i] = (int)((packed >> (8 * i)) & 0xFF);
            return true;
        }
    }
}

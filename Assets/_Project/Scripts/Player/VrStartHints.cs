namespace SpellSimulator.Player
{
    /// <summary>
    /// ui25-textos (B3): avisos de arranque en VR (cómo abrir el cartel de controles y el menú). Salen unos segundos después de empezar,
    /// cuando ya se sabe si se juega con manos o con mandos: con las manos no se nombran sticks ni botones. Lógica pura.
    /// </summary>
    public static class VrStartHints
    {
        /// <summary>Segundos desde que arranca el rig hasta el aviso (la detección de manos tarda ~1 s en decidir).</summary>
        public const float Delay = 2.5f;

        public static string Controls(bool hands) => hands
            ? "Controles: «Ayuda» en el reloj derecho, dos toques (girá la muñeca como para mirar la hora)"
            : "Mantené el clic del stick izq.: controles";

        public static string Menu(bool hands) => hands
            ? "Menú: palma izquierda a la cara y pellizcá"
            : "Botón Menú (≡): menú";
    }
}

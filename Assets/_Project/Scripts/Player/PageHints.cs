using SpellSimulator.Interfaces;
using SpellSimulator.Learning;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Pista de primeras veces «cómo pasar de página» (hojear18b): sale unos segundos al agarrar un cuaderno o abrir el libro en la
    /// mano y se va; deja de salir cuando el jugador pasa una página (<see cref="Hints.Done"/>). Usa el sistema de pistas de hud-ui
    /// (<see cref="Hints"/>, tooltips-primeras18): en PC es un aviso de la HUD y en VR el cartel junto a la mano.
    /// </summary>
    public static class PageHints
    {
        public const string Topic = "hojear";
        public const float Seconds = 6f;

        // libros24: con las manos la hoja se agarra con el pellizco; con mandos, con el gatillo de arriba.
        public static string Text => !PlatformDetector.IsVR ? GrimoireTexts.PageHintPc
            : PlatformDetector.HandsActive ? GrimoireTexts.PageHintHands : GrimoireTexts.PageHintVr;

        /// <summary>Una vez por agarre o apertura, no por cuadro. <paramref name="hand"/>: la que sostiene (el cartel sale al lado).</summary>
        public static bool Show(HandType hand) => Hints.Show(Topic, Text, Seconds, hand);

        /// <summary>El jugador paso una página (con el stick, las teclas, el gesto o una pestaña).</summary>
        public static void Done() => Hints.Done(Topic);
    }
}

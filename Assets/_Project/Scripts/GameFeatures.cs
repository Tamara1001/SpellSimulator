namespace SpellSimulator
{
    /// <summary>
    /// Interruptores de modos del juego para la entrega. Apagar un modo lo saca del menu y cierra sus entradas; el codigo queda.
    /// Son propiedades (no const) para que el compilador no marque como inalcanzable el codigo que protegen.
    /// </summary>
    public static class GameFeatures
    {
        /// <summary>
        /// Modo Duelo (sin terminar, 2026-12-07): apagado, el boton «Modo Duelo» no aparece, <c>MainMenu.OpenDuel</c> no hace nada y
        /// una sala creada desde el menu nunca es un duelo. Los bots del harness (<c>HarnessBots</c>) lo siguen probando directo.
        /// </summary>
        public static bool DuelEnabled => false;
    }
}

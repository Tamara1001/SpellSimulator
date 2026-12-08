namespace SpellSimulator.Player
{
    /// <summary>
    /// [PC] Lienzos y libretas en la mano (matriz de agarre punto 5, decision de Tamara 2026-12-07). Antes flotaban delante de la
    /// cara (los arrastraba el movedor) y Tab los fijaba a la pantalla de una vez. Ahora se sostienen EN LA MANO libre, como en
    /// VR, y solo mientras se mantiene Tab pasan a la posicion de dibujo delante de la cara; al soltar Tab vuelven a la mano.
    /// Los lienzos grandes de atril siguen a distancia. Logica pura: la usan el interactor y los tests EditMode.
    /// </summary>
    public static class PcHeldMath
    {
        public enum FocusChange { None, Enter, Exit }

        /// <summary>True si lo agarrado va en la mano (hojas y libretas); false si se arrastra a distancia (lienzos de atril, cajas).</summary>
        public static bool InHand(bool isCanvas, bool prefersRemote) => isCanvas && !prefersRemote;

        /// <summary>Tab mantenida = posicion de dibujo; suelta = de vuelta en la mano.</summary>
        public static FocusChange Evaluate(bool tabHeld, bool focused) =>
            tabHeld == focused ? FocusChange.None : (tabHeld ? FocusChange.Enter : FocusChange.Exit);
    }
}

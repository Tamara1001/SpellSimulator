namespace SpellSimulator.Player
{
    /// <summary>Lo que importa de la mano y de lo apuntado para decidir qué pistas tienen sentido (<see cref="HoverHintMath"/>).</summary>
    public struct HoverHintContext
    {
        /// <summary>En la mano principal hay algo que marca un lienzo: pluma, goma, trapo o sello.</summary>
        public bool MarkingTool;
        /// <summary>Lo apuntado es un lienzo (hoja, caballete, página del grimorio).</summary>
        public bool OnCanvas;
        /// <summary>PC con algo en la mano secundaria (agarrado o arrastrado): E lo suelta, no agarra ni aprieta lo apuntado.</summary>
        public bool ReleasesWithE;
        /// <summary>En la mano principal hay una herramienta que usa tinta (la pluma): R recarga.</summary>
        public bool InkTool;
        /// <summary>Visor (informativo: las reglas ya no dependen de esto, ver <see cref="AimFromToolHand"/>).</summary>
        public bool Vr;
        /// <summary>Hay un trazo en curso (dibujar, borrar o limpiar): mientras dure, nada de agarrar (tooltips18).</summary>
        public bool Stroking;
        /// <summary>
        /// Lo apuntado lo apunta la mano de la herramienta: siempre en PC (la mira); en VR, si el rayo sale de la mano que la lleva (al
        /// dibujar a distancia con el Agarre el rayo pasa a esa mano). Con el rayo de la mano libre, agarrar la hoja sí tiene sentido.
        /// </summary>
        public bool AimFromToolHand;
    }

    /// <summary>
    /// Qué pistas de lo apuntado tienen sentido según lo que hay en la mano y la acción probable (pedido de Tamara del 2026-12-08: con un
    /// lápiz apuntando a un lienzo salía «E: Agarrar», cuando está claro que quiere dibujar). Lógica pura (test EditMode); el armado del
    /// texto sigue en <c>PlayerInteractor.Hints</c>.
    /// </summary>
    public static class HoverHintMath
    {
        /// <summary>Bits de la máscara de pistas de <c>PlayerInteractor</c>.</summary>
        public const int Grab = 1, FullView = 2, Reload = 4;

        /// <summary>
        /// Saca de la máscara lo que no corresponde:
        /// - «E: Agarrar» con un trazo en curso (PC y VR): se está dibujando (tooltips18).
        /// - «E: Agarrar» con algo que marca apuntando a un lienzo desde la mano que lo lleva (PC y VR): lo probable es dibujar. Queda
        ///   «Tab: Vista completa». Antes en VR no se filtraba y salía mientras se dibujaba a distancia con el Agarre (tooltips18).
        /// - «E: Agarrar» con algo en la mano secundaria (PC): esa E suelta lo que se lleva.
        /// - «R: Recargar tinta» sin una herramienta con tinta en la mano: R no haría nada.
        /// </summary>
        public static int FilterMask(int mask, in HoverHintContext c)
        {
            if (c.ReleasesWithE) mask &= ~Grab;
            if (c.Stroking) mask &= ~Grab;
            if (c.MarkingTool && c.OnCanvas && c.AimFromToolHand) mask &= ~Grab;
            if (!c.InkTool) mask &= ~Reload;
            return mask;
        }

        /// <summary>«E: Abrir» y demás de algo que se aprieta con E: no con algo en la mano secundaria en PC (esa E suelta).</summary>
        public static bool ShowPressHint(in HoverHintContext c) => !c.ReleasesWithE;

        /// <summary>
        /// Tintero apuntado. Portátil («E: Guardar tintero»): salvo que E suelte lo de la mano secundaria. Fijo («R: Recargar tinta»): solo
        /// con una herramienta con tinta en la mano.
        /// </summary>
        public static bool ShowInkwellHint(bool portable, in HoverHintContext c) => portable ? !c.ReleasesWithE : c.InkTool;
    }
}

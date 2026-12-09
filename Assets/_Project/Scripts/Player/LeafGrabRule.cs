namespace SpellSimulator.Player
{
    /// <summary>Lo que se lleva un apretón cerca de un libro o cuaderno abierto (libros24).</summary>
    public enum LeafGrabTarget { None, Book, Leaf }

    /// <summary>
    /// Qué agarra cada botón cerca de una hoja (libros24, pedido de Tamara: «sin querer siempre termino agarrando el libro»).
    /// El <b>Gatillo de abajo</b> (agarre) siempre es del libro: lo levanta del atril o lo toma; nunca agarra la hoja. El <b>Gatillo
    /// de arriba</b> (usar) agarra la hoja solo con la mano libre (sin herramienta: si no, dibuja) y sobre el borde libre de la
    /// hoja (<see cref="PageFlipMath.InGrabZone"/>); lejos del borde es el de siempre (botones, rayo). Con las manos rastreadas
    /// cerrar la mano es el agarre y el pellizco índice-pulgar hace de Gatillo de arriba (Docs/GAME_DESIGN.md). Sin escena: test
    /// EditMode en LeafGrabRuleTests.
    /// </summary>
    public static class LeafGrabRule
    {
        /// <summary>
        /// Destino de los botones apretados este cuadro. <paramref name="onEdge"/>: el punto de agarre de esa mano está sobre el borde
        /// de una hoja que se puede pasar. El Gatillo de abajo gana si se aprietan los dos.
        /// </summary>
        public static LeafGrabTarget Resolve(bool lowerDown, bool upperDown, bool handFree, bool onEdge)
        {
            if (lowerDown) return LeafGrabTarget.Book;
            if (upperDown && handFree && onEdge) return LeafGrabTarget.Leaf;
            return LeafGrabTarget.None;
        }

        /// <summary>
        /// Igual, midiendo la distancia al borde: <paramref name="outer"/> = metros desde el lomo hacia el borde libre, <paramref name="y"/>
        /// = altura desde el centro de la hoja y <paramref name="z"/> = metros delante o detrás del papel (la hoja en z = 0).
        /// </summary>
        public static LeafGrabTarget Resolve(bool lowerDown, bool upperDown, bool handFree, float outer, float y, float z, float edge, float halfHeight) =>
            Resolve(lowerDown, upperDown, handFree, PageFlipMath.InGrabZone(outer, y, z, edge, halfHeight));

        /// <summary>True si este apretón es de la hoja (lo consultan el libro en la mano, el atril y los cuadernos).</summary>
        public static bool TakesLeaf(bool upperDown, bool handFree, bool onEdge) =>
            Resolve(false, upperDown, handFree, onEdge) == LeafGrabTarget.Leaf;
    }
}

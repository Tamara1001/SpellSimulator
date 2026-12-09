namespace SpellSimulator.World
{
    /// <summary>
    /// opt-romper (auditoria de fisica, punto 3): cuanto se corre el fin de cada cuerpo cristalizado. Un cast que cristaliza 40 cajas con la misma
    /// duracion las hacia terminar en el mismo frame (40 cuerpos que vuelven a ser dinamicos y 40 rafagas de esquirlas). Con el corrimiento
    /// terminan en <see cref="Groups"/> tandas separadas <see cref="Step"/> s: una onda corta, de menos de medio segundo.
    /// </summary>
    public static class CrystalThawMath
    {
        /// <summary>Tandas distintas en las que terminan los cuerpos de un mismo cast.</summary>
        public const int Groups = 8;
        /// <summary>Segundos entre una tanda y la siguiente.</summary>
        public const float Step = 0.06f;

        /// <summary>Corrimiento (s) del fin del cuerpo numero <paramref name="order"/> (contador que crece con cada cuerpo cristalizado).</summary>
        public static float Stagger(int order)
        {
            int k = order % Groups;
            if (k < 0) k += Groups;
            return k * Step;
        }

        /// <summary>El corrimiento mas largo (s).</summary>
        public static float MaxStagger => (Groups - 1) * Step;
    }
}

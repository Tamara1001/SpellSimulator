namespace SpellSimulator.Reactions
{
    /// <summary>
    /// Qué cambia con la regla de sala «Mundo vivo» (optim27a; el valor lo da <c>Core.RoomRules.LivingWorld</c>, que decide el anfitrión).
    /// «Sí» es el mundo de siempre. «Calmo» saca lo que se mueve solo y más cuesta (CPU y red, sobre todo en salas grandes o en un Quest):
    /// <list type="bullet">
    /// <item>el fuego no salta de un objeto a otro (<c>MagicWorld.SpreadFire</c>);</item>
    /// <item>el fuego no pasa al pasto ni se corre por el pasto, y el pasto que arde no prende objetos (<c>GrassFire</c>). Un hechizo de
    /// fuego sigue quemando el pasto que toca;</item>
    /// <item>nada vuelve solo: ni las paredes, el suelo y los bloques (<c>Regrowth</c>), ni las copas y el carbón de los árboles
    /// (<c>FoliageBurn</c>). El botón de reinicio restaura todo igual.</item>
    /// </list>
    /// Lo que un hechizo hace directo (prender, mojar, congelar, empujar, romper) no cambia.
    /// </summary>
    public static class LivingWorldMath
    {
        /// <summary>¿Un objeto que arde calienta a sus vecinos?</summary>
        public static bool FireSpreadsBetweenObjects(bool living) => living;

        /// <summary>¿Hay contagio con el pasto (objeto → pasto, pasto → pasto, pasto → objeto)?</summary>
        public static bool FireSpreadsThroughGrass(bool living) => living;

        /// <summary>¿Lo roto o quemado vuelve solo? Hace falta la preferencia «Lo roto se rehace solo» y el mundo vivo.</summary>
        public static bool Regrows(bool regrowthPreference, bool living) => regrowthPreference && living;

        /// <summary>¿Las copas peladas y el carbón de los árboles se recuperan solos?</summary>
        public static bool FoliageRecovers(bool living) => living;
    }
}

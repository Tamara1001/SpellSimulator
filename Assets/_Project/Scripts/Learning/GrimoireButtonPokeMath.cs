using UnityEngine;

namespace SpellSimulator.Learning
{
    /// <summary>
    /// Toque de los botones del grimorio (ui25-vr C4). El botón mira hacia −Z local (su cara visible está en z = −grosor); los
    /// botones del laboratorio (<see cref="Lab.LabPokeMath"/>) miran hacia +Y. Esto pasa una yema del espacio del botón al del
    /// laboratorio para reusar su lógica de toque (entrar por la cara, histéresis, tiempo entre toques). Puro, con test EditMode.
    /// </summary>
    public static class GrimoireButtonPokeMath
    {
        /// <summary>
        /// Yema en el espacio local del botón → espacio de <see cref="Lab.LabPokeMath"/>: X igual, Y = cuánto sale de la cara (positivo
        /// delante), Z = alto del botón.
        /// </summary>
        public static Vector3 ToPokeSpace(Vector3 local, float depth) => new Vector3(local.x, -(local.z + depth), local.y);
    }
}

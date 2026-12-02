using UnityEngine;

namespace SpellSimulator.Player
{
    /// <summary>Parte de <see cref="PlayerInteractor"/>: accesos de solo lectura a las manos de VR para la ayuda de la mano (VrHandHelp).</summary>
    public partial class PlayerInteractor
    {
        /// <summary>[VR] Transform del controlador de esa mano (null si falta).</summary>
        public Transform VrHandTransform(bool right) => VrController(right);
        /// <summary>[VR] True si la herramienta equipada esta en la mano derecha.</summary>
        public bool VrMainIsRight => vrMainRight;
        /// <summary>[VR] True si lo agarrado (mano secundaria) esta en la mano derecha.</summary>
        public bool VrSecondaryIsRight => secondaryRight;
    }
}

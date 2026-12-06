using UnityEngine;

namespace SpellSimulator.Player
{
    public partial class PlayerInteractor
    {
        /// <summary>[PC] Que lleva cada mano visible: objeto agarrado, o arrastre a distancia (mano izquierda).</summary>
        internal void GetPcGripVisual(bool right, out GameObject item, out bool remote, out Transform dragged)
        {
            item = MainRight == right ? inventory.HeldMain : null;
            if (item == null && !right) item = inventory.HandSecondary;
            dragged = null;
            remote = false;
            if (item != null || right || !IsDragging) return;
            Rigidbody body = mover.HeldBody;
            dragged = body != null ? body.transform : null;
            remote = dragged != null;
        }
    }
}

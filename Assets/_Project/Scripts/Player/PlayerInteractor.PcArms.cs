using UnityEngine;

namespace SpellSimulator.Player
{
    public partial class PlayerInteractor
    {
        /// <summary>[PC] Punto de agarre de la mano libre (la que no es la principal): ahi van hojas y libretas.</summary>
        private Transform PcFreeHold => MainRight ? leftHoldPoint : rightHoldPoint;

        /// <summary>[PC] Que lleva cada mano visible: la principal, la herramienta; la libre, lo agarrado o el arrastre a distancia.</summary>
        internal void GetPcGripVisual(bool right, out GameObject item, out bool remote, out Transform dragged)
        {
            bool main = MainRight == right;
            item = main ? inventory.HeldMain : inventory.HandSecondary;
            dragged = null;
            remote = false;
            if (item != null || main || !IsDragging) return;
            Rigidbody body = mover.HeldBody;
            dragged = body != null ? body.transform : null;
            remote = dragged != null;
        }

        /// <summary>
        /// [PC] Tab mantenida con una hoja o libreta en la mano: pasa a la posicion de dibujo delante de la cara, y al soltar Tab
        /// vuelve a la mano (PcHeldMath). Devuelve true si se encargo de Tab (lo agarrado en la mano es enfocable).
        /// </summary>
        private bool HandleHeldFocus() => ApplyHeldFocus(inputReader.IsFocusHeld);

        /// <summary>[PC] Lo mismo que Tab mantenida (true) o suelta (false). Lo usa tambien el harness, sin teclado.</summary>
        internal bool ApplyHeldFocus(bool tabHeld)
        {
            if (PlatformDetector.IsVR) return false;
            GameObject held = inventory.Secondary; // en la mano o arrastrado (lienzos de atril)
            if (held == null || !held.TryGetComponent(out Interfaces.IFocusable focusable)) return false;
            switch (PcHeldMath.Evaluate(tabHeld, focusable.Focused))
            {
                case PcHeldMath.FocusChange.Enter:
                    focusable.SetFocus(cameraTransform, true);
                    break;
                case PcHeldMath.FocusChange.Exit:
                    focusable.SetFocus(cameraTransform, false);
                    if (held == inventory.HandSecondary) PlaceHeldInHandVr(held, held.transform.parent); // vuelve a la pose de la mano
                    break;
            }
            return true;
        }
    }
}

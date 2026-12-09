using UnityEngine;
using SpellSimulator.Interfaces;
using SpellSimulator.World;

namespace SpellSimulator.Player
{
    /// <summary>
    /// lienzos20 (prueba de Tamara): una hoja o libreta agarrada va en la mano (KI-176: se dibuja en el aire con ella en la mano),
    /// pero tiene que poder alejarse, rotarse y dejarse en un lugar concreto, como hacia antes el movedor (<see cref="ObjectMover"/>).
    /// PC: rueda hacia adelante o clic derecho (rotar con el mouse) la sacan de la mano y queda a distancia delante de la camara;
    /// desde ahi la rueda, el clic derecho y Shift + rueda son los del movedor. VR: el stick derecho hacia adelante la saca, tomada
    /// del punto donde la tenia la mano, y sigue al rayo de esa mano; el stick la acerca o aleja. Acercarla del todo la devuelve a la
    /// mano. A distancia se suelta y se deja flotando como cualquier cosa arrastrada (E / gatillo; mantener E o B: flota).
    /// Quien la sostiene (<see cref="Holdable"/>, lo que mira la red) no cambia en el pase: sigue siendo el jugador.
    /// </summary>
    public partial class PlayerInteractor
    {
        /// <summary>True si lo que lleva la mano secundaria es una hoja o libreta que puede salir a distancia (no un lienzo de atril).</summary>
        private bool HandCanvasCanReach(out Rigidbody body)
        {
            body = null;
            GameObject item = inventory.HandSecondary;
            if (item == null || mover == null || mover.IsHolding) return false;
            body = item.GetComponentInParent<Rigidbody>();
            return body != null && body.gameObject == item && body.TryGetComponent(out PhysicalCanvas _)
                   && !ObjectMover.PrefersRemote(body);
        }

        /// <summary>True si el movedor lleva una hoja que puede volver a la mano.</summary>
        private bool DraggedCanvasCanReturn(out Rigidbody body)
        {
            body = IsDragging ? mover.HeldBody : null;
            return body != null && body.TryGetComponent(out PhysicalCanvas _) && body.TryGetComponent(out IInteractable _)
                   && !ObjectMover.PrefersRemote(body);
        }

        /// <summary>La rueda es de la hoja: no es de una perilla, no se corre (Shift + rueda) y no hay vista completa.</summary>
        private bool CanvasWheelFree => !WheelOwnedByManipulable && !inputReader.IsRunning && !FocusMode.CanvasView;

        /// <summary>Una vez por cuadro, antes de la rueda: pasa la hoja de la mano a distancia o de vuelta a la mano.</summary>
        private void HandleCanvasReach()
        {
            if (inputReader.Gate != InputGate.Full || PlatformDetector.HandsActive) return;
            var book = Learning.Grimoire.Instance;
            if (book != null && book.IsOpen) return;
            bool vr = PlatformDetector.IsVR;
            float stickY = vr ? inputReader.VrStickRight.y : 0f;
            float scroll = vr ? 0f : inputReader.Scroll;
            bool wheelFree = CanvasWheelFree;

            if (HandCanvasCanReach(out Rigidbody inHand))
            {
                // PC: en la posicion de dibujo (Tab mantenida) se queda delante de la cara. VR: no mientras se hojea o se lee.
                if (inHand.TryGetComponent(out IFocusable focusable) && focusable.Focused) return;
                if (vr && (VrPageFlip.Busy || VrHeldBook.IsReading)) return;
                if (CanvasReachMath.GoOut(vr, stickY, scroll, wheelFree, !vr && inputReader.IsRotateHeld)) SendCanvasOut(inHand);
                return;
            }
            if (DraggedCanvasCanReturn(out Rigidbody dragged)
                && CanvasReachMath.GoBack(vr, stickY, scroll, wheelFree, mover.HoldDistance, mover.MinHoldDistance))
                ReturnCanvasToHand(dragged);
        }

        /// <summary>La hoja de la mano pasa al movedor: VR, tomada del punto donde estaba la mano; PC, a distancia delante de la camara.</summary>
        private void SendCanvasOut(Rigidbody body)
        {
            GameObject item = body.gameObject;
            bool vr = PlatformDetector.IsVR;
            bool right = secondaryRight;
            Transform hand = vr ? VrController(right) : null;
            Vector3 grabPoint = hand != null ? hand.position : body.position;
            HeldBodySafety.EndHold(item);
            inventory.ClearHandSecondary();
            if (vr) rayRight = right; // el movedor sigue al rayo de la mano que la tenia
            float distance = vr ? Vector3.Distance(VrPointerRay(right).origin, grabPoint) : CanvasReachMath.PcOutDistance;
            if (!mover.TryBegin(body, distance, vr && hand != null, grabPoint))
            {
                // No se pudo (sin camara): queda en la mano como estaba.
                inventory.SetHandSecondary(item);
                HeldBodySafety.BeginHold(item, transform);
                return;
            }
            secondaryGrabFrame = Time.frameCount;
            secondaryGrabTime = Time.unscaledTime;
            secondarySticky = false;
            if (vr) Haptics.Pulse(right ? HandType.Right : HandType.Left, 0.2f, 0.04f);
        }

        /// <summary>La hoja que se acerco del todo vuelve a la mano (la misma en VR; la libre en PC), sin soltarla ni caer.</summary>
        private void ReturnCanvasToHand(Rigidbody body)
        {
            GameObject item = body.gameObject;
            if (!item.TryGetComponent(out IInteractable interactable)) return;
            bool vr = PlatformDetector.IsVR;
            bool right = secondaryRight;
            if (mover.Transfer() != body) return;
            Transform holdHand;
            if (vr)
            {
                holdHand = VrController(right) != null ? VrController(right) : (right ? rightHoldPoint : leftHoldPoint);
                secondaryGrabFrame = Time.frameCount;
                secondaryGrabTime = Time.unscaledTime;
                secondarySticky = false;
                secondaryAnchored = false; // en la mano, como una tabla: la mano en el borde de abajo (PlaceSheetInHand)
            }
            else holdHand = PcFreeHold;
            inventory.SetHandSecondary(item);
            Holdable.Mark(item, LocalOwnerId);
            interactable.OnInteract(holdHand);
            PlaceHeldInHandVr(item, holdHand);
            HeldBodySafety.BeginHold(item, transform);
            if (vr) Haptics.Pulse(right ? HandType.Right : HandType.Left, 0.2f, 0.04f);
        }
    }
}

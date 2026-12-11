using UnityEngine;
using SpellSimulator.Interfaces;
using SpellSimulator.World;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Parte de <see cref="PlayerInteractor"/>: PEDIDOS de agarrar / soltar / arrojar (F0 de MULTIPLAYER_PLAN, 2.6) y los
    /// efectos de ESCENA de las manos (emparentar, activar/desactivar, fisica). La entrada llama a <see cref="TryGrab"/>,
    /// <see cref="Release"/> y <see cref="Throw"/>; hoy se ejecutan local e inmediatamente, en red el servidor los valida.
    /// El estado (que hay en cada slot/mano) lo guarda <see cref="PlayerInventory"/>; quien sostiene cada objeto, <see cref="Holdable"/>.
    /// </summary>
    public partial class PlayerInteractor
    {
        /// <summary>Id del jugador de este interactor (el local; 0 en solitario).</summary>
        private static int LocalOwnerId => Holdable.LocalOwnerId;

        /// <summary>Lo que arrastra el movedor (consulta para <see cref="PlayerInventory.Dragged"/>).</summary>
        private GameObject DraggedObject() => mover != null && mover.HeldBody != null ? mover.HeldBody.gameObject : null;

        // ---------------------------------------------------------------- pedidos

        /// <summary>
        /// Pedido de agarre: herramientas y estampas van a la barra (mano principal); lo demas se arrastra (o va a la mano
        /// secundaria en VR). Devuelve true si se agarro. En red el servidor validaria ademas el alcance (distance), que nadie lo
        /// tenga (<see cref="Holdable.IsHeld"/>) y que no este cristalizado; hoy no se rechaza nada de eso (el harness agarra de lejos).
        /// </summary>
        public bool TryGrab(GrabRequest request)
        {
            if (request.ownerId != LocalOwnerId || request.target == null) return false;
            // En red: lo que ya sostiene otro jugador se rechaza al instante; si no, el cuerpo queda listo para simularse aca.
            if (!Net.NetWorld.AllowLocalGrab(request.target)) return false;
            if (!request.target.TryGetComponent(out IInteractable interactable)) return false;
            if (interactable is PhysicalTool || interactable is Stamp) return PickUpToHotbar(interactable);
            return GrabSecondary(interactable, request.distance);
        }

        /// <summary>
        /// Pedido de soltar lo de la mano secundaria: lo arrastrado queda flotando si pin es true (o cae); lo agarrado en la mano
        /// (VR) se suelta y, con pin, se deja fijo en el aire si es <see cref="IPinnable"/>.
        /// </summary>
        public void Release(int ownerId, bool pin)
        {
            if (ownerId != LocalOwnerId) return;
            if (IsDragging)
            {
                Rigidbody dragged = mover.HeldBody;
                mover.End(pin);
                if (!pin) SlowFall.Begin(dragged, 0f);
                return;
            }
            GameObject hand = inventory.HandSecondary;
            if (hand == null) return;
            IPinnable pinnable = null;
            if (pin) hand.TryGetComponent(out pinnable);
            DropHandSecondary();
            if (!pin)
            {
                SlowFall.Begin(hand.GetComponentInParent<Rigidbody>(), 0f);
                return;
            }
            // Lo deja flotando el jugador: queda hasta que lo agarren o se reinicie el mundo (Tamara, 2026-12-07).
            if (pinnable is PhysicalCanvas sheet) sheet.PinUntimed();
            else if (pinnable != null) pinnable.Pin();
            else if (hand.GetComponentInParent<IRemoteGrabbable>() == null)
            {
                // Generico pegado a la mano (cajas chicas, pesas): queda fijo con su fisica de despues de soltarlo.
                Rigidbody rb = hand.GetComponentInParent<Rigidbody>();
                if (rb != null) PinnedBody.Pin(rb, rb.isKinematic, rb.useGravity);
            }
        }

        // ---------------------------------------------------------------- soltar: toque = cae, mantener = flota

        private enum ReleaseButton { Interact, Grip, VrRelease }

        // Se recuerda el objeto para no soltar otro si cambia de mano mientras se carga.
        private float releasePressAt = -1f;
        private ReleaseButton releaseButton;
        // VR: la mano se movio rapido con el boton apretado (envion de un tiro): ya no flota, al soltar se arroja.
        private bool releasePressMoved;
        private GameObject releaseTarget;

        /// <summary>Lo que sostiene la mano secundaria: arrastrado o agarrado en la mano (null si nada).</summary>
        private GameObject HeldSecondaryObject() => IsDragging ? mover.HeldBody.gameObject : inventory.HandSecondary;

        private void BeginReleasePress(bool vr)
        {
            BeginReleasePress(vr ? ReleaseButton.Grip : ReleaseButton.Interact);
        }

        private void BeginReleasePress(ReleaseButton button)
        {
            releaseTarget = HeldSecondaryObject();
            if (button == ReleaseButton.VrRelease && (releaseTarget == null || vrMainRight))
                releaseTarget = inventory.HeldMain != null ? inventory.HeldMain : releaseTarget;
            if (releaseTarget == null) return;
            releasePressAt = Time.unscaledTime;
            releaseButton = button;
            releasePressMoved = false;
        }

        private void CancelReleasePress()
        {
            if (releasePressAt >= 0f && releaseTarget != null) FloatVisual.Detach(releaseTarget);
            releasePressAt = -1f;
            releaseTarget = null;
        }

        /// <summary>
        /// Una vez por cuadro: con el boton de soltar apretado, el anillo se va llenando; soltado antes de
        /// <see cref="Core.ReleaseHoldMath.HoldToFloatSeconds"/> lo suelta (cae), y al llegar lo deja flotando.
        /// </summary>
        private void HandleReleasePress()
        {
            if (PlatformDetector.IsVR && inputReader.VrReleasePressed)
            {
                CancelReleasePress();
                BeginReleasePress(ReleaseButton.VrRelease);
            }
            if (releasePressAt < 0f) return;
            bool direct = releaseButton == ReleaseButton.VrRelease;
            bool grip = releaseButton == ReleaseButton.Grip;
            GameObject target = HeldSecondaryObject();
            bool tool = direct && releaseTarget == inventory.HeldMain;
            if (tool) target = inventory.HeldMain;
            if (target == null || target != releaseTarget || (direct && inputReader.Gate != InputGate.Full))
            {
                CancelReleasePress();
                return;
            }
            bool held = harnessHeld >= 0 ? harnessHeld == 1
                : direct ? inputReader.VrReleaseHeld : grip ? VrGrabInput.Held(inputReader, secondaryRight) : inputReader.IsInteractHeld;
            float seconds = Time.unscaledTime - releasePressAt;
            if (grip && !releasePressMoved
                && Core.ReleaseHoldMath.IsThrowMotion(VrHandVelocity(secondaryRight).magnitude, vrThrowMinSpeed))
            {
                releasePressMoved = true;
                FloatVisual.Detach(target); // el anillo de flotar se apaga: esto es un tiro
            }
            switch (Core.ReleaseHoldMath.Evaluate(seconds, held, releasePressMoved))
            {
                case Core.ReleaseHoldMath.Outcome.Pending:
                    if (!releasePressMoved) FloatVisual.ShowCharge(target, Core.ReleaseHoldMath.Charge(seconds));
                    return;
                case Core.ReleaseHoldMath.Outcome.Float:
                    if (tool)
                    {
                        CancelReleasePress();
                        DropMain(false, Vector3.zero);
                        if (target.TryGetComponent(out Rigidbody rb))
                        {
                            PinnedBody.Pin(rb, rb.isKinematic, rb.useGravity);
                            FloatVisual.Attach(target);
                        }
                    }
                    else ReleaseFloatingHeld();
                    return;
                default:
                    CancelReleasePress();
                    // controles21: B solo deja flotando (mantenido). Un toque ya no suelta (con la mano principal izquierda, deshace).
                    if (direct) return;
                    if (tool) DropMain(false, Vector3.zero);
                    else if (grip) { secondarySticky = false; VrDropWithHandVelocity(); }
                    else
                    {
                        if (direct) secondarySticky = false;
                        Release(LocalOwnerId, false);
                    }
                    return;
            }
        }

        /// <summary>
        /// Deja flotando, quieto donde esta y con el efecto de flotando (<see cref="FloatVisual"/>), lo que sostiene la mano
        /// <paramref name="right"/> (en PC, lo que sostiene la mano secundaria). Para el gesto de manos «soltar un ave» (vr-manos)
        /// y el harness. Devuelve false si esa mano no sostiene nada.
        /// </summary>
        public bool ReleaseFloating(bool right)
        {
            if (PlatformDetector.IsVR && !VrHandHoldsOther(right)) return false;
            return ReleaseFloatingHeld();
        }

        // Harness: -1 = leer el boton real; 0/1 = soltado/apretado.
        private int harnessHeld = -1;

        /// <summary>
        /// [Harness] Simula el boton de soltar de PC apretado hace <paramref name="seconds"/> y todavia apretado o no: corre la misma
        /// decision que la E real (toque = cae, mantener = flota). Devuelve false si no habia nada sostenido.
        /// </summary>
        internal bool SimulateReleasePress(float seconds, bool stillHeld)
        {
            BeginReleasePress(false);
            if (releasePressAt < 0f) return false;
            releasePressAt -= seconds;
            harnessHeld = stillHeld ? 1 : 0;
            try { HandleReleasePress(); }
            finally { harnessHeld = -1; }
            return true;
        }

        private bool ReleaseFloatingHeld()
        {
            GameObject target = HeldSecondaryObject();
            if (target == null) return false;
            releasePressAt = -1f;
            releaseTarget = null;
            secondarySticky = false;
            Release(LocalOwnerId, true);
            FloatVisual.Attach(target);
            if (PlatformDetector.IsVR) Haptics.Pulse(secondaryRight ? HandType.Right : HandType.Left, 0.35f, 0.08f);
            return true;
        }

        /// <summary>Suelta lo que sostiene el jugador si es ese objeto (el servidor lo rechazo o se lo dio a otro). Sin avisar a nadie.</summary>
        public void ForceRelease(GameObject go)
        {
            if (go == null) return;
            if (IsDragging && mover.HeldBody != null && mover.HeldBody.gameObject == go) { mover.End(false); return; }
            if (inventory.HeldMain == go) { DropMain(false, Vector3.zero); return; }
            if (inventory.HandSecondary == go) { DropHandSecondary(); return; }
            // mpbarrido25: guardado en la barra o el cinturón (inactivo): sale del slot; la pose y si está activo los manda el anfitrión.
            inventory.RemoveStowed(go);
        }

        /// <summary>Pedido de arrojar con esa velocidad: lo arrastrado, si no lo de la mano secundaria (VR), si no lo de la principal.</summary>
        public void Throw(int ownerId, Vector3 velocity) => Throw(ownerId, velocity, Vector3.zero);

        /// <summary>Como <see cref="Throw(int, Vector3)"/>, con velocidad angular (rad/s, mundo) heredada de la mano (VR).</summary>
        public void Throw(int ownerId, Vector3 velocity, Vector3 angular)
        {
            if (ownerId != LocalOwnerId) return;
            if (IsDragging)
            {
                Rigidbody thrown = mover.HeldBody;
                mover.End(false);
                LaunchBody(thrown, velocity, angular);
                return;
            }
            GameObject hand = inventory.HandSecondary;
            if (hand != null)
            {
                DropHandSecondary();
                if (hand.TryGetComponent(out IThrowable t)) t.Throw(velocity);
                Rigidbody handBody = hand.GetComponentInParent<Rigidbody>();
                LaunchBody(handBody, velocity, angular);
                return;
            }
            DropMain(true, velocity);
        }

        /// <summary>
        /// Deja el cuerpo listo y lo lanza: sin kinematico residual (fijado en el aire / agarre), despierto y con la velocidad dada.
        /// </summary>
        private static void LaunchBody(Rigidbody rb, Vector3 velocity, Vector3 angular)
        {
            if (rb == null) return;
            PinnedBody.Unpin(rb);
            if (rb.isKinematic) return; // cinematico propio del objeto (grimorio, lienzo): no se simula
            rb.WakeUp();
            rb.linearVelocity = velocity;
            if (angular != Vector3.zero) rb.angularVelocity = angular;
            SlowFall.Begin(rb, velocity.magnitude); // soltado sin envion: herramientas y lienzos caen lento (controles21)
        }

        /// <summary>Velocidad con que sale lo de la mano principal (Q): hacia la mira, un poco arriba, mas la del jugador.</summary>
        private Vector3 MainThrowVelocity()
        {
            if (inventory.HeldMain == null) return Vector3.zero;
            Vector3 aim = PlatformDetector.IsVR ? VrMainAim() : cameraTransform.forward;
            return aim * throwSpeed + Vector3.up * 1.2f + (body != null ? body.linearVelocity : Vector3.zero);
        }

        // ---------------------------------------------------------------- mano principal (efectos de escena)

        /// <summary>Herramientas y estampas: al primer slot libre de la barra (o reemplazan a la equipada) y quedan en la mano.</summary>
        private bool PickUpToHotbar(IInteractable interactable)
        {
            if (!(interactable is MonoBehaviour mb)) return false;
            if (PlatformDetector.IsVR) ChooseMainHandForPickup();
            int slot = inventory.FindPickupSlot();
            // Barra llena: se suelta lo del slot activo (sacandolo antes si estaba guardado).
            if (inventory.HotbarItem(slot) != null) { SelectSlotInternal(slot); DropMain(false, Vector3.zero); }

            StowMain();
            GameObject item = mb.gameObject;
            if (item.TryGetComponent(out Rigidbody rb)) PinnedBody.Unpin(rb);
            FloatVisual.Detach(item);
            item.TryGetComponent(out mainUsable);
            inventory.Equip(slot, item);
            Holdable.Mark(item, LocalOwnerId);
            interactable.OnInteract(MainHold);
            currentHovered = null;
            return true;
        }

        private void SelectSlotInternal(int index)
        {
            if (!inventory.CanSelect(index)) return;
            StowMain();
            GameObject next = inventory.HotbarItem(index);
            if (next != null)
            {
                if (PlatformDetector.IsVR) AttachToMain(next);
                next.SetActive(true);
                next.TryGetComponent(out mainUsable);
            }
            inventory.Select(index);
        }

        /// <summary>Esconde lo que hay en la mano principal (sigue en su slot y sigue siendo del jugador).</summary>
        private void StowMain()
        {
            GameObject main = inventory.HeldMain;
            if (main == null) return;
            if (mainUsable != null && wasUsingTool) mainUsable.OnUseEnd();
            main.SetActive(false);
            inventory.Stow();
            mainUsable = null;
            wasUsingTool = false;
        }

        /// <summary>Deja las manos vacias (arrastre, agarre y herramienta equipada). Lo usa el inicio de partida: nadie empieza con algo en la mano.</summary>
        public void ClearHands()
        {
            if (IsDragging) mover.End(false);
            if (inventory.HandSecondary != null) DropHandSecondary();
            for (int i = 0; i < SlotCount; i++)
            {
                if (inventory.HotbarItem(i) == null) continue;
                SelectSlotInternal(i);
                DropMain(false, Vector3.zero);
            }
            StowMain();
        }

        /// <summary>Suelta lo de la mano principal y libera su slot. Con arrojar = true sale con esa velocidad.</summary>
        private void DropMain(bool throwIt, Vector3 velocity)
        {
            GameObject obj = inventory.HeldMain;
            if (obj == null) return;
            if (mainUsable != null && wasUsingTool) mainUsable.OnUseEnd();
            if (obj.TryGetComponent(out IInteractable interactable)) interactable.OnDrop();
            // Lo soltado prende su collider adentro de la capsula: sin choque con el jugador hasta separarse (no sale disparado).
            HeldBodySafety.ReleaseGrace(obj, transform);
            if (throwIt)
            {
                if (obj.TryGetComponent(out IThrowable throwable)) throwable.Throw(velocity);
                else if (obj.TryGetComponent(out Rigidbody rb) && !rb.isKinematic) rb.linearVelocity = velocity;
            }
            mainUsable = null;
            wasUsingTool = false;
            Holdable.Mark(obj, Holdable.NoOwner);
            inventory.RemoveMain();
            if (obj.TryGetComponent(out PhysicalTool _)) lastDroppedTool = obj;
            if (obj.TryGetComponent(out Rigidbody dropped)) SlowFall.Begin(dropped, throwIt ? velocity.magnitude : 0f);
        }

        private bool lastMainRight = true;

        /// <summary>Si cambia la mano principal en las opciones, lo equipado pasa a la otra mano.</summary>
        private void FollowMainHandSetting()
        {
            bool right = MainRight;
            if (right == lastMainRight) return;
            lastMainRight = right;
            GameObject main = inventory.HeldMain;
            if (main != null)
            {
                if (main.TryGetComponent(out PhysicalTool tool)) tool.PlaceInHand(MainHold); // pose de escritura (KI-163)
                else
                {
                    main.transform.SetParent(MainHold, false);
                    main.transform.localPosition = Vector3.zero;
                }
            }
        }

        // ---------------------------------------------------------------- mano secundaria (efectos de escena)

        /// <summary>
        /// [VR mandos] Como se pidio el agarre de este cuadro (controles21): <see cref="GrabKind.Near"/> = la mano al lado del objeto
        /// (queda pegado con su pose), <see cref="GrabKind.Far"/> = con el rayo (se sostiene a distancia y al soltar se arroja).
        /// <see cref="GrabKind.Default"/>: manos rastreadas, PC, bots y harness (lo de siempre). Lo fija HandleInteraction.
        /// </summary>
        private enum GrabKind { Default, Near, Far }
        private GrabKind pendingGrab;

        /// <summary>Todo lo demas (lienzos, cajas, pesas, el grimorio): se arrastra con fisica (en VR va a la mano izquierda).</summary>
        private bool GrabSecondary(IInteractable interactable, float distance)
        {
            if (!(interactable is MonoBehaviour mb)) return false;
            if (interactable is Movable movable && !movable.CanLift) return false;
            // VR: una sola cosa agarrada a la vez (hay que soltar el grip de la otra primero).
            if (PlatformDetector.IsVR && (inventory.HandSecondary != null || IsDragging)) return false;

            // VR: lo grande (cajas, rocas) y el grimorio no se pegan a la mano (marea): se sostienen a distancia, como en PC.
            Rigidbody bodyOfItem = mb.GetComponentInParent<Rigidbody>();
            bool remote = PlatformDetector.IsVR && mover != null && ObjectMover.PrefersRemote(bodyOfItem);
            // controles21: de lejos todo se sostiene con el rayo (tambien hojas y cuadernos: acercados del todo vuelven a la mano, lienzos20).
            bool near = pendingGrab == GrabKind.Near;
            if (pendingGrab == GrabKind.Far && mover != null && bodyOfItem != null) remote = true;
            // PC: hojas y libretas van en la mano libre (Tab mantenida = posicion de dibujo); lo demas se arrastra (PcHeldMath).
            bool pcHand = !PlatformDetector.IsVR && bodyOfItem != null
                          && PcHeldMath.InHand(bodyOfItem.TryGetComponent(out PhysicalCanvas _), ObjectMover.PrefersRemote(bodyOfItem));
            // VR: el punto que toco el rayo es el ancla del agarre (se lee antes de que OnInteract lo mueva a la mano).
            bool hasPoint = TryGrabPoint(bodyOfItem != null ? bodyOfItem.transform : mb.transform, out Vector3 grabPoint);
            if ((PlatformDetector.IsVR && !remote) || pcHand || mover == null)
            {
                // VR: se lleva en la mano que la agarro (o en la otra, si esa lleva la herramienta). PC: en la mano libre.
                GameObject item = mb.gameObject;
                // De cerca: la pose que tenia (offset natural respecto de la mano), sin enderezarlo ni llevarlo a la pose de tabla.
                Vector3 keepPosition = item.transform.position;
                Quaternion keepRotation = item.transform.rotation;
                Transform holdHand = PlatformDetector.IsVR ? ChooseSecondaryHand() : PcFreeHold;
                secondaryAnchored = PlatformDetector.IsVR && hasPoint;
                if (secondaryAnchored) secondaryAnchorLocal = item.transform.InverseTransformPoint(grabPoint);
                inventory.SetHandSecondary(item);
                Holdable.Mark(item, LocalOwnerId);
                interactable.OnInteract(holdHand);
                if (PlatformDetector.IsVR || pcHand)
                {
                    if (near && item.transform.parent == holdHand) item.transform.SetPositionAndRotation(keepPosition, keepRotation);
                    else PlaceHeldInHandVr(item, holdHand);
                    // KI-176: en la mano no choca con nada (ni con el jugador ni con lo que toca), y al soltarlo tampoco con el cuerpo.
                    HeldBodySafety.BeginHold(item, transform);
                }
                currentHovered = null;
                return true;
            }
            var rb = bodyOfItem;
            if (rb == null) return false;
            if (remote)
            {
                // El grip de esta mano lo suelta (HandleVrRelease): mismo seguimiento que lo agarrado en la mano.
                secondaryRight = rayRight;
                secondaryGrabFrame = Time.frameCount;
                secondaryGrabTime = Time.unscaledTime;
                secondarySticky = false;
            }
            // De cerca, lo grande (lienzos de atril, cajas) sigue al mando con la pose que tenia, por fisica (controles21).
            if (near && remote && !ObjectMover.IsSwing(rb))   // colgantes30: lo que cuelga de una joint no sigue al mando con su pose
            {
                Transform nearHand = VrHandTransform(rayRight);
                if (nearHand != null) return mover.TryBeginNear(rb, nearHand);
            }
            // El movedor marca el Holdable del cuerpo (ObjectMover.Begin). VR: tomado del punto apuntado, a la distancia real (puede ser cerca).
            if (hasPoint && (PlatformDetector.IsVR || ObjectMover.IsSwing(rb))) return mover.TryBegin(rb, distance, true, grabPoint);
            return mover.TryBegin(rb, Mathf.Max(distance, 0.9f));
        }

        // [VR] Ancla de lo agarrado en la mano: punto apuntado, en el espacio local del objeto (PlaceHeldInHandVr).
        private bool secondaryAnchored;
        private Vector3 secondaryAnchorLocal;

        /// <summary>
        /// [VR] Punto donde el rayo toco <paramref name="target"/> en este agarre (false si el ultimo golpe del rayo no es de ese
        /// objeto: agarres sin rayo, como los de los bots o el harness).
        /// </summary>
        private bool TryGrabPoint(Transform target, out Vector3 point)
        {
            point = hoverHit.point;
            Collider c = hoverHit.collider;
            // colgantes30: en PC tambien para lo que cuelga de una joint (se lo agarra de donde se lo toca).
            if (c == null || target == null || !c.transform.IsChildOf(target)) return false;
            return PlatformDetector.IsVR || ObjectMover.IsSwing(target.GetComponentInParent<Rigidbody>());
        }

        private void DropHandSecondary()
        {
            GameObject hand = inventory.HandSecondary;
            HeldBodySafety.EndHold(hand); // antes de OnDrop: el objeto aplica despues sus propios triggers
            if (hand != null && hand.TryGetComponent(out IInteractable interactable)) interactable.OnDrop();
            if (hand != null) Holdable.Mark(hand, Holdable.NoOwner);
            inventory.ClearHandSecondary();
        }
    }
}

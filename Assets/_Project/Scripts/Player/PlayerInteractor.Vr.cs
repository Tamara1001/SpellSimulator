using UnityEngine;
using SpellSimulator.Interfaces;

namespace SpellSimulator.Player
{
    /// <summary>
    /// Parte de <see cref="PlayerInteractor"/>: manos de VR (Quest / Touch). Cada mano agarra con su grip y se queda con lo agarrado
    /// mientras lo aprieta; al soltar, la velocidad de la mano decide: rapida = lo arroja, si no cae (dejarlo flotando es a
    /// proposito: mantener el boton de soltar, ver HandleReleasePress). La mano del rayo es la ultima que apreto grip o gatillo (por defecto la principal). Las herramientas
    /// y estampas van a la mano que las agarro (esa pasa a ser la principal); lo demas, a la mano que agarro (o a la otra si esa
    /// ya lleva la herramienta). En PC nada de esto corre.
    /// </summary>
    public partial class PlayerInteractor
    {
        // Valores fijos (no serializados): el prefab ya guarda los viejos y los pisaria.
        private const float VrThrowMinSpeed = 1f;
        private const float VrThrowScale = 1.3f;
        /// <summary>Un agarre mas corto que esto queda «pegado» a la mano: se suelta con otro apretón de grip.</summary>
        private const float VrTapSeconds = 0.35f;
        private float vrThrowMinSpeed => VrThrowMinSpeed;
        private float vrThrowScale => VrThrowScale;

        private bool vrMainRight = true;
        private bool rayRight = true;
        private bool secondaryRight;
        private int secondaryGrabFrame = -1;
        private float secondaryGrabTime;
        private bool secondarySticky;
        private GameObject vrTriggerTool, vrTriggerOther;
        private bool vrToolTriggerRight, vrOtherTriggerRight;

        /// <summary>[VR] El boton de agarrar de esa mano se apreto este cuadro (gatillo con mandos; ver VrGrabInput).</summary>
        private bool VrTriggerPressed(bool right) => VrGrabInput.Down(inputReader, right);

        private bool VrTriggerHolding(bool right) =>
            (vrTriggerTool != null && vrToolTriggerRight == right) || (vrTriggerOther != null && vrOtherTriggerRight == right);

        /// <summary>Cuadro en que la herramienta llego a la mano: ese apreton de grip no la suelta.</summary>
        private int toolGrabFrame = -1;
        /// <summary>La ultima herramienta soltada en el mundo (para <see cref="RecallLostTool"/>).</summary>
        private GameObject lastDroppedTool;

        /// <summary>
        /// [VR mandos] controles22: con la herramienta en la mano, otro toque del grip de esa mano la suelta. Junto a la cintura el
        /// cinturon la guarda en su funda (lo reclama antes: VrBeltMath Stow); lejos cae al mundo con la velocidad de la mano y sale
        /// del slot. Con manos rastreadas no se toca (pellizco y puño, como antes).
        /// </summary>
        private void HandleVrToolRelease()
        {
            if (!PlatformDetector.IsVR || PlatformDetector.HandsActive || inputReader.Gate != InputGate.Full) return;
            if (inventory.HeldMain == null || toolGrabFrame == Time.frameCount) return;
            if (!VrGrabInput.Down(inputReader, vrMainRight) || BeltClaimsGrip) return;
            Vector3 v = VrHandVelocity(vrMainRight);
            Rigidbody rb = inventory.HeldMain.GetComponentInParent<Rigidbody>();
            Vector3 launch = Core.ThrowMath.Launch(v, vrThrowScale, rb != null ? rb.mass : 0f);
            if (body != null) launch += body.linearVelocity;
            DropMain(true, launch);
            Haptics.Pulse(vrMainRight ? HandType.Right : HandType.Left, 0.3f, 0.04f);
        }

        /// <summary>
        /// Trae la ultima herramienta soltada (si nadie la tiene) de vuelta a su funda. Para un boton del reloj o del cinturon
        /// (controles22, opcional). False si no hay ninguna perdida.
        /// </summary>
        public bool RecallLostTool()
        {
            GameObject tool = lastDroppedTool;
            if (tool == null || !tool.activeInHierarchy || InHotbar(tool)) { lastDroppedTool = null; return false; }
            GameObject keep = inventory.HeldMain;
            // TryGrab elige la mano del rayo como principal (ChooseMainHandForPickup): al terminar se devuelve la que era.
            bool mainRight = vrMainRight;
            if (!TryGrab(new GrabRequest(LocalOwnerId, tool, 0f))) return false;
            lastDroppedTool = null;
            StowMainToSlot();
            if (PlatformDetector.IsVR) SetVrMainHand(mainRight);
            if (keep != null) for (int i = 0; i < SlotCount; i++) if (inventory.HotbarItem(i) == keep) { SelectSlotInternal(i); break; }
            return true;
        }

        private bool InHotbar(GameObject item)
        {
            for (int i = 0; i < SlotCount; i++) if (inventory.HotbarItem(i) == item) return true;
            return false;
        }

        private void FollowVrTriggerGrab()
        {
            // Se compara la identidad antes de soltar por si hubo un cambio de inventario, de dueño o de objeto en red.
            if (vrTriggerTool != inventory.HeldMain) vrTriggerTool = null;
            if (vrTriggerOther != HeldSecondaryObject()) vrTriggerOther = null;
            if (inputReader.Gate != InputGate.Full) return;

            if (vrTriggerTool != null && (PlatformDetector.HandsActive || !VrGrabInput.Held(inputReader, vrToolTriggerRight)))
            {
                // La herramienta vuelve al cinturon (Tamara).
                vrTriggerTool = null;
                StowMain();
                inventory.RaiseChanged(); // el cinturon y la muneca se enteran (si no, la ranura quedaba dorada y sin icono: vr-cinturon)
            }
            if (vrTriggerOther != null && (PlatformDetector.HandsActive || !VrGrabInput.Held(inputReader, vrOtherTriggerRight)))
            {
                // Soltar el gatillo suelta con la velocidad de la mano: quieta cae, con envion se arroja (agarre-vr4). Antes se
                // soltaba quieto y lo que se iba a tirar caia a los pies (agarre17).
                vrTriggerOther = null;
                secondarySticky = false;
                if (secondaryRight == vrOtherTriggerRight) VrDropWithHandVelocity();
                else Release(LocalOwnerId, false);
            }
        }
        // Historial de pose de cada mano: al soltar, la velocidad sale de las ultimas muestras (HandMotion), no de un cuadro.
        private readonly Core.HandMotion vrMotionL = new Core.HandMotion(), vrMotionR = new Core.HandMotion();
        private LineRenderer vrPointerLineL;

        private Transform VrController(bool right) => right ? vrRightController : vrLeftController;
        /// <summary>[VR] Transform del mando (o del mando virtual de la mano rastreada) de ese lado (manos21: para agarrar carteles).</summary>
        internal Transform VrControllerTransform(bool right) => VrController(right);
        /// <summary>Controlador del que sale el rayo (null sin VR o sin referencias).</summary>
        private Transform VrRayController => PlatformDetector.IsVR ? VrController(rayRight) : null;
        /// <summary>True si la mano principal es la derecha (en VR la que agarro la herramienta; en PC la opcion del jugador).</summary>
        private bool MainRight => PlatformDetector.IsVR ? vrMainRight : PlayerSettings.MainHandRight;

        /// <summary>Clic del puntero: el gatillo de la mano principal, o el de la otra mano si es la del rayo (botones, perillas).</summary>
        private bool PointerHeld => !PlatformDetector.IsVR ? inputReader.IsUsingTool
            : !VrTriggerHolding(rayRight) && (inputReader.VrTrigger(rayRight) > 0.1f
                || (PlatformDetector.HandsActive && rayRight == vrMainRight && inputReader.IsUsingTool));

        /// <summary>[VR] True si esa mano lleva algo (la herramienta equipada o lo agarrado). La usa el visual de la mano para esconderse.</summary>
        public bool IsHandOccupied(bool right) =>
            (inventory.HeldMain != null && vrMainRight == right) || (inventory.HandSecondary != null && secondaryRight == right);

        // El visual lee el estado del agarre, incluso cuando un toque corto lo deja pegado sin apretar el grip.
        internal void GetVrGripVisual(bool right, out GameObject item, out bool remote, out float grip) =>
            GetVrGripVisual(right, out item, out remote, out grip, out _);

        /// <summary>
        /// Con mandos y la mano vacía cada gatillo cierra sus dedos de forma analógica (controles21; en puno19 el gatillo cerraba toda la
        /// mano): <paramref name="grip"/> (gatillo inferior) cierra pulgar, mayor, anular y meñique; <paramref name="index"/> (gatillo
        /// del índice), el índice. Con algo en la mano mandan los dedos sobre el objeto (VrGripPose). El grip va sin compuerta: con el
        /// menú abierto la mano también se cierra (tanda 17).
        /// </summary>
        internal void GetVrGripVisual(bool right, out GameObject item, out bool remote, out float grip, out float index)
        {
            bool tracked = PlatformDetector.HandsActive;
            if (VrTriggerHolding(right) || (inputReader.VrGripRaw(right) && tracked)) grip = 1f;
            else grip = tracked ? 0f : GrabTriggerMath.FistCurl(inputReader.VrGripValue(right));
            index = tracked ? grip : GrabTriggerMath.FistCurl(inputReader.VrTrigger(right));
            remote = IsDragging && secondaryRight == right;
            item = vrMainRight == right ? inventory.HeldMain : null;
            if (item == null && secondaryRight == right) item = inventory.HandSecondary;
            if (item != null) remote = false;
        }

        /// <summary>[VR] True si lo agarrado en la mano tiene paginas (el golpe del stick las pasa en vez de girar).</summary>
        public bool HoldsPageable
        {
            get
            {
                GameObject hand = inventory.HandSecondary;
                return hand != null && hand.GetComponentInParent<IPageable>() != null;
            }
        }

        /// <summary>[VR] Grados que el rayo de apuntado se desvia del eje del controlador (las herramientas apuntan igual).</summary>
        public static float VrRayPitch { get; private set; } = 90f;

        private void InitVr()
        {
            VrRayPitch = vrRayPitchOffset;
            vrAim = new VrAimPose();
            vrAim.Enable();
            SetVrMainHand(PlayerSettings.MainHandRight);
            rayRight = vrMainRight;
            if (vrLeftController != null) vrPointerLineL = CreatePointer(vrLeftController.gameObject);
            if (vrPointerLineL != null) vrPointerLineL.enabled = false; // lo prende el primer hover (ambos rayos visibles)
            VrArmsRig.Mount(this, vrLeftController, vrRightController);
            // KI-193: el cuerpo y las manos no empujan lienzos ni atriles (hay que poder pegar la pluma al lienzo para dibujar).
            gameObject.AddComponent<PlayerPassThrough>();
            // La interfaz de PC (HUD y menu) no se ve en el visor: se dibuja en un panel flotante (clic del stick derecho = menu).
            gameObject.AddComponent<VrUiPanel>().Init(this, inputReader);
            // Cartel con todos los controles de VR (al empezar y manteniendo el clic del stick izquierdo).
            gameObject.AddComponent<VrControlsPanel>().Init(inputReader);
            // Inventario en el cuerpo (reemplaza la barra flotante de la HUD en VR): cinturon con ranuras y barra en la muñeca izquierda.
            vrBelt = gameObject.AddComponent<VrInventoryBelt>();
            vrBelt.Init(this, inputReader, inkSupply);
            gameObject.AddComponent<VrWristHotbar>().Init(this, inputReader, inkSupply);
            // Y en la derecha, acciones (munecas21): mismo gesto de mirar el reloj, un menú por vez.
            gameObject.AddComponent<VrWristActions>().Init(this, inputReader);
            // Sin mandos: manos rastreadas (se activa solo al dejar los mandos).
            vrHands = gameObject.AddComponent<VrHandInput>();
            vrHands.Init(this, inputReader, vrLeftController, vrRightController);
            // Hojear un cuaderno sostenido con la otra mano: agarrar el borde de la hoja y arrastrarla (hojear18).
            gameObject.AddComponent<VrPageFlip>().Init(this, inputReader);
        }

        private VrHandInput vrHands;
        // [VR mandos] Pose de apuntado de OpenXR de cada mando: de ahi sale el rayo de la mano libre (agarre17).
        private VrAimPose vrAim;

        /// <summary>[VR manos] True si un agarre de esa mano le tocaria al cinturon.</summary>
        internal bool VrBeltCanGrab(bool right) => vrBelt != null && vrBelt.CanGrab(right);

        /// <summary>[VR manos] La yema toca un frasco de tinta del cinturon: gasta un uso y devuelve la clase.</summary>
        internal bool VrBeltDipFinger(bool right, Vector3 tip, out Core.InkKind kind)
        {
            kind = default;
            return vrBelt != null && vrBelt.TryDipFinger(right, tip, out kind);
        }

        /// <summary>[VR manos] Yema del indice de esa mano.</summary>
        internal Vector3 VrIndexTip(bool right) => vrHands != null ? vrHands.Get(right).IndexTip : Vector3.zero;

        /// <summary>[VR manos] Pellizco indice-pulgar de esa mano, crudo (sin importar para que lo usa VrHandInput): hojear18.</summary>
        internal bool VrIndexPinching(bool right) => vrHands != null && vrHands.Get(right).Tracked && vrHands.Get(right).Gesture.IndexPinch;

        /// <summary>
        /// [VR] Punto con que esa mano agarra una hoja (hojear18): con las manos, la pinza entre el pulgar y el indice; con mandos, el
        /// frente del mando (donde queda el indice sobre el gatillo).
        /// </summary>
        internal Vector3 VrGrabPoint(bool right)
        {
            if (PlatformDetector.HandsActive && vrHands != null && vrHands.Get(right).Tracked) return vrHands.Get(right).PinchPoint;
            Transform hand = VrHandTransform(right);
            return hand != null ? hand.position + hand.forward * 0.07f : new Vector3(0f, -1000f, 0f);
        }

        /// <summary>[VR] Cuaderno (algo con paginas) que sostiene la mano secundaria y en que mano esta; null si no hay (hojear18).</summary>
        internal GameObject VrHeldPageable(out bool right)
        {
            right = secondaryRight;
            GameObject hand = inventory.HandSecondary;
            if (hand == null || IsDragging) return null;
            var pages = hand.GetComponentInParent<IPageable>() as Component;
            return pages != null ? pages.gameObject : null;
        }

        /// <summary>
        /// True si el rayo llega a <paramref name="distance"/> m sin chocar antes con otra cosa (lo de <paramref name="target"/> no
        /// cuenta). Lo usan las pestañas de los cuadernos, que no tienen collider (hojear18b).
        /// </summary>
        internal bool RayClearTo(Ray ray, float distance, Transform target)
        {
            if (!PickHit(ray.origin, ray.direction, out RaycastHit hit)) return true;
            return hit.distance >= distance - 0.01f || hit.collider.transform.IsChildOf(target);
        }

        /// <summary>
        /// [VR] True si esa mano puede agarrar una hoja: no sostiene nada con el gatillo ni con la mano secundaria. libros24: con
        /// mandos la hoja se agarra con el Gatillo de arriba, que es el de dibujar, así que la mano con la herramienta tampoco está
        /// libre (su gatillo dibuja aunque esté sobre el borde). Con las manos rastreadas sigue como antes.
        /// </summary>
        internal bool VrHandFreeForPage(bool right) =>
            !VrTriggerHolding(right) && !(inventory.HandSecondary != null && secondaryRight == right) && !(IsDragging && secondaryRight == right)
            && (PlatformDetector.HandsActive || !(inventory.HeldMain != null && vrMainRight == right));

        /// <summary>[VR manos] Gasta un cartucho de esa clase y carga con el el indice de esa mano.</summary>
        internal void VrLoadFinger(bool right, Core.InkKind kind)
        {
            if (vrHands == null || inkSupply == null) return;
            if (inkSupply.Cartridges.SetActive(kind) && inkSupply.Cartridges.TryUse(out Core.InkKind used)) vrHands.FingerInk.Load(right, used);
        }

        private VrInventoryBelt vrBelt;

        /// <summary>[VR] True si el Agarre de este cuadro es del cinturon (sacar o guardar algo): el interactor no agarra con el.</summary>
        private bool BeltClaimsGrip => PlatformDetector.IsVR && vrBelt != null && vrBelt.ClaimsGrip();

        /// <summary>[VR] Esa mano sostiene algo que no es la herramienta (agarrado en la mano o a distancia).</summary>
        public bool VrHandHoldsOther(bool right) => (inventory.HandSecondary != null || IsDragging) && secondaryRight == right;

        /// <summary>Slot de lo que esta en la mano principal (-1 si la mano esta vacia).</summary>
        public int HeldSlot => inventory.HeldMain != null ? inventory.ActiveSlot : -1;

        /// <summary>
        /// [VR] Saca el objeto del slot y lo pone en esa mano (que pasa a ser la principal). Lo que tenia la mano principal vuelve a
        /// su slot. En PC equivale a elegir el slot.
        /// </summary>
        public void EquipSlotInHand(int slot, bool right)
        {
            if (slot < 0 || slot >= SlotCount) return;
            if (!PlatformDetector.IsVR) { SelectHotbar(slot); return; }
            SetMainHandVr(right);
            if (inventory.HeldMain == null || inventory.ActiveSlot != slot) SelectSlotInternal(slot);
            // Sacada del cinturon con el grip: queda en la mano (controles22); el mismo apreton no la suelta.
            toolGrabFrame = Time.frameCount;
        }

        /// <summary>Guarda lo de la mano principal en su slot (sigue siendo del jugador; se vuelve a sacar del cinturon o la muñeca).</summary>
        public void StowMainToSlot()
        {
            if (inventory.HeldMain == null) return;
            StowMain();
            inventory.RaiseChanged();
        }

        /// <summary>
        /// cinturon24: guarda lo de la mano principal en ese slot de la barra (el cinturon lo elige: la funda libre mas cercana a la
        /// mano al soltar). Si el slot no esta libre, en el suyo.
        /// </summary>
        public void StowMainToSlot(int slot)
        {
            if (inventory.HeldMain == null) return;
            if (slot != inventory.ActiveSlot && slot >= 0 && slot < SlotCount) inventory.MoveMainTo(slot);
            StowMainToSlot();
        }

        /// <summary>
        /// Recarga la herramienta equipada con UN uso de cartucho de la clase activa (lo mismo que R en PC, sin mirar tinteros). No
        /// gasta si la pluma ya esta llena de esa clase. Devuelve true si recargo.
        /// </summary>
        public bool TryReloadFromCartridge()
        {
            if (!(mainUsable is IInkUser user) || !user.UsesInk)
            {
                Hud.Notify("inkinfo", "Equipá la pluma para recargarla", 2f);
                ActionFeedback.Denied(PlayerAction.Reload, "Sin pluma");
                return false;
            }
            if (inkSupply == null) return false;
            var stock = inkSupply.Cartridges;
            if (stock.TotalCartridges == 0)
            {
                Hud.Notify("inkinfo", "Sin cartuchos de tinta", 2.5f);
                ActionFeedback.Denied(PlayerAction.Reload, "Sin cartuchos");
                return false;
            }
            if (user.Ink.Missing <= 0.001f && user.LoadedInk == stock.ActiveKind)
            {
                Hud.Notify("inkinfo", "La pluma ya está llena", 1.5f);
                ActionFeedback.Denied(PlayerAction.Reload, "Ya está llena");
                return false;
            }
            if (!stock.TryUse(out SpellSimulator.Core.InkKind kind)) return false;
            user.LoadInk(kind);
            Haptics.Pulse(Haptics.MainHand, 0.3f, 0.08f);
            ActionFeedback.Done(PlayerAction.Reload);
            Hud.Notify("inkinfo", $"{SpellSimulator.Core.InkKindInfo.DisplayName(kind)} | cartuchos {stock.CartridgeCount(kind)} ({stock.TotalUses(kind)} usos)", 2.5f);
            return true;
        }

        /// <summary>[VR] Orientacion del controlador de esa mano.</summary>
        public Quaternion VrHandRotation(bool right)
        {
            Transform hand = VrController(right);
            return hand != null ? hand.rotation : cameraTransform.rotation;
        }

        /// <summary>[VR] True si la mano del rayo es la derecha.</summary>
        public bool VrRayRight => rayRight;

        /// <summary>[VR] Rayo de apuntado de una mano (el mismo que se usa para agarrar y apretar botones).</summary>
        public Ray VrPointerRay(bool right)
        {
            // Con la pluma en la mano el rayo sale de la PUNTA, con el mismo suavizado con que se dibuja a distancia (manos21: antes salía
            // de la palma con manos, o de la mano con mandos, y el trazo caía en otro lado). Vale para manos y mandos.
            GameObject held = right == vrMainRight ? inventory.HeldMain : null;
            if (held != null && held.TryGetComponent(out World.PhysicalTool pen) && pen.TryGetDrawAim(out Ray penRay)) return penRay;
            if (PlatformDetector.HandsActive && vrHands != null) return vrHands.AimRay(right);
            Transform hand = VrController(right);
            if (hand == null) return new Ray(cameraTransform.position, cameraTransform.forward);
            Vector3 far = VrFarDirection(right, hand);
            Vector3 origin = VrRayOrigin(right, hand);
            // Agarre de cerca: con algo agarrable al lado del mando libre, el rayo apunta ahi (ver VrNearGrab).
            Collider near = right ? vrNearR : vrNearL;
            if (near != null && near.enabled && near.gameObject.activeInHierarchy)
                return VrNearGrab.AimAt(hand.position, VrNearGrab.AimPoint(near, hand.position), far);
            // Ayuda de punteria: si el rayo roza algo chico apoyado y pega en la mesa, apunta a ese objeto (ver VrAimAssist).
            Collider assist = right ? vrAssistR : vrAssistL;
            if (assist != null && assist.enabled && assist.gameObject.activeInHierarchy)
                return VrAimAssist.AimAt(origin, assist, far);
            return new Ray(origin, far);
        }

        /// <summary>[VR] Cambia la mano principal desde el menu (la herramienta equipada pasa a esa mano).</summary>
        public void SetMainHandVr(bool right)
        {
            SetVrMainHand(right);
            rayRight = right;
            AttachToMain(inventory.HeldMain);
        }

        private void SetVrMainHand(bool right)
        {
            vrMainRight = right;
            inputReader.VrMainRight = right;
            Haptics.MainHand = right ? HandType.Right : HandType.Left;
        }

        /// <summary>Una vez por cuadro: velocidad de cada mano y cual es la mano del rayo.</summary>
        private void UpdateVrHands()
        {
            RecordVrHand(vrLeftController, vrMotionL);
            RecordVrHand(vrRightController, vrMotionR);
            FilterVrRay(false);
            FilterVrRay(true);
            vrNearL = FindVrNear(false, vrNearL);
            vrNearR = FindVrNear(true, vrNearR);
            vrAssistL = FindVrAssist(false, vrAssistL);
            vrAssistR = FindVrAssist(true, vrAssistR);
            if (VrGrabInput.Down(inputReader, false) || inputReader.VrTriggerDownLeft) rayRight = false;
            if (VrGrabInput.Down(inputReader, true) || inputReader.VrTriggerDownRight) rayRight = true;
        }

        // [VR mandos] Direccion del rayo de cada mando, suavizada (VrRayFilter; prueba de Tamara del 2026-12-08: mas precision).
        private readonly VrRayFilter vrRayFilterL = new VrRayFilter(), vrRayFilterR = new VrRayFilter();

        /// <summary>Rayo de las herramientas: el eje del mando girado vrRayPitchOffset (PhysicalTool.PlaceInHand las pone asi).</summary>
        private Vector3 ToolVrFar(Transform hand) => Quaternion.AngleAxis(vrRayPitchOffset, hand.right) * hand.forward;

        /// <summary>
        /// Rayo de la mano libre: la pose de apuntado del mando («aim pose» de OpenXR, la que usan Meta y el XR Interaction Toolkit),
        /// que sale del frente del mando a la altura del indice. Sin ella (editor, harness) el de antes.
        /// </summary>
        private bool TryVrAim(bool right, Transform hand, out Ray ray)
        {
            if (vrAim != null && vrAim.TryGetLocal(right, out Vector3 local, out Quaternion localRotation))
            {
                ray = AimPoseMath.WorldRay(hand.position, hand.rotation, local, localRotation);
                return true;
            }
            ray = new Ray(hand.position, ToolVrFar(hand));
            return false;
        }

        private Vector3 RawVrFar(bool right, Transform hand)
        {
            TryVrAim(right, hand, out Ray ray);
            return ray.direction;
        }

        /// <summary>Herramienta o estampa en esa mano: apuntan con su propio eje (el rayo visible tiene que coincidir).</summary>
        private bool VrToolInHand(bool right) => inventory.HeldMain != null && vrMainRight == right;

        /// <summary>De donde sale el rayo de esa mano: la pose de apuntado si la mano esta libre; si no, el mando.</summary>
        private Vector3 VrRayOrigin(bool right, Transform hand) =>
            !VrToolInHand(right) && TryVrAim(right, hand, out Ray ray) ? ray.origin : hand.position;

        /// <summary>Una vez por cuadro: filtra el rayo de ese mando en el espacio de seguimiento (el giro del jugador no se suaviza).</summary>
        private void FilterVrRay(bool right)
        {
            VrRayFilter filter = right ? vrRayFilterR : vrRayFilterL;
            Transform hand = VrController(right);
            if (hand == null || PlatformDetector.HandsActive) { filter.Reset(); return; }
            Transform space = hand.parent;
            Vector3 raw = RawVrFar(right, hand);
            filter.Filter(space != null ? space.InverseTransformDirection(raw) : raw, Time.unscaledDeltaTime);
        }

        /// <summary>
        /// Direccion del rayo de lejos de ese mando: la filtrada si la mano esta libre o arrastra algo; con la herramienta o la
        /// estampa en esa mano, la cruda (apuntan con su propio transform, y el rayo visible tiene que coincidir).
        /// </summary>
        private Vector3 VrFarDirection(bool right, Transform hand)
        {
            VrRayFilter filter = right ? vrRayFilterR : vrRayFilterL;
            if (VrToolInHand(right)) return ToolVrFar(hand);
            if (!filter.HasValue) return RawVrFar(right, hand);
            Transform space = hand.parent;
            return space != null ? space.TransformDirection(filter.Direction) : filter.Direction;
        }

        // [VR mandos] Lo agarrable al lado de cada mando (null si no hay): el rayo de esa mano apunta ahi (VrNearGrab).
        private Collider vrNearL, vrNearR;
        private readonly Collider[] vrNearHits = new Collider[24];

        // [VR mandos] Lo agarrable a donde apunta la ayuda de punteria de cada mano (null si no hace falta; VrAimAssist).
        private Collider vrAssistL, vrAssistR;
        private readonly RaycastHit[] vrAssistRayHits = new RaycastHit[24];

        /// <summary>
        /// [VR mandos] Ayuda de punteria de ese mando: solo con la mano libre, sin nada al lado (eso es el agarre de cerca) y con el rayo
        /// de lejos. Con el grip apretado no cambia de objeto (lo que se esta agarrando no salta a otro).
        /// </summary>
        private Collider FindVrAssist(bool right, Collider current)
        {
            Transform hand = VrController(right);
            if (hand == null || PlatformDetector.HandsActive || IsHandOccupied(right) || (right ? vrNearR : vrNearL) != null
                || (IsDragging && secondaryRight == right) || VrBeltCanGrab(right)) return null;
            if (VrGrabHeld(right) && current != null && current.enabled && current.gameObject.activeInHierarchy) return current;
            var ray = new Ray(VrRayOrigin(right, hand), VrFarDirection(right, hand));
            return VrAimAssist.Find(gameObject.scene.GetPhysicsScene(), ray, Reach, transform, current, vrAssistRayHits, vrNearHits);
        }

        /// <summary>
        /// [VR mandos] Boton de agarrar de esa mano apretado: el grip o, con el mapeo nuevo, el gatillo (Damian, entrega del 2026-12-08b).
        /// Mientras esta apretado, lo elegido de cerca o con la ayuda de punteria no salta a otro objeto (antes miraba solo el grip).
        /// </summary>
        private bool VrGrabHeld(bool right) => VrGrabInput.Held(inputReader, right);

        /// <summary>[VR mandos] Esa mano tiene algo agarrable al lado (agarre de cerca): el grip lo toma pegado a la mano (controles21).</summary>
        internal bool VrNearActive(bool right)
        {
            Collider near = right ? vrNearR : vrNearL;
            return near != null && near.enabled && near.gameObject.activeInHierarchy;
        }

        /// <summary>
        /// [VR mandos] Lo agarrable a menos de <see cref="VrNearGrab.Radius"/> de ese mando, si la mano esta libre. Con el grip
        /// apretado se queda con el que tenia (hasta <see cref="VrNearGrab.KeepRadius"/>). Con manos rastreadas lo hace VrHandInput.
        /// </summary>
        private Collider FindVrNear(bool right, Collider current)
        {
            Transform hand = VrController(right);
            // Con la mano en la cintura manda el cinturon (su ranura resalta y toma el Agarre): sin agarre cercano que compita.
            if (hand == null || PlatformDetector.HandsActive || IsHandOccupied(right) || (IsDragging && secondaryRight == right) || VrBeltCanGrab(right)) return null;
            Vector3 palm = hand.position;
            if (VrGrabHeld(right) && VrNearGrab.StillNear(current, palm, VrNearGrab.KeepRadius)) return current;
            return VrNearGrab.Find(gameObject.scene.GetPhysicsScene(), palm, VrNearGrab.Radius, transform, vrNearHits);
        }

        /// <summary>
        /// Guarda la pose de la mano en el espacio del seguimiento (el padre del mando, que se mueve y gira con el jugador), no en el
        /// mundo. En el mundo, caminar se sumaba dos veces al tiro (la mano ya traia la velocidad del cuerpo y despues se sumaba
        /// body.linearVelocity) y el giro por pasos o suave movia la mano decenas de cm en un cuadro: ese salto era «el tramo mas
        /// rapido» y el objeto salia para cualquier lado (agarre-vr4).
        /// </summary>
        private static void RecordVrHand(Transform hand, Core.HandMotion motion)
        {
            if (hand != null) motion.RecordIn(hand.parent, hand.position, hand.rotation, Time.unscaledTime);
        }

        /// <summary>Velocidad de la mano respecto del jugador, en ejes del mundo (sin la del cuerpo: esa se suma aparte).</summary>
        private Vector3 VrHandVelocity(bool right) => (right ? vrMotionR : vrMotionL).VelocityIn(VrTrackingSpace(right));

        private Vector3 VrHandAngularVelocity(bool right) => (right ? vrMotionR : vrMotionL).AngularVelocityIn(VrTrackingSpace(right));

        /// <summary>El espacio del seguimiento de ese mando (su padre), o null.</summary>
        private Transform VrTrackingSpace(bool right)
        {
            Transform hand = VrController(right);
            return hand != null ? hand.parent : null;
        }

        /// <summary>
        /// Soltar el grip de la mano que lleva algo (mano secundaria): rapida = arroja con esa velocidad, si no cae. Con el agarre
        /// pegado, otro apreton es el boton de soltar (toque = cae, mantener = flota). Tambien suelta si el grip ya no esta apretado (se perdio el evento).
        /// </summary>
        private void HandleVrRelease()
        {
            if (!PlatformDetector.IsVR || (inventory.HandSecondary == null && !IsDragging)
                || vrTriggerOther != null) return;
            bool up = VrGrabInput.Up(inputReader, secondaryRight);
            bool down = VrGrabInput.Down(inputReader, secondaryRight);
            if (secondarySticky)
            {
                // Agarre «pegado»: otro apretón de grip (no el mismo que lo agarro) es el boton de soltar: un toque lo suelta y
                // mantenerlo lo deja flotando (lo decide HandleReleasePress).
                if (down && secondaryGrabFrame != Time.frameCount && releasePressAt < 0f) BeginReleasePress(true);
                return;
            }
            else if (up && Time.unscaledTime - secondaryGrabTime < VrTapSeconds && AllowsSticky()
                     && !Core.ReleaseHoldMath.IsThrowMotion(VrHandVelocity(secondaryRight).magnitude, vrThrowMinSpeed))
            {
                // Toque corto con la mano quieta: queda en la mano sin tener que mantener el grip. Si la mano venia rapida es un
                // agarrar-y-tirar: se arroja (antes quedaba pegado y el tiro se perdia).
                secondarySticky = true;
                return;
            }
            else
            {
                bool lost = inputReader.Gate == InputGate.Full && !VrGrabInput.Held(inputReader, secondaryRight) && secondaryGrabFrame != Time.frameCount;
                if (!up && !lost) return;
            }
            secondarySticky = false;
            VrDropWithHandVelocity();
        }

        /// <summary>
        /// Suelta lo de la mano secundaria con la velocidad del punto agarrado (mano + giro de muñeca): rapida = lo arroja, lenta =
        /// cae. Ya no queda flotando por soltarlo con la mano quieta: eso es a proposito (mantener el boton de soltar o el gesto;
        /// Tamara, 2026-12-07).
        /// </summary>
        private void VrDropWithHandVelocity()
        {
            Rigidbody held = HeldSecondaryBody();
            Transform hand = VrController(secondaryRight);
            Vector3 offset = held != null && hand != null ? held.worldCenterOfMass - hand.position : Vector3.zero;
            Vector3 w = VrHandAngularVelocity(secondaryRight);
            Vector3 v = VrHandVelocity(secondaryRight);
            // Manos rastreadas (manos21): abrir los dedos hace saltar la pose y todo salía volando. Sin un gesto claro de tirar, cae casi
            // quieto y sin la palanca de la muñeca (HandReleaseMath).
            if (PlatformDetector.HandsActive) HandReleaseMath.Filter(ref v, ref w, vrHands != null ? vrHands.Get(secondaryRight).ThrowSpeed : v.magnitude);
            Vector3 grab = Core.ThrowMath.GrabPointVelocity(v, w, offset);
            // Rapida o no, sale con la velocidad que llevaba (nunca queda clavada en el aire).
            Vector3 launch = Core.ThrowMath.Launch(grab, PlatformDetector.HandsActive ? HandReleaseMath.ThrowScale : vrThrowScale, held != null ? held.mass : 0f);
            if (body != null) launch += body.linearVelocity;
            Throw(LocalOwnerId, launch, w);
        }

        private Rigidbody HeldSecondaryBody()
        {
            if (IsDragging) return mover.HeldBody;
            GameObject item = inventory.HandSecondary;
            return item != null ? item.GetComponentInParent<Rigidbody>() : null;
        }

        /// <summary>
        /// Con manos rastreadas, el toque corto deja «pegados» lienzos y libros; lo que se tira (cajas, pesas) siempre se suelta al
        /// soltar. Con mandos nunca: soltar el gatillo suelta lo que se tenga (agarre17).
        /// </summary>
        private bool AllowsSticky()
        {
            if (!PlatformDetector.HandsActive) return false;
            Rigidbody held = HeldSecondaryBody();
            return held == null || held.GetComponent<World.Movable>() == null;
        }

        /// <summary>Hacia donde sale lo que se arroja con B: el rayo de la mano principal.</summary>
        private Vector3 VrMainAim()
        {
            if (VrController(vrMainRight) == null) return cameraTransform.forward;
            return VrPointerRay(vrMainRight).direction;
        }

        /// <summary>Elige la mano de lo que se agarra: la que agarro, o la otra si esa lleva la herramienta. Devuelve el controlador.</summary>
        private Transform ChooseSecondaryHand()
        {
            bool right = rayRight;
            if (inventory.HeldMain != null && vrMainRight == right) right = !right;
            secondaryRight = right;
            secondaryGrabFrame = Time.frameCount;
            secondaryGrabTime = Time.unscaledTime;
            secondarySticky = false;
            return VrController(right) != null ? VrController(right) : (right ? rightHoldPoint : leftHoldPoint);
        }

        /// <summary>Una herramienta o estampa agarrada pasa a esa mano (la otra si ahi hay algo agarrado).</summary>
        private void ChooseMainHandForPickup()
        {
            bool right = rayRight;
            if (inventory.HandSecondary != null && secondaryRight == right) right = !right;
            SetVrMainHand(right);
        }

        /// <summary>
        /// Lo agarrado que va PEGADO a la mano (lienzo, cuaderno, grimorio) se endereza: la cara visible mira a la cabeza y queda
        /// derecho respecto del piso. Desde ahi sigue la muñeca. Sin esto salia boca abajo o de espaldas segun la mano. Lo que sigue
        /// a la mano por fisica (cajas) no se toca.
        /// </summary>
        private void OrientHeldTowardHead(GameObject item, Transform hand)
        {
            if (item == null || hand == null || item.transform.parent != hand) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 away = item.transform.position - cam.transform.position;
            if (away.sqrMagnitude < 0.0004f) return;
            item.transform.rotation = Quaternion.LookRotation(away, Vector3.up);
        }

        /// <summary>
        /// [VR] Pose de lo recien agarrado en la mano (KI-176). Un lienzo se lleva como una tabla de dibujo: la cara de la tinta mira
        /// a la cabeza, derecho. La mano queda en el punto que toco el rayo (si se agarro de una esquina, de ahi; prueba de Tamara
        /// del 2026-12-08); sin ese punto, en el borde de abajo. Lo demas pegado a la mano se endereza y queda tomado del punto apuntado.
        /// </summary>
        private void PlaceHeldInHandVr(GameObject item, Transform hand)
        {
            if (item == null || hand == null || item.transform.parent != hand) return;
            Rendering.MotionVectorReset.Reset(item); // spacewarp: se pega a la mano de un salto, sin estela
            Camera cam = Camera.main;
            if (cam == null) return;
            bool anchored = PlatformDetector.IsVR && secondaryAnchored && item == inventory.HandSecondary;
            if (PlaceSheetInHand(item, hand, cam.transform.position, anchored, secondaryAnchorLocal)) return;
            OrientHeldTowardHead(item, hand);
            if (anchored) HeldPoseMath.AnchorAt(item.transform, secondaryAnchorLocal, hand.position);
        }

        /// <summary>
        /// Lleva un lienzo a la pose de tabla de dibujo frente a <paramref name="head"/> (mano en el borde de abajo). Devuelve false
        /// si no es un lienzo. Lo usa tambien el harness (KI-176), sin visor.
        /// </summary>
        internal static bool PlaceSheetInHand(GameObject item, Transform hand, Vector3 head) =>
            PlaceSheetInHand(item, hand, head, false, Vector3.zero);

        /// <summary>
        /// Igual, tomado del punto <paramref name="anchorLocal"/> (espacio local de la hoja) si <paramref name="anchored"/>: ese punto
        /// queda en la mano y la hoja un poco delante (la mano la sostiene por detras).
        /// </summary>
        internal static bool PlaceSheetInHand(GameObject item, Transform hand, Vector3 head, bool anchored, Vector3 anchorLocal)
        {
            if (item == null || hand == null || !item.TryGetComponent(out Canvas.DrawingCanvas sheet)) return false;
            Transform t = item.transform;
            Vector3 toHead = head - hand.position;
            // La tinta siempre mira a la cabeza. Antes se elegia la cara que miraba a la cabeza DESPUES de pegarla a la mano (con la
            // rotacion de la mano): segun como estuviera el mando, la libreta quedaba con la tapa adelante (al reves).
            t.rotation = HeldPoseMath.FaceToward(t.rotation, sheet.SurfaceNormalLocal, toHead, Vector3.up);
            if (anchored)
            {
                HeldPoseMath.AnchorAt(t, anchorLocal, hand.position);
                t.position += sheet.FaceNormal * HeldPoseMath.HandBehind;
                return true;
            }
            if (TryVisualBounds(item, out Bounds bounds))
                t.position += HeldPoseMath.BottomGripCenter(hand.position, Vector3.up, bounds.extents.y) - bounds.center;
            return true;
        }

        private static bool TryVisualBounds(GameObject item, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            foreach (Renderer r in item.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer) continue;
                if (any) bounds.Encapsulate(r.bounds);
                else { bounds = r.bounds; any = true; }
            }
            return any;
        }

        /// <summary>Lo guardado en un slot vuelve a la mano principal actual (en VR esa mano puede haber cambiado).</summary>
        private void AttachToMain(GameObject item)
        {
            Transform hold = MainHold;
            if (item == null || hold == null || item.transform.parent == hold) return;
            if (item.TryGetComponent(out World.PhysicalTool tool)) { tool.PlaceInHand(hold); return; } // pose de escritura (KI-163)
            item.transform.SetParent(hold, false);
            item.transform.localPosition = Vector3.zero;
            Rendering.MotionVectorReset.Reset(item); // spacewarp: del slot a la mano de un salto, sin estela
        }
    }
}
